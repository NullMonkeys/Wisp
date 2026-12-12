using Wisp.API.Updates;

namespace Wisp.API.Tests.Updates;

public sealed class SemVersionTests
{
    [Theory]
    [InlineData("1.4.2", 1, 4, 2, null)]
    [InlineData("v1.4.2", 1, 4, 2, null)]
    [InlineData("1.4.2-rc.1", 1, 4, 2, "rc.1")]
    [InlineData("1.4.2+abc123", 1, 4, 2, null)]
    [InlineData("v1.4.2-beta+abc123", 1, 4, 2, "beta")]
    public void Parses_versions_and_tags(string value, int major, int minor, int patch, string? prerelease)
    {
        SemVersion.TryParse(value, out var version).ShouldBeTrue();
        version.ShouldBe(new SemVersion(major, minor, patch, prerelease));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("latest")]
    [InlineData("1.4")]
    [InlineData("1.4.2.0")]
    [InlineData("1.4.2-")]
    [InlineData("1.4.2-rc..1")]
    [InlineData("99999999999.0.0")]
    public void Rejects_anything_else(string? value)
    {
        SemVersion.TryParse(value, out _).ShouldBeFalse();
    }

    [Theory]
    [InlineData("1.4.3", "1.4.2")]
    [InlineData("1.5.0", "1.4.9")]
    [InlineData("2.0.0", "1.99.99")]
    [InlineData("1.10.0", "1.9.0")]
    [InlineData("1.4.2", "1.4.2-rc.1")]
    [InlineData("1.4.2-rc.2", "1.4.2-rc.1")]
    [InlineData("1.4.2-rc.10", "1.4.2-rc.2")]
    [InlineData("1.4.2-rc", "1.4.2-beta")]
    [InlineData("1.4.2-rc.1", "1.4.2-rc")]
    [InlineData("1.4.2-alpha", "1.4.2-1")]
    public void Orders_newer_versions_first(string newer, string older)
    {
        SemVersion.TryParse(newer, out var a).ShouldBeTrue();
        SemVersion.TryParse(older, out var b).ShouldBeTrue();

        (a > b).ShouldBeTrue();
        (b < a).ShouldBeTrue();
    }

    [Fact]
    public void Ignores_the_tag_prefix_and_build_metadata_when_comparing()
    {
        SemVersion.TryParse("v1.4.2", out var tag).ShouldBeTrue();
        SemVersion.TryParse("1.4.2+abc123", out var build).ShouldBeTrue();

        tag.CompareTo(build).ShouldBe(0);
        tag.ToString().ShouldBe("1.4.2");
    }
}
