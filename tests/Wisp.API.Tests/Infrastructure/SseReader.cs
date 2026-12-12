using System.Text;
using System.Text.Json;

namespace Wisp.API.Tests.Infrastructure;

internal sealed record SseFrame(string? Id, string? Event, string Data)
{
    public JsonElement Json => JsonDocument.Parse(Data).RootElement;
}

internal sealed class SseReader(Stream body) : IDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly StreamReader _reader = new(body, Encoding.UTF8);

    public async Task<SseFrame> NextAsync(CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(Timeout);

        string? id = null, name = null;
        var data = new List<string>();

        while (await _reader.ReadLineAsync(timeout.Token) is { } line)
        {
            if (line.Length == 0)
            {
                if (data.Count == 0 && name is null) continue;
                return new SseFrame(id, name, string.Join('\n', data));
            }

            var colon = line.IndexOf(':');
            var field = colon < 0 ? line : line[..colon];
            var value = colon < 0 ? "" : line[(colon + 1)..].TrimStart(' ');

            switch (field)
            {
                case "id": id = value; break;
                case "event": name = value; break;
                case "data": data.Add(value); break;
            }
        }

        throw new EndOfStreamException("the event stream ended");
    }

    public void Dispose() => _reader.Dispose();
}
