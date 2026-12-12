namespace Wisp.Redis.Exceptions;

public class LockUnavailableException(string resource)
    : Exception($"Could not acquire lock for {resource}")
{
    public string Resource { get; } = resource;
}
