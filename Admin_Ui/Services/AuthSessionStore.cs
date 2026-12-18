using System.Collections.Concurrent;
using System.Security.Cryptography;
using Admin_Model.Features.Auth;

namespace Admin_Ui.Services;

public sealed class AdminAuthSession
{
    public string SessionId { get; set; } = string.Empty;

    public string AccessToken { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }

    public AdminUserInfoModel User { get; set; } = new();

    public AdminRoleInfoModel Role { get; set; } = new();

    public IReadOnlyList<string> Permissions { get; set; } = Array.Empty<string>();
}

internal sealed class PendingLoginHandoff
{
    public LoginResponseModel LoginResponse { get; init; } = new();

    public DateTime ExpiresAt { get; init; }
}

public sealed class AuthSessionStore
{
    private readonly ConcurrentDictionary<string, AdminAuthSession> _sessions = new();
    private readonly ConcurrentDictionary<string, PendingLoginHandoff> _pendingHandoffs = new();

    public string CreatePendingHandoff(LoginResponseModel loginResponse)
    {
        CleanupExpired();

        var keyBytes = RandomNumberGenerator.GetBytes(32);
        var handoffKey = Convert.ToBase64String(keyBytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');

        _pendingHandoffs[handoffKey] = new PendingLoginHandoff
        {
            LoginResponse = loginResponse,
            ExpiresAt = DateTime.UtcNow.AddMinutes(1)
        };

        return handoffKey;
    }

    public AdminAuthSession? CompleteHandoff(string handoffKey)
    {
        if (string.IsNullOrWhiteSpace(handoffKey))
        {
            return null;
        }

        if (!_pendingHandoffs.TryRemove(handoffKey, out var handoff) || handoff.ExpiresAt <= DateTime.UtcNow)
        {
            return null;
        }

        var sessionId = Guid.NewGuid().ToString("N");
        var session = new AdminAuthSession
        {
            SessionId = sessionId,
            AccessToken = handoff.LoginResponse.AccessToken,
            ExpiresAt = handoff.LoginResponse.ExpiresAt,
            User = handoff.LoginResponse.User,
            Role = handoff.LoginResponse.Role,
            Permissions = handoff.LoginResponse.Permissions
        };

        _sessions[sessionId] = session;
        return session;
    }

    public AdminAuthSession? GetSession(string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return null;
        }

        if (!_sessions.TryGetValue(sessionId, out var session))
        {
            return null;
        }

        if (session.ExpiresAt <= DateTime.UtcNow)
        {
            _sessions.TryRemove(sessionId, out _);
            return null;
        }

        return session;
    }

    public void UpdatePermissions(string sessionId, IReadOnlyList<string> permissions)
    {
        if (_sessions.TryGetValue(sessionId, out var session))
        {
            session.Permissions = permissions;
        }
    }

    public void UpdateUser(string sessionId, AdminUserInfoModel user)
    {
        if (_sessions.TryGetValue(sessionId, out var session))
        {
            session.User = user;
        }
    }

    public void RemoveSession(string? sessionId)
    {
        if (!string.IsNullOrWhiteSpace(sessionId))
        {
            _sessions.TryRemove(sessionId, out _);
        }
    }

    private void CleanupExpired()
    {
        var now = DateTime.UtcNow;

        foreach (var entry in _pendingHandoffs)
        {
            if (entry.Value.ExpiresAt <= now)
            {
                _pendingHandoffs.TryRemove(entry.Key, out _);
            }
        }

        foreach (var entry in _sessions)
        {
            if (entry.Value.ExpiresAt <= now)
            {
                _sessions.TryRemove(entry.Key, out _);
            }
        }
    }
}
