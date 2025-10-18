using System;
using System.Collections.Generic;

namespace AuthenticationServer.Core.DTOs
{
    public class RoleDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime CreatedTime { get; set; }
        public List<string> Permissions { get; set; } = new List<string>();
    }
}