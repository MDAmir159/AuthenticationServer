using AuthenticationServer.Core.DTOs;
using AuthenticationServer.Core.Entities;
using AuthenticationServer.Core.Interfaces;
using AuthenticationServer.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AuthenticationServer.Services
{
    public class UserService : IUserService
    {
        private readonly UserManager<User> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly IAuditService _auditService;

        public UserService(UserManager<User> userManager, ApplicationDbContext context, IAuditService auditService)
        {
            _userManager = userManager;
            _context = context;
            _auditService = auditService;
        }

        public async Task<UserDto?> GetUserByIdAsync(Guid id)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null || user.IsDeleted)
                return null;

            return await MapToUserDto(user);
        }

        public async Task<UserDto?> GetUserByEmailAsync(string email)
        {
            var user = await _userManager.FindByEmailAsync(email);
            if (user == null || user.IsDeleted)
                return null;

            return await MapToUserDto(user);
        }

        public async Task<IEnumerable<UserDto>> GetAllUsersAsync()
        {
            var users = await _userManager.Users
                .Where(u => !u.IsDeleted)
                .ToListAsync();

            var userDtos = new List<UserDto>();
            foreach (var user in users)
            {
                userDtos.Add(await MapToUserDto(user));
            }

            return userDtos;
        }

        public async Task<UserDto> UpdateUserAsync(Guid id, UserDto userDto)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null || user.IsDeleted)
                throw new ArgumentException("User not found");

            var oldValues = new { user.FirstName, user.LastName, user.Email };

            user.FirstName = userDto.FirstName;
            user.LastName = userDto.LastName;
            user.Email = userDto.Email;
            user.UpdatedTime = DateTime.UtcNow;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Description)));

            // EF Core interceptor will handle the database change audit automatically

            return await MapToUserDto(user);
        }

        public async Task<bool> DeleteUserAsync(Guid id)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null || user.IsDeleted)
                return false;

            user.IsDeleted = true;
            user.DeletedTime = DateTime.UtcNow;

            var result = await _userManager.UpdateAsync(user);
            // EF Core interceptor will handle the database change audit automatically

            return result.Succeeded;
        }

        public async Task<bool> AssignRoleAsync(Guid userId, string roleName)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null || user.IsDeleted)
                return false;

            var result = await _userManager.AddToRoleAsync(user, roleName);
            if (result.Succeeded)
            {
                await _auditService.LogAsync("User", user.Id.ToString(), "Role Assigned", null, new { RoleName = roleName }, user.Id, null, null);
            }

            return result.Succeeded;
        }

        public async Task<bool> RemoveRoleAsync(Guid userId, string roleName)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null || user.IsDeleted)
                return false;

            var result = await _userManager.RemoveFromRoleAsync(user, roleName);
            if (result.Succeeded)
            {
                await _auditService.LogAsync("User", user.Id.ToString(), "Role Removed", new { RoleName = roleName }, null, user.Id, null, null);
            }

            return result.Succeeded;
        }

        public async Task<bool> AssignPermissionAsync(Guid userId, string permissionName)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null || user.IsDeleted)
                return false;

            var permission = await _context.Permissions.FirstOrDefaultAsync(p => p.Name == permissionName);
            if (permission == null)
                return false;

            var existingPermission = await _context.UserPermissions
                .FirstOrDefaultAsync(up => up.UserId == userId && up.PermissionId == permission.Id);

            if (existingPermission != null)
                return true; // Already assigned

            var userPermission = new UserPermission
            {
                UserId = userId,
                PermissionId = permission.Id
            };

            _context.UserPermissions.Add(userPermission);
            await _context.SaveChangesAsync();

            await _auditService.LogAsync("User", user.Id.ToString(), "Permission Assigned", null, new { PermissionName = permissionName }, user.Id, null, null);

            return true;
        }

        public async Task<bool> RemovePermissionAsync(Guid userId, string permissionName)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null || user.IsDeleted)
                return false;

            var permission = await _context.Permissions.FirstOrDefaultAsync(p => p.Name == permissionName);
            if (permission == null)
                return false;

            var userPermission = await _context.UserPermissions
                .FirstOrDefaultAsync(up => up.UserId == userId && up.PermissionId == permission.Id);

            if (userPermission == null)
                return true; // Already removed

            _context.UserPermissions.Remove(userPermission);
            await _context.SaveChangesAsync();

            await _auditService.LogAsync("User", user.Id.ToString(), "Permission Removed", new { PermissionName = permissionName }, null, user.Id, null, null);

            return true;
        }

        private async Task<UserDto> MapToUserDto(User user)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var userPermissions = await _context.UserPermissions
                .Include(up => up.Permission)
                .Where(up => up.UserId == user.Id)
                .Select(up => up.Permission.Name)
                .ToListAsync();

            return new UserDto
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                FirstName = user.FirstName,
                LastName = user.LastName,
                IsActive = user.IsActive,
                CreatedTime = user.CreatedTime,
                Roles = roles.ToList(),
                Permissions = userPermissions.ToList()
            };
        }
    }
}