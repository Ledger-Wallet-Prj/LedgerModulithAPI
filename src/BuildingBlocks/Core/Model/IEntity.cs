namespace BuildingBlocks.Core.Model;


public interface IEntity<out T>
{
    T Id { get; }
}

public interface IConcurrencyEntity
{
    long Version { get; set; }
}

public interface ICreatedEntity
{
    DateTimeOffset CreatedAt { get; set; }
    Guid? CreatedBy { get; set; }
}

public interface IModifiedEntity
{
    DateTimeOffset? UpdatedAt { get; set; }
    Guid? UpdatedBy { get; set; }
}

public interface ISoftDeletable
{
    bool IsDeleted { get; set; }
    DateTimeOffset? DeletedAt { get; set; }
    Guid? DeletedBy { get; set; }
}