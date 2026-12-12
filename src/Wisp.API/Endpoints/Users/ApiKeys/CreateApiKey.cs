using FastEndpoints;

using FluentValidation;

using JetBrains.Annotations;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

using Wisp.API.Auth;
using Wisp.API.Auth.ApiKeys;

namespace Wisp.API.Endpoints.Users.ApiKeys;

internal sealed class CreateApiKey(IApiKeyService apiKeys, TimeProvider time)
    : Endpoint<CreateApiKeyRequest, CreatedApiKeyResponse>
{
    public override void Configure()
    {
        Post("/");
        Group<ApiKeys>();
        Summary(s =>
        {
            s.Summary = "Create API key";
            s.Description = "The full key is only returned here, once. "
                            + $"A user can have at most {IApiKeyService.MaxActiveKeys} keys that haven't expired";
            s.Response<CreatedApiKeyResponse>(StatusCodes.Status201Created, "The new key");
        });
        Description(d => d
            .WithName("Create API key")
            .ClearDefaultProduces(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status409Conflict));
    }

    public override async Task HandleAsync(CreateApiKeyRequest req, CancellationToken ct)
    {
        if (await HttpContext.GetDiscordSessionAsync(ct) is null || User.DiscordUserId is not { } userId)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        var expiresAt = req.ExpiresInDays is { } days ? time.GetUtcNow().AddDays(days) : (DateTimeOffset?)null;
        var created = await apiKeys.CreateAsync(userId, req.Name.Trim(), expiresAt, ct);

        await Send.ResponseAsync(
            new CreatedApiKeyResponse { Key = created.Key, ApiKey = ApiKeyDto.From(created.ApiKey) },
            StatusCodes.Status201Created,
            ct);
    }
}

internal sealed record CreateApiKeyRequest
{
    public string Name { get; init; } = "";
    public int? ExpiresInDays { get; init; }
}

[UsedImplicitly]
internal sealed class CreateApiKeyValidator : Validator<CreateApiKeyRequest>
{
    public const int MaxNameLength = 64;
    public const int MaxExpiresInDays = 365;

    public CreateApiKeyValidator()
    {
        RuleFor(x => x.Name)
            .Cascade(CascadeMode.Stop)
            .Must(name => !string.IsNullOrWhiteSpace(name))
            .WithMessage("Give the key a name.")
            .Must(name => name.Trim().Length <= MaxNameLength)
            .WithMessage($"Keep the name to {MaxNameLength} characters or fewer.");

        RuleFor(x => x.ExpiresInDays)
            .InclusiveBetween(1, MaxExpiresInDays)
            .When(x => x.ExpiresInDays is not null)
            .WithMessage($"A key can last between 1 and {MaxExpiresInDays} days, or never expire.");
    }
}

internal sealed record CreatedApiKeyResponse
{
    public required string Key { get; init; }
    public required ApiKeyDto ApiKey { get; init; }
}
