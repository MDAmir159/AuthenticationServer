using AuthenticationServer.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Diagnostics;
using System.IO;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using System.Reflection;

namespace AuthenticationServer.Api.Filters
{
    /// <summary>
    /// Enhanced audit action filter that automatically detects and logs service method calls
    /// </summary>
    public class EnhancedAuditActionFilter : IAsyncActionFilter
    {
        private readonly ILogger<EnhancedAuditActionFilter> _logger;

        public EnhancedAuditActionFilter(ILogger<EnhancedAuditActionFilter> logger)
        {
            _logger = logger;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            // Skip health check endpoints
            if (IsHealthCheckEndpoint(context))
            {
                await next();
                return;
            }

            var stopwatch = Stopwatch.StartNew();
            var auditService = context.HttpContext.RequestServices.GetRequiredService<IAuditService>();
            
            var requestBody = await GetRequestBodyAsync(context);
            var userId = GetUserId(context);
            var ipAddress = context.HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
            var userAgent = context.HttpContext.Request.Headers["User-Agent"].ToString();
            var controllerName = context.Controller.GetType().Name.Replace("Controller", "");
            var actionName = context.ActionDescriptor.RouteValues["action"] ?? "Unknown";
            var httpMethod = context.HttpContext.Request.Method;

            // Store user context for the interceptor to use
            context.HttpContext.Items["AuditUserId"] = userId;
            context.HttpContext.Items["AuditIpAddress"] = ipAddress;
            context.HttpContext.Items["AuditUserAgent"] = userAgent;

            ActionExecutedContext? executedContext = null;
            string? responseBody = null;
            int statusCode = 200;
            string? errorMessage = null;
            string? stackTrace = null;

            try
            {
                executedContext = await next();
                
                responseBody = await ExtractResponseBodyAsync(executedContext);
                statusCode = ExtractStatusCode(executedContext);

                if (executedContext.Exception != null)
                {
                    statusCode = 500;
                    errorMessage = executedContext.Exception.Message;
                    stackTrace = executedContext.Exception.StackTrace;
                }
            }
            catch (Exception ex)
            {
                statusCode = 500;
                errorMessage = ex.Message;
                stackTrace = ex.StackTrace;
                throw;
            }
            finally
            {
                stopwatch.Stop();

                try
                {
                    await auditService.LogApiCallAsync(
                        controllerName: controllerName,
                        actionName: actionName,
                        httpMethod: httpMethod,
                        requestPath: context.HttpContext.Request.Path.ToString(),
                        queryString: context.HttpContext.Request.QueryString.ToString(),
                        requestBody: requestBody,
                        responseBody: responseBody,
                        statusCode: statusCode,
                        userId: userId,
                        ipAddress: ipAddress,
                        userAgent: userAgent,
                        duration: stopwatch.Elapsed,
                        errorMessage: errorMessage,
                        stackTrace: stackTrace
                    );
                }
                catch (Exception auditEx)
                {
                    _logger.LogError(auditEx, "Failed to log API audit information");
                }
            }
        }

        private static bool IsHealthCheckEndpoint(ActionExecutingContext context)
        {
            var controllerName = context.Controller.GetType().Name;
            return controllerName.Equals("HealthController", StringComparison.OrdinalIgnoreCase);
        }

        private static async Task<string?> GetRequestBodyAsync(ActionExecutingContext context)
        {
            try
            {
                var request = context.HttpContext.Request;
                
                // Only capture body for POST, PUT, PATCH requests
                if (request.Method == "GET" || request.Method == "DELETE")
                    return null;

                if (request.ContentLength == null || request.ContentLength == 0)
                    return null;

                // Enable buffering so we can read the stream multiple times
                request.EnableBuffering();
                
                using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
                var body = await reader.ReadToEndAsync();
                request.Body.Position = 0; // Reset position for the next middleware
                
                return string.IsNullOrWhiteSpace(body) ? null : body;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static async Task<string?> ExtractResponseBodyAsync(ActionExecutedContext context)
        {
            try
            {
                if (context.Result is ObjectResult objectResult)
                {
                    return System.Text.Json.JsonSerializer.Serialize(objectResult.Value);
                }
                else if (context.Result is JsonResult jsonResult)
                {
                    return System.Text.Json.JsonSerializer.Serialize(jsonResult.Value);
                }
                return null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static int ExtractStatusCode(ActionExecutedContext context)
        {
            if (context.Result is ObjectResult objectResult)
            {
                return objectResult.StatusCode ?? 200;
            }
            else if (context.Result is StatusCodeResult statusCodeResult)
            {
                return statusCodeResult.StatusCode;
            }
            return 200;
        }

        private static Guid? GetUserId(ActionExecutingContext context)
        {
            var userIdClaim = context.HttpContext.User?.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim != null && Guid.TryParse(userIdClaim.Value, out var userId))
            {
                return userId;
            }
            return null;
        }
    }
}