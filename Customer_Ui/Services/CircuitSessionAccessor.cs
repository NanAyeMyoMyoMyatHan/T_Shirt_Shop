namespace Customer_Ui.Services;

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
                   .FindFirst(CustomerAuthenticationStateProvider.SessionIdClaimType)?.Value;
        set => _sessionId = value;
    }
}
