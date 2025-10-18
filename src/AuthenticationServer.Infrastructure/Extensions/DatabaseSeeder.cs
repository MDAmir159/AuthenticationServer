using AuthenticationServer.Core.Entities;
using AuthenticationServer.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;

namespace AuthenticationServer.Infrastructure.Extensions
{
    public static class DatabaseSeeder
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<Role>>();
            var loggerFactory = scope.ServiceProvider.GetRequiredService<ILoggerFactory>();
            var logger = loggerFactory.CreateLogger("DatabaseSeeder");

            try
            {
                // Seed Roles
                await SeedRolesAsync(roleManager, logger);
                
                // Seed Root User
                await SeedRootUserAsync(userManager, roleManager, logger);
                
                logger.LogInformation("Database seeding completed successfully.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "An error occurred while seeding the database.");
                throw;
            }
        }

        private static async Task SeedRolesAsync(RoleManager<Role> roleManager, ILogger logger)
        {
            var roles = new[]
            {
                new { Name = "SystemAdmin", Description = "System Administrator with full access" },
                new { Name = "User", Description = "Regular user with limited access" },
                new { Name = "Manager", Description = "Manager with moderate access" },
                new { Name = "Support", Description = "Support staff with specific access" }
            };

            foreach (var roleInfo in roles)
            {
                if (!await roleManager.RoleExistsAsync(roleInfo.Name))
                {
                    var role = new Role 
                    { 
                        Name = roleInfo.Name,
                        Description = roleInfo.Description,
                        CreatedTime = DateTime.UtcNow,
                        IsActive = true
                    };
                    
                    var result = await roleManager.CreateAsync(role);
                    if (result.Succeeded)
                    {
                        logger.LogInformation("Role '{RoleName}' created successfully.", roleInfo.Name);
                    }
                    else
                    {
                        logger.LogError("Failed to create role '{RoleName}': {Errors}", 
                            roleInfo.Name, string.Join(", ", result.Errors));
                    }
                }
                else
                {
                    logger.LogInformation("Role '{RoleName}' already exists.", roleInfo.Name);
                }
            }
        }

        private static async Task SeedRootUserAsync(UserManager<User> userManager, RoleManager<Role> roleManager, ILogger logger)
        {
            const string rootEmail = "admin@authserver.com";
            const string rootPassword = "Admin@123456";

            var existingUser = await userManager.FindByEmailAsync(rootEmail);
            if (existingUser == null)
            {
                var rootUser = new User
                {
                    Id = Guid.NewGuid(),
                    UserName = rootEmail,
                    Email = rootEmail,
                    EmailConfirmed = true,
                    FirstName = "System",
                    LastName = "Administrator",
                    CreatedTime = DateTime.UtcNow,
                    IsActive = true,
                    PhoneNumberConfirmed = true
                };

                var result = await userManager.CreateAsync(rootUser, rootPassword);
                if (result.Succeeded)
                {
                    // Assign SystemAdmin role
                    await userManager.AddToRoleAsync(rootUser, "SystemAdmin");
                    logger.LogInformation("Root user created successfully with email: {Email}", rootEmail);
                    logger.LogInformation("Root user password: {Password}", rootPassword);
                }
                else
                {
                    logger.LogError("Failed to create root user: {Errors}", 
                        string.Join(", ", result.Errors));
                }
            }
            else
            {
                logger.LogInformation("Root user already exists with email: {Email}", rootEmail);
                
                // Ensure root user has SystemAdmin role
                if (!await userManager.IsInRoleAsync(existingUser, "SystemAdmin"))
                {
                    await userManager.AddToRoleAsync(existingUser, "SystemAdmin");
                    logger.LogInformation("Added SystemAdmin role to existing root user.");
                }
            }
        }
    }
}