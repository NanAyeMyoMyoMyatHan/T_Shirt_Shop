using System.Collections.Concurrent;
using System.Security.Cryptography;
using Customer_Model.Features.Auth;

namespace Customer_Ui.Services;

public sealed class CustomerAuthSession
{
    public string SessionId { get; set; } = string.Empty;

    public string AccessToken { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }

    public CustomerUserInfoModel Customer { get; set; } = new();
}

internal sealed class PendingCustomerLoginHandoff
{
    public string AccessToken { get; init; } = string.Empty;

    public DateTime ExpiresAt { get; init; }

    public CustomerUserInfoModel Customer { get; init; } = new();

    public DateTime HandoffExpiresAt { get; init; }
}

public sealed class CustomerAuthSessionStore
{
    private readonly ConcurrentDictionary<string, CustomerAuthSession> _sessions = new();
    private readonly ConcurrentDictionary<string, PendingCustomerLoginHandoff> _pendingHandoffs = new();

    public string CreatePendingHandoff(string accessToken, DateTime expiresAt, CustomerUserInfoModel customer)
    {
        CleanupExpired();

        var keyBytes = RandomNumberGenerator.GetBytes(32);
        var handoffKey = Convert.ToBase64String(keyBytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');

        _pendingHandoffs[handoffKey] = new PendingCustomerLoginHandoff
        {
            AccessToken = accessToken,
            ExpiresAt = expiresAt,
            Customer = customer,
            HandoffExpiresAt = DateTime.UtcNow.AddMinutes(1)
        };

        return handoffKey;
    }

    public CustomerAuthSession? CompleteHandoff(string handoffKey)
    {
        if (string.IsNullOrWhiteSpace(handoffKey))
        {
            return null;
        }

        if (!_pendingHandoffs.TryRemove(handoffKey, out var handoff) || handoff.HandoffExpiresAt <= DateTime.UtcNow)
        {
            return null;
        }

        var sessionId = Guid.NewGuid().ToString("N");
        var session = new CustomerAuthSession
        {
            SessionId = sessionId,
            AccessToken = handoff.AccessToken,
            ExpiresAt = handoff.ExpiresAt,
            Customer = handoff.Customer
        };

        _sessions[sessionId] = session;
        return session;
    }

    public CustomerAuthSession? GetSession(string? sessionId)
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

    public void UpdateCustomer(string? sessionId, CustomerUserInfoModel customer)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return;
        }

        if (_sessions.TryGetValue(sessionId, out var session))
        {
            session.Customer = customer;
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

        foreach (var item in _pendingHandoffs)
        {
            if (item.Value.HandoffExpiresAt <= now)
            {
                _pendingHandoffs.TryRemove(item.Key, out _);
            }
        }

        foreach (var item in _sessions)
        {
            if (item.Value.ExpiresAt <= now)
            {
                _sessions.TryRemove(item.Key, out _);
            }
        }
    }
}
