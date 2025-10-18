using Microsoft.AspNetCore.Identity;
using System;

namespace AuthenticationServer.Core.Entities
{
    public class UserRole : IdentityUserRole<Guid>
    {
        public DateTime CreatedTime { get; set; } = DateTime.UtcNow;
        public Guid? CreatedBy { get; set; }
        public bool IsDeleted { get; set; } = false;
        
        // Navigation properties
        public virtual User User { get; set; } = null!;
        public virtual Role Role { get; set; } = null!;
    }
}