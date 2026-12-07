
using System.Collections.Concurrent;

namespace ITHelpdesk.API.Services;

public class ChatPresenceTracker
{
    private readonly ConcurrentDictionary<Guid, HashSet<string>> _connections = new();
    private readonly object _lock = new();

    public bool AddConnection(Guid userId, string connectionId)
    {
        lock (_lock)
        {
            var userConnections = _connections.GetOrAdd(
                userId,
                _ => new HashSet<string>());

            var wasOffline = userConnections.Count == 0;

            userConnections.Add(connectionId);

            return wasOffline;
        }
    }

    public bool RemoveConnection(Guid userId, string connectionId)
    {
        lock (_lock)
        {
            if (!_connections.TryGetValue(userId, out var userConnections))
                return false;

            userConnections.Remove(connectionId);

            if (userConnections.Count > 0)
                return false;

            _connections.TryRemove(userId, out _);

            return true;
        }
    }

    public IReadOnlyCollection<Guid> GetOnlineUsers()
    {
        lock (_lock)
        {
            return _connections.Keys.ToArray();
        }
    }

    public bool IsOnline(Guid userId)
    {
        lock (_lock)
        {
            return _connections.ContainsKey(userId);
        }
    }
}
