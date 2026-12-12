using System.Net;

using FastEndpoints;

using JetBrains.Annotations;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

using NetCord.Rest;

using Wisp.API.Auth.ApiKeys;
using Wisp.Features.Workflows;
using Wisp.Redis.Exceptions;

namespace Wisp.API.Common;

[UsedImplicitly]
internal sealed class KnownExceptionProcessor : IGlobalPostProcessor
{
    public async Task PostProcessAsync(IPostProcessorContext context, CancellationToken ct)
    {
        if (!context.HasExceptionOccurred) return;

        var problem = context.ExceptionDispatchInfo.SourceException switch
        {
            RestException e => FromRestException(e),
            LockUnavailableException => (
                StatusCodes.Status409Conflict,
                "Someone else is already changing this. Please try again in a few seconds."),
            ApiKeyLimitReachedException e => (StatusCodes.Status409Conflict, e.Message),
            WorkflowLimitException e => (StatusCodes.Status409Conflict, e.Message),
            WorkflowConflictException e => (StatusCodes.Status409Conflict, e.Message),
            _ => default((int Status, string Detail)?),
        };

        if (problem is not var (status, detail)) return;

        context.MarkExceptionAsHandled();

        if (context.HttpContext.Response.HasStarted) return;

        var problemDetailsService = context.HttpContext.RequestServices
            .GetRequiredService<IProblemDetailsService>();

        context.HttpContext.Response.StatusCode = status;
        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context.HttpContext,
            ProblemDetails =
            {
                Status = status,
                Detail = detail
            },
        });
    }

    private static (int Status, string Detail) FromRestException(RestException e)
    {
        var status = e.StatusCode switch
        {
            HttpStatusCode.BadRequest => StatusCodes.Status400BadRequest,
            HttpStatusCode.Unauthorized => StatusCodes.Status401Unauthorized,
            HttpStatusCode.NotFound => StatusCodes.Status404NotFound,
            _ => StatusCodes.Status500InternalServerError,
        };

        return (status, status == StatusCodes.Status500InternalServerError ? "Internal server error" : e.Message);
    }
}
