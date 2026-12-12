namespace Wisp.Testing;

// random discord-style ids
public static class RandomId
{
    // within long range, since the database stores ids as bigint
    public static ulong Next() => (ulong)Random.Shared.NextInt64(1L << 40, long.MaxValue);
}
