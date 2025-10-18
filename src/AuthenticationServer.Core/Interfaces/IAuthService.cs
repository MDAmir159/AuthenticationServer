using AuthenticationServer.Core.DTOs;
using System.Threading.Tasks;

namespace AuthenticationServer.Core.Interfaces
{
    public interface IAuthService
    {
        Task<AuthResponseDto> LoginAsync(LoginDto loginDto, string ipAddress, string userAgent);
        Task<UserDto> RegisterAsync(RegisterDto registerDto);
        Task<bool> ForgotPasswordAsync(ForgotPasswordDto forgotPasswordDto);
        Task<bool> ResetPasswordAsync(ResetPasswordDto resetPasswordDto);
        Task<AuthResponseDto> RefreshTokenAsync(string refreshToken, string ipAddress, string userAgent);
        Task<bool> LogoutAsync(string refreshToken);
    }
}