using System;
using System.Collections.Generic;

namespace AuthenticationServer.Core.DTOs
{
    public class UserDto
    {
        public Guid Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime CreatedTime { get; set; }
        public ICollection<string> Roles { get; set; } = new List<string>();
        public ICollection<string> Permissions { get; set; } = new List<string>();
    }
}