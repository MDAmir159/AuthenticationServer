using AuthenticationServer.Core.DTOs;
using AuthenticationServer.Core.Entities;
using AuthenticationServer.Core.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace AuthenticationServer.Services
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly IConfiguration _configuration;
        private readonly IAuditService _auditService;
        private readonly IEmailService _emailService;

        public AuthService(
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            IConfiguration configuration,
            IAuditService auditService,
            IEmailService emailService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _configuration = configuration;
            _auditService = auditService;
            _emailService = emailService;
        }

        public async Task<AuthResponseDto> LoginAsync(LoginDto loginDto, string ipAddress, string userAgent)
        {
            var user = await _userManager.FindByEmailAsync(loginDto.Email);
            if (user == null || user.IsDeleted || !user.IsActive)
            {
                throw new UnauthorizedAccessException("Invalid credentials");
            }

            var result = await _signInManager.CheckPasswordSignInAsync(user, loginDto.Password, false);
            if (!result.Succeeded)
            {
                await _auditService.LogAsync("User", user.Id.ToString(), "Login Failed", null, null, user.Id, ipAddress, userAgent);
                throw new UnauthorizedAccessException("Invalid credentials");
            }

            var tokens = await GenerateTokensAsync(user);
            
            await _auditService.LogAsync("User", user.Id.ToString(), "Login", null, null, user.Id, ipAddress, userAgent);

            return new AuthResponseDto
            {
                AccessToken = tokens.AccessToken,
                RefreshToken = tokens.RefreshToken,
                ExpiresAt = tokens.ExpiresAt,
                User = await MapToUserDto(user)
            };
        }

        public async Task<UserDto> RegisterAsync(RegisterDto registerDto)
        {
            var existingUser = await _userManager.FindByEmailAsync(registerDto.Email);
            if (existingUser != null)
            {
                throw new InvalidOperationException("User already exists");
            }

            var user = new User
            {
                UserName = registerDto.Email,
                Email = registerDto.Email,
                FirstName = registerDto.FirstName,
                LastName = registerDto.LastName,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(user, registerDto.Password);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Description)));
            }

            await _userManager.AddToRoleAsync(user, "User");
            
            // Create a safe object for audit logging to avoid circular references
            var auditUserData = new 
            {
                user.Id,
                user.Email,
                user.FirstName,
                user.LastName,
                user.IsActive,
                user.CreatedTime,
                user.EmailConfirmed
            };
            
            await _auditService.LogAsync("User", user.Id.ToString(), "Register", null, auditUserData, user.Id, null, null);
            // await _emailService.SendWelcomeEmailAsync(user.Email, user.FirstName);

            return await MapToUserDto(user);
        }

        public async Task<bool> ForgotPasswordAsync(ForgotPasswordDto forgotPasswordDto)
        {
            var user = await _userManager.FindByEmailAsync(forgotPasswordDto.Email);
            if (user == null || user.IsDeleted || !user.IsActive)
            {
                return false; // Don't reveal if user exists
            }

            var otpCode = GenerateOtpCode();
            user.OtpCode = otpCode;
            user.OtpExpiryTime = DateTime.UtcNow.AddMinutes(15);

            await _userManager.UpdateAsync(user);
            await _emailService.SendOtpEmailAsync(user.Email, otpCode);
            await _auditService.LogAsync("User", user.Id.ToString(), "Password Reset Requested", null, null, user.Id, null, null);

            return true;
        }

        public async Task<bool> ResetPasswordAsync(ResetPasswordDto resetPasswordDto)
        {
            var user = await _userManager.FindByEmailAsync(resetPasswordDto.Email);
            if (user == null || user.IsDeleted || !user.IsActive)
            {
                return false;
            }

            if (user.OtpCode != resetPasswordDto.OtpCode || user.OtpExpiryTime < DateTime.UtcNow)
            {
                return false;
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, resetPasswordDto.NewPassword);

            if (result.Succeeded)
            {
                user.OtpCode = null;
                user.OtpExpiryTime = null;
                await _userManager.UpdateAsync(user);
                await _auditService.LogAsync("User", user.Id.ToString(), "Password Reset", null, null, user.Id, null, null);
            }

            return result.Succeeded;
        }

        public async Task<AuthResponseDto> RefreshTokenAsync(string refreshToken, string ipAddress, string userAgent)
        {
            // For now, this is a placeholder implementation
            // In a real implementation, you would validate the refresh token and generate new tokens
            
            // Log the refresh token attempt
            await _auditService.LogAsync("RefreshToken", "Unknown", "Token Refresh Attempted", null, new { RefreshToken = refreshToken }, null, ipAddress, userAgent);
            
            throw new NotImplementedException("Refresh token functionality not yet implemented");
        }

        public async Task<bool> LogoutAsync(string refreshToken)
        {
            // For now, this is a placeholder implementation
            // In a real implementation, you would invalidate the refresh token
            
            // Log the logout attempt
            await _auditService.LogAsync("RefreshToken", "Unknown", "Logout", new { RefreshToken = refreshToken }, null, null, null, null);
            
            return true; // Always return true for now
        }

        private async Task<(string AccessToken, string RefreshToken, DateTime ExpiresAt)> GenerateTokensAsync(User user)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email ?? string.Empty),
                new Claim(ClaimTypes.Name, $"{user.FirstName} {user.LastName}")
            };

            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"] ?? "default-key-that-is-at-least-32-characters-long"));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var expires = DateTime.UtcNow.AddHours(1);

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: expires,
                signingCredentials: creds
            );

            var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
            var refreshToken = Guid.NewGuid().ToString();

            return (accessToken, refreshToken, expires);
        }

        private async Task<UserDto> MapToUserDto(User user)
        {
            var roles = await _userManager.GetRolesAsync(user);
            return new UserDto
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                FirstName = user.FirstName,
                LastName = user.LastName,
                IsActive = user.IsActive,
                CreatedTime = user.CreatedTime,
                Roles = roles.ToList()
            };
        }

        private static string GenerateOtpCode()
        {
            var random = new Random();
            return random.Next(100000, 999999).ToString();
        }
    }
}