using AuthenticationServer.Core.Entities;
using AuthenticationServer.Core.Interfaces;
using AuthenticationServer.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Threading.Tasks;

namespace AuthenticationServer.Infrastructure.Repositories
{
    /// <summary>
    /// Base repository with automatic audit logging
    /// </summary>
    public interface IAuditableRepository<T> where T : BaseEntity
    {
        Task<T> AddAsync(T entity);
        Task<T> UpdateAsync(T entity);
        Task<bool> DeleteAsync(Guid id);
        Task<T?> GetByIdAsync(Guid id);
        Task<IEnumerable<T>> GetAllAsync();
        Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate);
    }

    /// <summary>
    /// Generic repository with automatic audit logging
    /// </summary>
    public class AuditableRepository<T> : IAuditableRepository<T> where T : BaseEntity
    {
        private readonly ApplicationDbContext _context;
        private readonly IAuditService _auditService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AuditableRepository(
            ApplicationDbContext context, 
            IAuditService auditService,
            IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _auditService = auditService;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<T> AddAsync(T entity)
        {
            _context.Set<T>().Add(entity);
            await _context.SaveChangesAsync();
            
            await LogAuditAsync(entity, "Create", null, entity);
            
            return entity;
        }

        public async Task<T> UpdateAsync(T entity)
        {
            var existing = await _context.Set<T>().FindAsync(entity.Id);
            if (existing == null)
                throw new ArgumentException($"{typeof(T).Name} not found");

            var oldValues = CloneEntity(existing);
            
            _context.Entry(existing).CurrentValues.SetValues(entity);
            await _context.SaveChangesAsync();
            
            await LogAuditAsync(entity, "Update", oldValues, entity);
            
            return existing;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var entity = await _context.Set<T>().FindAsync(id);
            if (entity == null)
                return false;

            entity.IsDeleted = true;
            entity.DeletedTime = DateTime.UtcNow;
            
            await _context.SaveChangesAsync();
            
            await LogAuditAsync(entity, "Delete", entity, null);
            
            return true;
        }

        public async Task<T?> GetByIdAsync(Guid id)
        {
            var entity = await _context.Set<T>().FindAsync(id);
            
            if (entity != null)
            {
                await LogAuditAsync(entity, "Read", null, null);
            }
            
            return entity;
        }

        public async Task<IEnumerable<T>> GetAllAsync()
        {
            var entities = await _context.Set<T>().ToListAsync();
            
            await LogAuditAsync(null, "ReadAll", null, new { Count = entities.Count });
            
            return entities;
        }

        public async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate)
        {
            var entities = await _context.Set<T>().Where(predicate).ToListAsync();
            
            await LogAuditAsync(null, "Query", null, new { Count = entities.Count, Predicate = predicate.ToString() });
            
            return entities;
        }

        private async Task LogAuditAsync(T? entity, string action, object? oldValues, object? newValues)
        {
            try
            {
                var userId = GetCurrentUserId();
                var ipAddress = GetCurrentIpAddress();
                var userAgent = GetCurrentUserAgent();

                await _auditService.LogAsync(
                    entityName: typeof(T).Name,
                    entityId: entity?.Id.ToString() ?? "Multiple",
                    action: action,
                    oldValues: oldValues,
                    newValues: newValues,
                    userId: userId,
                    ipAddress: ipAddress,
                    userAgent: userAgent
                );
            }
            catch (Exception)
            {
                // Don't fail the operation if audit logging fails
            }
        }

        private Guid? GetCurrentUserId()
        {
            var userIdClaim = _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim != null && Guid.TryParse(userIdClaim.Value, out var userId))
                return userId;
            return null;
        }

        private string? GetCurrentIpAddress()
        {
            return _httpContextAccessor.HttpContext?.Connection?.RemoteIpAddress?.ToString();
        }

        private string? GetCurrentUserAgent()
        {
            return _httpContextAccessor.HttpContext?.Request?.Headers["User-Agent"].ToString();
        }

        private static T CloneEntity(T entity)
        {
            // Simple clone implementation - you might want to use a more sophisticated approach
            var json = System.Text.Json.JsonSerializer.Serialize(entity);
            return System.Text.Json.JsonSerializer.Deserialize<T>(json) ?? entity;
        }
    }
}