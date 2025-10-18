using AuthenticationServer.Core.DTOs;
using AuthenticationServer.Core.Entities;
using AuthenticationServer.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AuthenticationServer.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class AuditController : ControllerBase
    {
        private readonly IAuditService _auditService;

        public AuditController(IAuditService auditService)
        {
            _auditService = auditService;
        }

        /// <summary>
        /// Get entity audit logs with optional filtering
        /// </summary>
        [HttpGet("entity-logs")]
        public async Task<ActionResult<IEnumerable<AuditLog>>> GetEntityAuditLogs(
            [FromQuery] string? entityName = null,
            [FromQuery] string? entityId = null,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            var logs = await _auditService.GetAuditLogsAsync(entityName, entityId, fromDate, toDate);
            return Ok(logs);
        }

        /// <summary>
        /// Get API call audit logs with optional filtering
        /// </summary>
        [HttpGet("api-logs")]
        public async Task<ActionResult<IEnumerable<ApiAuditLogDto>>> GetApiAuditLogs(
            [FromQuery] string? controllerName = null,
            [FromQuery] string? actionName = null,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            var logs = await _auditService.GetApiCallLogsAsync(controllerName, actionName, fromDate, toDate);
            return Ok(logs);
        }

        /// <summary>
        /// Get audit logs for a specific user
        /// </summary>
        [HttpGet("user/{userId}")]
        public async Task<ActionResult<IEnumerable<AuditLog>>> GetUserAuditLogs(
            Guid userId,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            var logs = await _auditService.GetAuditLogsAsync(null, userId.ToString(), fromDate, toDate);
            return Ok(logs);
        }

        /// <summary>
        /// Get audit logs for a specific entity type
        /// </summary>
        [HttpGet("entity/{entityName}")]
        public async Task<ActionResult<IEnumerable<AuditLog>>> GetEntityTypeAuditLogs(
            string entityName,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            var logs = await _auditService.GetAuditLogsAsync(entityName, null, fromDate, toDate);
            return Ok(logs);
        }
    }
}