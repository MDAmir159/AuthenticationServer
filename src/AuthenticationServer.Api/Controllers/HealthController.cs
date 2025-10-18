using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using AuthenticationServer.Data;
using System;
using System.Threading.Tasks;

namespace AuthenticationServer.Api.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class HealthController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<HealthController> _logger;

        public HealthController(ApplicationDbContext context, ILogger<HealthController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// Health check endpoint for monitoring and load balancer
        /// </summary>
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Get()
        {
            try
            {
                // Check database connectivity
                var dbHealthy = await _context.Database.CanConnectAsync();
                
                var healthStatus = new
                {
                    Status = dbHealthy ? "Healthy" : "Unhealthy",
                    Timestamp = DateTime.UtcNow,
                    Environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"),
                    Version = "1.0.0",
                    Database = dbHealthy ? "Connected" : "Disconnected",
                    Uptime = Environment.TickCount64 / 1000 // seconds since start
                };

                if (dbHealthy)
                {
                    return Ok(healthStatus);
                }
                else
                {
                    return StatusCode(503, healthStatus); // Service Unavailable
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Health check failed");
                return StatusCode(503, new
                {
                    Status = "Unhealthy",
                    Timestamp = DateTime.UtcNow,
                    Error = "Health check failed",
                    Environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
                });
            }
        }

        /// <summary>
        /// Detailed health check with more information
        /// </summary>
        [HttpGet("detailed")]
        [AllowAnonymous]
        public async Task<IActionResult> Detailed()
        {
            try
            {
                var dbHealthy = await _context.Database.CanConnectAsync();
                var userCount = dbHealthy ? await _context.Users.CountAsync() : 0;
                var roleCount = dbHealthy ? await _context.Roles.CountAsync() : 0;

                var detailedHealth = new
                {
                    Status = dbHealthy ? "Healthy" : "Unhealthy",
                    Timestamp = DateTime.UtcNow,
                    Environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"),
                    Version = "1.0.0",
                    Database = new
                    {
                        Status = dbHealthy ? "Connected" : "Disconnected",
                        UserCount = userCount,
                        RoleCount = roleCount
                    },
                    System = new
                    {
                        UptimeSeconds = Environment.TickCount64 / 1000,
                        MachineName = Environment.MachineName,
                        ProcessorCount = Environment.ProcessorCount,
                        WorkingSet = GC.GetTotalMemory(false)
                    }
                };

                return Ok(detailedHealth);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Detailed health check failed");
                return StatusCode(503, new
                {
                    Status = "Unhealthy",
                    Timestamp = DateTime.UtcNow,
                    Error = ex.Message
                });
            }
        }
    }
}