using System.ComponentModel.DataAnnotations;

namespace AuthenticationServer.Core.DTOs
{
    public class ForgotPasswordDto
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
    }
}