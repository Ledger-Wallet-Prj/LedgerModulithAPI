using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Core.CQRS.Query;

internal sealed class QueryDispatcher(IServiceProvider provider) : IQueryDispatcher
{
    public Task<TResult> QueryAsync<TResult>(IQuery<TResult> query, CancellationToken cancellationToken = default)
    {
        var handlerType = typeof(IQueryHandler<,>).MakeGenericType(query.GetType(), typeof(TResult));
        dynamic handler = provider.GetRequiredService(handlerType);
        return handler.HandleAsync((dynamic)query, cancellationToken);
    }
}