namespace BuildingBlocks.Core.CQRS.Command;

public interface ICommand<out TResult>;

public interface ICommand : ICommand<Unit>;

public readonly record struct Unit
{
    public static readonly Unit Value = new();
}

