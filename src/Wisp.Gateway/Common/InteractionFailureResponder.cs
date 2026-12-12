using Microsoft.Extensions.Logging;

using NetCord;
using NetCord.Rest;
using NetCord.Services;

using Wisp.Gateway.Components;
using Wisp.Redis.Exceptions;

namespace Wisp.Gateway.Common;

internal static partial class InteractionFailureResponder
{
    public static async ValueTask RespondAsync(
        IFailResult failResult,
        Interaction interaction,
        string name,
        ILogger logger)
    {
        var errorId = Guid.NewGuid().ToString("N")[..8];

        ComponentContainerProperties card;

        switch (failResult)
        {
            case IExceptionResult { Exception: LockUnavailableException lockException }:
                LogLockUnavailable(logger, name, lockException.Resource, interaction.User.Id, interaction.GuildId);

                card = Cards.Warning("Hang on a moment",
                    "Someone else is already changing this. Please try again in a few seconds");
                break;
            case IExceptionResult exceptionResult:
                LogInteractionFailed(
                    logger, exceptionResult.Exception, name, interaction.User.Id, interaction.GuildId, errorId);

                card = Cards.Error("Something went wrong",
                    $"An unexpected error occurred while running `{name}`.\nPlease try again in a moment.",
                    $"Error ID: `{errorId}` • <t:{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}:R>");
                break;
            default:
                card = Cards.Warning("Can't do that", failResult.Message);
                break;
        }

        var response = card.ToMessage();

        try
        {
            await interaction.SendResponseAsync(InteractionCallback.Message(response));
        }
        catch (RestException)
        {
            // already responded or deferred
            try
            {
                await interaction.SendFollowupMessageAsync(response);
            }
            catch (Exception ex)
            {
                LogErrorMessageFailed(logger, ex, name);
            }
        }
    }

    [LoggerMessage(LogLevel.Information,
        "Interaction `{Interaction}` could not acquire lock {Resource} for user {UserId} in guild {GuildId}")]
    static partial void LogLockUnavailable(
        ILogger logger, string interaction, string resource, ulong userId, ulong? guildId);

    [LoggerMessage(LogLevel.Error,
        "Interaction `{Interaction}` failed for user {UserId} in guild {GuildId} (error ID {ErrorId})")]
    static partial void LogInteractionFailed(
        ILogger logger, Exception e, string interaction, ulong userId, ulong? guildId, string errorId);

    [LoggerMessage(LogLevel.Warning, "Failed to send error message for interaction `{Interaction}`")]
    static partial void LogErrorMessageFailed(ILogger logger, Exception e, string interaction);
}
