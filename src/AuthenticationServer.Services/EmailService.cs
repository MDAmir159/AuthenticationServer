using AuthenticationServer.Core.Interfaces;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Configuration;
using MimeKit;
using System.Threading.Tasks;

namespace AuthenticationServer.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendOtpEmailAsync(string? email, string otpCode)
        {
            if (string.IsNullOrEmpty(email)) return;

            var subject = "Password Reset OTP";
            var body = $@"
                <h2>Password Reset Request</h2>
                <p>Your OTP code is: <strong>{otpCode}</strong></p>
                <p>This code will expire in 15 minutes.</p>
                <p>If you didn't request this, please ignore this email.</p>";

            await SendEmailAsync(email, subject, body);
        }

        public async Task SendWelcomeEmailAsync(string? email, string firstName)
        {
            if (string.IsNullOrEmpty(email)) return;

            var subject = "Welcome to Authentication Server";
            var body = $@"
                <h2>Welcome {firstName}!</h2>
                <p>Thank you for registering with our Authentication Server.</p>
                <p>Your account has been successfully created.</p>";

            await SendEmailAsync(email, subject, body);
        }

        private async Task SendEmailAsync(string toEmail, string subject, string body)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("Authentication Server", _configuration["Email:SmtpUsername"]));
            message.To.Add(new MailboxAddress("", toEmail));
            message.Subject = subject;

            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = body
            };
            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient();
            await client.ConnectAsync(_configuration["Email:SmtpServer"], int.Parse(_configuration["Email:SmtpPort"]), true);
            await client.AuthenticateAsync(_configuration["Email:SmtpUsername"], _configuration["Email:SmtpPassword"]);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }
    }
}