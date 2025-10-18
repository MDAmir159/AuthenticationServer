using AuthenticationServer.Core.DTOs;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AuthenticationServer.Core.Interfaces
{
    public interface IUserService
    {
        Task<UserDto?> GetUserByIdAsync(Guid id);
        Task<UserDto?> GetUserByEmailAsync(string email);
        Task<IEnumerable<UserDto>> GetAllUsersAsync();
        Task<UserDto> UpdateUserAsync(Guid id, UserDto userDto);
        Task<bool> DeleteUserAsync(Guid id);
        Task<bool> AssignRoleAsync(Guid userId, string roleName);
        Task<bool> RemoveRoleAsync(Guid userId, string roleName);
        Task<bool> AssignPermissionAsync(Guid userId, string permissionName);
        Task<bool> RemovePermissionAsync(Guid userId, string permissionName);
    }
}