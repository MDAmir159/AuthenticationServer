using System.Threading.Tasks;

namespace AuthenticationServer.Core.Interfaces
{
    public interface IEmailService
    {
        Task SendOtpEmailAsync(string? email, string otpCode);
        Task SendWelcomeEmailAsync(string? email, string firstName);
    }
}