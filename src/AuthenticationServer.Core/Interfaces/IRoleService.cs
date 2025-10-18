using AuthenticationServer.Core.DTOs;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AuthenticationServer.Core.Interfaces
{
    public interface IRoleService
    {
        Task<RoleDto> CreateRoleAsync(RoleDto roleDto);
        Task<RoleDto> GetRoleByIdAsync(Guid roleId);
        Task<IEnumerable<RoleDto>> GetAllRolesAsync();
        Task<RoleDto> UpdateRoleAsync(RoleDto roleDto);
        Task<bool> DeleteRoleAsync(Guid roleId);
        Task AssignPermissionsAsync(Guid roleId, IEnumerable<Guid> permissionIds);
    }
}