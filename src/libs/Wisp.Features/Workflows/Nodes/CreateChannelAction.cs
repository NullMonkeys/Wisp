using NetCord;
using NetCord.Rest;

namespace Wisp.Features.Workflows.Nodes;

internal sealed class CreateChannelAction(RestClient rest) : IWorkflowNode
{
    public WorkflowNodeDefinition Definition { get; } = new("action.create_channel", WorkflowNodeKind.Action,
        "Create channel", "Makes a new text or voice channel.")
    {
        Inputs = [WorkflowPin.Run],
        Outputs = [WorkflowPin.Then, new("channel", WorkflowPinType.Channel, "channel") { Description = "The new channel" }],
        Fields =
        [
            new("name", WorkflowFieldKind.Template, "Name") { Required = true, MaxLength = 100 },
            new("channelType", WorkflowFieldKind.Choice, "Type")
            {
                Choices = [new("text", "Text"), new("voice", "Voice")],
                Default = WorkflowField.Value("text"),
            },
            new("category", WorkflowFieldKind.Category, "Category"),
            new("private", WorkflowFieldKind.Toggle, "Private")
            {
                Help = "Only admins, Wisp and the role below can see it.",
                Default = WorkflowField.Value(false),
            },
            new("visibleTo", WorkflowFieldKind.Role, "Also visible to"),
        ],
    };

    public async ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        var name = (await ctx.RenderAsync("name", ct)).Trim();
        if (name.Length == 0) throw new WorkflowException("The channel name came out empty.");
        if (name.Length > 100) name = name[..100];

        var voice = ctx.Field("channelType", "text") == "voice";
        var category = ctx.IdField("category");

        if (ctx.DryRun)
            return new NodeResult("then", $"Would create {(voice ? "voice" : "text")} channel {name}.");

        var channel = await rest.CreateGuildChannelAsync(ctx.GuildId,
            new GuildChannelProperties(name, voice ? ChannelType.VoiceGuildChannel : ChannelType.TextGuildChannel)
            {
                ParentId = category,
                PermissionOverwrites = ctx.Field("private", false) ? PrivateOverwrites(ctx) : null,
            }, ctx.Audit, ct);

        ctx.Output("channel", new WorkflowValue.Channel(channel.Id, channel.Name));
        return new NodeResult("then", $"Created <#{channel.Id}>.");
    }

    private static List<PermissionOverwriteProperties> PrivateOverwrites(WorkflowContext ctx)
    {
        List<PermissionOverwriteProperties> overwrites =
        [
            new(ctx.GuildId, PermissionOverwriteType.Role) { Denied = Permissions.ViewChannel },
            new(ctx.BotId, PermissionOverwriteType.User) { Allowed = Permissions.ViewChannel },
        ];

        if (ctx.IdField("visibleTo") is { } role)
            overwrites.Add(new(role, PermissionOverwriteType.Role) { Allowed = Permissions.ViewChannel });

        return overwrites;
    }
}
