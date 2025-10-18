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
    public class RoleService : IRoleService
    {
        private readonly RoleManager<Role> _roleManager;
        private readonly ApplicationDbContext _context;
        private readonly IAuditService _auditService;

        public RoleService(RoleManager<Role> roleManager, ApplicationDbContext context, IAuditService auditService)
        {
            _roleManager = roleManager;
            _context = context;
            _auditService = auditService;
        }

        public async Task<RoleDto> CreateRoleAsync(RoleDto roleDto)
        {
            var role = new Role
            {
                Name = roleDto.Name,
                Description = roleDto.Description,
                IsActive = roleDto.IsActive
            };

            var result = await _roleManager.CreateAsync(role);
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Description)));

            // EF Core interceptor will handle the database change audit automatically

            return MapToRoleDto(role);
        }

        public async Task<RoleDto> GetRoleByIdAsync(Guid roleId)
        {
            var role = await _roleManager.FindByIdAsync(roleId.ToString());
            if (role == null || role.IsDeleted)
                throw new ArgumentException("Role not found");

            return MapToRoleDto(role);
        }

        public async Task<IEnumerable<RoleDto>> GetAllRolesAsync()
        {
            var roles = await _roleManager.Roles
                .Where(r => !r.IsDeleted)
                .ToListAsync();

            return roles.Select(MapToRoleDto);
        }

        public async Task<RoleDto> UpdateRoleAsync(RoleDto roleDto)
        {
            var role = await _roleManager.FindByIdAsync(roleDto.Id.ToString());
            if (role == null || role.IsDeleted)
                throw new ArgumentException("Role not found");

            var oldValues = new { role.Name, role.Description, role.IsActive };

            role.Name = roleDto.Name;
            role.Description = roleDto.Description;
            role.IsActive = roleDto.IsActive;
            role.UpdatedTime = DateTime.UtcNow;

            var result = await _roleManager.UpdateAsync(role);
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Description)));

            // EF Core interceptor will handle the database change audit automatically

            return MapToRoleDto(role);
        }

        public async Task<bool> DeleteRoleAsync(Guid roleId)
        {
            var role = await _roleManager.FindByIdAsync(roleId.ToString());
            if (role == null || role.IsDeleted)
                return false;

            role.IsDeleted = true;
            role.DeletedTime = DateTime.UtcNow;

            var result = await _roleManager.UpdateAsync(role);
            // EF Core interceptor will handle the database change audit automatically

            return result.Succeeded;
        }

        public async Task AssignPermissionsAsync(Guid roleId, IEnumerable<Guid> permissionIds)
        {
            var role = await _roleManager.FindByIdAsync(roleId.ToString());
            if (role == null || role.IsDeleted)
                throw new ArgumentException("Role not found");

            // Remove existing permissions
            var existingPermissions = await _context.RolePermissions
                .Where(rp => rp.RoleId == roleId)
                .ToListAsync();

            _context.RolePermissions.RemoveRange(existingPermissions);

            // Add new permissions
            foreach (var permissionId in permissionIds)
            {
                var permission = await _context.Permissions.FindAsync(permissionId);
                if (permission != null)
                {
                    var rolePermission = new RolePermission
                    {
                        RoleId = roleId,
                        PermissionId = permissionId
                    };
                    _context.RolePermissions.Add(rolePermission);
                }
            }

            await _context.SaveChangesAsync();
            // EF Core interceptor will handle the database change audit automatically
        }

        private static RoleDto MapToRoleDto(Role role)
        {
            return new RoleDto
            {
                Id = role.Id,
                Name = role.Name ?? string.Empty,
                Description = role.Description,
                IsActive = role.IsActive,
                CreatedTime = role.CreatedTime
            };
        }
    }
}