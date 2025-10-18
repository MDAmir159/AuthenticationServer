using System;
using System.ComponentModel.DataAnnotations;

public abstract class BaseEntity
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();
    
    public DateTime CreatedTime { get; set; } = DateTime.UtcNow;
    
    public Guid? CreatedBy { get; set; }
    
    public DateTime? UpdatedTime { get; set; }
    
    public Guid? UpdatedBy { get; set; }
    
    public DateTime? DeletedTime { get; set; }
    
    public Guid? DeletedBy { get; set; }
    
    public bool IsDeleted { get; set; } = false;
}