namespace BuildingBlocks.Core.Model;

public interface IAuditableEntity
{
    DateTime? CreatedAt { get; set; }
    Guid? CreatedBy { get; set; }
    DateTime? LastModified { get; set; }
    Guid? LastModifiedBy { get; set; }
    bool IsDeleted { get; set; }
    long Version { get; set; }
}


public abstract record Entity<T> : IEntity<T>, IAuditableEntity
{
    public required T Id { get; set; }
    public DateTime? CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime? LastModified { get; set; }
    public Guid? LastModifiedBy { get; set; }
    public bool IsDeleted { get; set; }
    public long Version { get; set; }
}