using NetCord;
using NetCord.Rest;

namespace Wisp.Gateway.Components;

internal static class Extensions
{
    extension(Color)
    {
        public static Color Error => new(237, 66, 69);
        public static Color Warning => new(254, 231, 92);
        public static Color Success => new(87, 242, 135);
    }

    extension(ComponentContainerProperties card)
    {
        public InteractionMessageProperties ToMessage(bool ephemeral = true) => new()
        {
            Flags = ephemeral
                ? MessageFlags.IsComponentsV2 | MessageFlags.Ephemeral
                : MessageFlags.IsComponentsV2,
            Components = [card],
        };
    }
}
