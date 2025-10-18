using AuthenticationServer.Core.DTOs;
using AuthenticationServer.Core.Entities;
using AuthenticationServer.Core.Interfaces;
using AuthenticationServer.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace AuthenticationServer.Services
{
    public class AuditService : IAuditService
    {
        private readonly ApplicationDbContext _context;

        public AuditService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task LogAsync(string entityName, string entityId, string action, object? oldValues, object? newValues, Guid? userId, string? ipAddress, string? userAgent)
        {
            var jsonOptions = new JsonSerializerOptions
            {
                ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles,
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
                WriteIndented = false
            };

            var auditLog = new AuditLog
            {
                EntityName = entityName,
                EntityId = entityId,
                Action = action,
                OldValues = oldValues != null ? SafeSerialize(oldValues, jsonOptions) : string.Empty,
                NewValues = newValues != null ? SafeSerialize(newValues, jsonOptions) : string.Empty,
                ChangedProperties = null, // We can set this to null for now, or implement change tracking logic later
                UserId = userId,
                IpAddress = ipAddress ?? string.Empty,
                UserAgent = userAgent ?? string.Empty,
                Timestamp = DateTime.UtcNow
            };

            if (userId.HasValue)
            {
                var user = await _context.Users.FindAsync(userId.Value);
                auditLog.UserName = user?.Email ?? string.Empty;
            }

            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();
        }

        public async Task LogApiCallAsync(string controllerName, string actionName, string httpMethod, string? requestPath, string? queryString, string? requestBody, string? responseBody, int statusCode, Guid? userId, string? ipAddress, string? userAgent, TimeSpan duration, string? errorMessage = null, string? stackTrace = null)
        {
            var apiAuditLog = new ApiAuditLog
            {
                ControllerName = controllerName,
                ActionName = actionName,
                HttpMethod = httpMethod,
                RequestPath = requestPath,
                QueryString = queryString,
                RequestBody = requestBody,
                ResponseBody = responseBody,
                StatusCode = statusCode,
                Duration = duration,
                UserId = userId,
                IpAddress = ipAddress ?? string.Empty,
                UserAgent = userAgent ?? string.Empty,
                ErrorMessage = errorMessage,
                StackTrace = stackTrace,
                Timestamp = DateTime.UtcNow
            };

            if (userId.HasValue)
            {
                var user = await _context.Users.FindAsync(userId.Value);
                apiAuditLog.UserName = user?.Email ?? string.Empty;
            }

            _context.ApiAuditLogs.Add(apiAuditLog);
            await _context.SaveChangesAsync();
        }

        public async Task<IEnumerable<AuditLog>> GetAuditLogsAsync(string? entityName = null, string? entityId = null, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = _context.AuditLogs.AsQueryable();

            if (!string.IsNullOrEmpty(entityName))
                query = query.Where(al => al.EntityName == entityName);

            if (!string.IsNullOrEmpty(entityId))
                query = query.Where(al => al.EntityId == entityId);

            if (fromDate.HasValue)
                query = query.Where(al => al.Timestamp >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(al => al.Timestamp <= toDate.Value);

            return await query.OrderByDescending(al => al.Timestamp).ToListAsync();
        }

        public async Task<IEnumerable<ApiAuditLogDto>> GetApiCallLogsAsync(string? controllerName = null, string? actionName = null, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = _context.ApiAuditLogs.AsQueryable();

            if (!string.IsNullOrEmpty(controllerName))
                query = query.Where(aal => aal.ControllerName == controllerName);

            if (!string.IsNullOrEmpty(actionName))
                query = query.Where(aal => aal.ActionName == actionName);

            if (fromDate.HasValue)
                query = query.Where(aal => aal.Timestamp >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(aal => aal.Timestamp <= toDate.Value);

            var apiLogs = await query.OrderByDescending(aal => aal.Timestamp).ToListAsync();

            return apiLogs.Select(al => new ApiAuditLogDto
            {
                Id = al.Id,
                ControllerName = al.ControllerName,
                ActionName = al.ActionName,
                HttpMethod = al.HttpMethod,
                RequestPath = al.RequestPath,
                QueryString = al.QueryString,
                RequestBody = al.RequestBody,
                ResponseBody = al.ResponseBody,
                StatusCode = al.StatusCode,
                Duration = al.Duration,
                UserId = al.UserId,
                UserName = al.UserName,
                IpAddress = al.IpAddress,
                UserAgent = al.UserAgent,
                Timestamp = al.Timestamp,
                ErrorMessage = al.ErrorMessage,
                StackTrace = al.StackTrace
            });
        }

        private static string SafeSerialize(object obj, JsonSerializerOptions options)
        {
            try
            {
                // For User objects, create a simplified version to avoid circular references
                if (obj is User user)
                {
                    var safeUser = new
                    {
                        user.Id,
                        user.Email,
                        user.FirstName,
                        user.LastName,
                        user.IsActive,
                        user.CreatedTime,
                        user.EmailConfirmed
                    };
                    return JsonSerializer.Serialize(safeUser, options);
                }

                return JsonSerializer.Serialize(obj, options);
            }
            catch (JsonException)
            {
                // If serialization fails, return a safe representation
                return $"{{\"Type\":\"{obj.GetType().Name}\",\"SerializationError\":\"Circular reference detected\"}}";
            }
        }
    }
}