using FastEndpoints;

using FluentValidation;

using JetBrains.Annotations;

namespace Wisp.API.Endpoints.Users.ApiKeys.CreateApiKey;

internal sealed record CreateApiKeyRequest
{
    public string Name { get; init; } = "";
    public int? ExpiresInDays { get; init; }
}

[UsedImplicitly]
internal sealed class Validator : Validator<CreateApiKeyRequest>
{
    public const int MaxNameLength = 64;
    public const int MaxExpiresInDays = 365;

    public Validator()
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
