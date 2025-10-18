using AuthenticationServer.Core.Entities;
using AuthenticationServer.Core.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace AuthenticationServer.Infrastructure.Interceptors
{
    public class AuditSaveChangesInterceptor : SaveChangesInterceptor
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<AuditSaveChangesInterceptor> _logger;

        public AuditSaveChangesInterceptor(IServiceProvider serviceProvider, ILogger<AuditSaveChangesInterceptor> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (eventData.Context != null)
            {
                await AuditChangesAsync(eventData.Context);
            }
            return result;
        }

        public override InterceptionResult<int> SavingChanges(
            DbContextEventData eventData,
            InterceptionResult<int> result)
        {
            if (eventData.Context != null)
            {
                // For synchronous calls, we'll capture the changes but log them asynchronously
                _ = Task.Run(async () => await AuditChangesAsync(eventData.Context));
            }
            return result;
        }

        private async Task AuditChangesAsync(DbContext context)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var auditService = scope.ServiceProvider.GetService<IAuditService>();
                
                if (auditService == null) return;

                var auditEntries = new List<AuditEntry>();
                
                // Capture changes before SaveChanges
                foreach (var entry in context.ChangeTracker.Entries())
                {
                    if (entry.Entity is AuditLog || entry.Entity is ApiAuditLog)
                        continue; // Skip audit tables themselves

                    if (entry.State == EntityState.Added ||
                        entry.State == EntityState.Modified ||
                        entry.State == EntityState.Deleted)
                    {
                        var auditEntry = CreateAuditEntry(entry);
                        auditEntries.Add(auditEntry);
                    }
                }

                // Log all captured changes
                foreach (var auditEntry in auditEntries)
                {
                    await LogAuditEntryAsync(auditService, auditEntry);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during audit logging");
            }
        }

        private static AuditEntry CreateAuditEntry(EntityEntry entry)
        {
            var auditEntry = new AuditEntry
            {
                EntityName = entry.Entity.GetType().Name,
                EntityId = GetEntityId(entry),
                Action = entry.State.ToString(),
                Timestamp = DateTime.UtcNow
            };

            // Capture original values for modified/deleted entities
            if (entry.State == EntityState.Modified || entry.State == EntityState.Deleted)
            {
                var originalValues = new Dictionary<string, object?>();
                foreach (var property in entry.OriginalValues.Properties)
                {
                    var propertyName = property.Name;
                    var originalValue = entry.OriginalValues[propertyName];
                    originalValues[propertyName] = originalValue;
                }
                auditEntry.OldValues = originalValues;
            }

            // Capture current values for added/modified entities
            if (entry.State == EntityState.Added || entry.State == EntityState.Modified)
            {
                var currentValues = new Dictionary<string, object?>();
                foreach (var property in entry.CurrentValues.Properties)
                {
                    var propertyName = property.Name;
                    var currentValue = entry.CurrentValues[propertyName];
                    currentValues[propertyName] = currentValue;
                }
                auditEntry.NewValues = currentValues;
            }

            // Capture changed properties for modified entities
            if (entry.State == EntityState.Modified)
            {
                auditEntry.ChangedProperties = entry.Properties
                    .Where(p => p.IsModified)
                    .Select(p => p.Metadata.Name)
                    .ToList();
            }

            return auditEntry;
        }

        private static string GetEntityId(EntityEntry entry)
        {
            var keyValues = new List<object>();
            
            foreach (var property in entry.Properties)
            {
                if (property.Metadata.IsPrimaryKey())
                {
                    var value = property.CurrentValue ?? property.OriginalValue;
                    if (value != null)
                        keyValues.Add(value);
                }
            }

            return keyValues.Count == 1 
                ? keyValues[0].ToString() ?? string.Empty
                : string.Join(",", keyValues);
        }

        private async Task LogAuditEntryAsync(IAuditService auditService, AuditEntry auditEntry)
        {
            var jsonOptions = new JsonSerializerOptions
            {
                ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles,
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
            };

            // Try to get HTTP context information
            Guid? userId = null;
            string? ipAddress = null;
            string? userAgent = null;

            try
            {
                using var scope = _serviceProvider.CreateScope();
                var httpContextAccessor = scope.ServiceProvider.GetService<IHttpContextAccessor>();
                
                if (httpContextAccessor?.HttpContext != null)
                {
                    var context = httpContextAccessor.HttpContext;
                    
                    // Try to get from items first (set by action filter)
                    if (context.Items.TryGetValue("AuditUserId", out var userIdObj) && userIdObj is Guid uid)
                        userId = uid;
                    else
                    {
                        // Fallback to claims
                        var userIdClaim = context.User?.FindFirst(ClaimTypes.NameIdentifier);
                        if (userIdClaim != null && Guid.TryParse(userIdClaim.Value, out var claimUserId))
                            userId = claimUserId;
                    }

                    if (context.Items.TryGetValue("AuditIpAddress", out var ipObj) && ipObj is string ip)
                        ipAddress = ip;
                    else
                        ipAddress = context.Connection.RemoteIpAddress?.ToString();

                    if (context.Items.TryGetValue("AuditUserAgent", out var uaObj) && uaObj is string ua)
                        userAgent = ua;
                    else
                        userAgent = context.Request.Headers["User-Agent"].ToString();
                }
            }
            catch (Exception ex)
            {
                // Log but don't fail audit logging
                _logger.LogWarning(ex, "Could not retrieve HTTP context for audit logging");
            }

            await auditService.LogAsync(
                entityName: auditEntry.EntityName,
                entityId: auditEntry.EntityId,
                action: auditEntry.Action,
                oldValues: auditEntry.OldValues,
                newValues: auditEntry.NewValues,
                userId: userId,
                ipAddress: ipAddress,
                userAgent: userAgent
            );
        }
    }

    internal class AuditEntry
    {
        public string EntityName { get; set; } = string.Empty;
        public string EntityId { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public Dictionary<string, object?>? OldValues { get; set; }
        public Dictionary<string, object?>? NewValues { get; set; }
        public List<string>? ChangedProperties { get; set; }
        public DateTime Timestamp { get; set; }
    }
}