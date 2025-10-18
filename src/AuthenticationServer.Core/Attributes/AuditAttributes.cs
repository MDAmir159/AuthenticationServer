using System;

namespace AuthenticationServer.Core.Attributes
{
    /// <summary>
    /// Attribute to mark methods or classes for automatic audit logging
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
    public class AuditableAttribute : Attribute
    {
        public string? EntityName { get; set; }
        public string? Action { get; set; }
        public bool LogParameters { get; set; } = true;
        public bool LogResult { get; set; } = true;
        public string? Description { get; set; }

        public AuditableAttribute(string? entityName = null, string? action = null)
        {
            EntityName = entityName;
            Action = action;
        }
    }

    /// <summary>
    /// Attribute to exclude methods from audit logging
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
    public class NoAuditAttribute : Attribute
    {
    }

    /// <summary>
    /// Attribute to mark sensitive parameters that should not be logged
    /// </summary>
    [AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property, AllowMultiple = false)]
    public class SensitiveDataAttribute : Attribute
    {
    }
}