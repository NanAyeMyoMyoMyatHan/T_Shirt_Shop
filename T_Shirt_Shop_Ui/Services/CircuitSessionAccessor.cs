using T_Shirt_Shop_Ui.Authorization;

namespace T_Shirt_Shop_Ui.Services;

public sealed class CircuitSessionAccessor
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CircuitSessionAccessor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private string? _sessionId;

    public string? SessionId
    {
        get => _sessionId
               ?? _httpContextAccessor.HttpContext?.User
                   .FindFirst(CustomAuthenticationStateProvider.SessionIdClaimType)?.Value;
        set => _sessionId = value;
    }
}
