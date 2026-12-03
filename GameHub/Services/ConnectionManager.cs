using System.Collections.Concurrent;

namespace GameHub.Services;

public class ConnectionManager
{
    private readonly ConcurrentDictionary<string, int>
        _connections = new();

    // 添加连接
    public void Add(int userId, string connectionId)
    {
        _connections[connectionId] = userId;
    }

    // 删除连接
    public void Remove(string connectionId)
    {
        _connections.TryRemove(connectionId, out _);
    }

    // 获取指定用户的所有连接
    public string[] GetConnections(int userId)
    {
        return _connections
            .Where(c => c.Value == userId)
            .Select(c => c.Key)
            .ToArray();
    }
}