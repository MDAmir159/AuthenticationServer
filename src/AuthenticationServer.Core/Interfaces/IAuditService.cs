using AuthenticationServer.Core.DTOs;
using AuthenticationServer.Core.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AuthenticationServer.Core.Interfaces
{
    public interface IAuditService
    {
        Task LogAsync(string entityName, string entityId, string action, object? oldValues, object? newValues, Guid? userId, string? ipAddress, string? userAgent);
        Task LogApiCallAsync(string controllerName, string actionName, string httpMethod, string? requestPath, string? queryString, string? requestBody, string? responseBody, int statusCode, Guid? userId, string? ipAddress, string? userAgent, TimeSpan duration, string? errorMessage = null, string? stackTrace = null);
        Task<IEnumerable<AuditLog>> GetAuditLogsAsync(string? entityName = null, string? entityId = null, DateTime? fromDate = null, DateTime? toDate = null);
        Task<IEnumerable<ApiAuditLogDto>> GetApiCallLogsAsync(string? controllerName = null, string? actionName = null, DateTime? fromDate = null, DateTime? toDate = null);
    }
}