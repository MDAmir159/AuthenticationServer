using System;

namespace AuthenticationServer.Core.Entities
{
    public class UserPermission : BaseEntity
    {
        public Guid UserId { get; set; }
        public Guid PermissionId { get; set; }
        
        // Navigation properties
        public virtual User User { get; set; } = null!;
        public virtual Permission Permission { get; set; } = null!;
    }
}