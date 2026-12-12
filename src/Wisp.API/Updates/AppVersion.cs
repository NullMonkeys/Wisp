using System.Reflection;

namespace Wisp.API.Updates;

internal sealed record AppVersion(string Value)
{
    public const string Development = "0.0.0-dev";

    public bool IsDevelopment => Value == Development;

    public static AppVersion FromAssembly(Assembly assembly) =>
        Parse(assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);

    public static AppVersion Parse(string? informationalVersion)
    {
        var version = informationalVersion?.Split('+', 2)[0].Trim();
        return new AppVersion(string.IsNullOrEmpty(version) ? Development : version);
    }
}
