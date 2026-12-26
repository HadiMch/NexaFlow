
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace NexaFlow.API.Services.Security;

public sealed class WorkspaceExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not BadHttpRequestException error || error.StatusCode is not (400 or 401 or 403))
        {
            return false;
        }

        if (context.Response.HasStarted)
            return false;

        context.Response.StatusCode = error.StatusCode;

        var problem = new ProblemDetails
        {
            Status = error.StatusCode,
            Title = error.StatusCode switch
            {
                400 => "Bad Request",
                401 => "Unauthorized",
                403 => "Forbidden",
                _ => "Request Error"
            }
        };

        await context.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}