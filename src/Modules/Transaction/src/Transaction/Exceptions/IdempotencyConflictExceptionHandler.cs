using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace Transaction.Transaction.Exceptions;

/// <summary>
/// Maps Marten's duplicate-stream failure (two concurrent requests with the same Idempotency-Key) to 409.
/// Matched by type name so it does not depend on which Marten/JasperFx namespace the exception lives in.
/// Register with: services.AddExceptionHandler&lt;IdempotencyConflictExceptionHandler&gt;(); app.UseExceptionHandler();
/// </summary>
public sealed class IdempotencyConflictExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        for (Exception? ex = exception; ex is not null; ex = ex.InnerException)
        {
            if (ex.GetType().Name != "ExistingStreamIdCollisionException")
                continue;

            context.Response.StatusCode = StatusCodes.Status409Conflict;
            await context.Response.WriteAsJsonAsync(new
            {
                status = 409,
                title = "Duplicate request",
                detail = "A transaction with this Idempotency-Key is already being processed."
            }, ct);
            return true;
        }

        return false;
    }
}