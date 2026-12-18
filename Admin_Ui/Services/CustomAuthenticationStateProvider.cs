using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Admin_Ui.API;
using Admin_Ui.Authorization;

namespace Admin_Ui.Services;

public sealed class CustomAuthenticationStateProvider : RevalidatingServerAuthenticationStateProvider
{
    public const string SessionIdClaimType = "sid";
    public const string ProfileImageClaimType = "profile_image_url";

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly AuthSessionStore _sessionStore;
    private readonly CircuitSessionAccessor _sessionAccessor;

    public CustomAuthenticationStateProvider(
        ILoggerFactory loggerFactory,
        IServiceScopeFactory scopeFactory,
        AuthSessionStore sessionStore,
        CircuitSessionAccessor sessionAccessor)
        : base(loggerFactory)
    {
        _scopeFactory = scopeFactory;
        _sessionStore = sessionStore;
        _sessionAccessor = sessionAccessor;
    }

    protected override TimeSpan RevalidationInterval => TimeSpan.FromMinutes(2);

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var baseState = await base.GetAuthenticationStateAsync();
        var principal = baseState.User;

        if (principal.Identity?.IsAuthenticated != true)
        {
            _sessionAccessor.SessionId = null;
            return AnonymousState();
        }

        var sessionId = principal.FindFirstValue(SessionIdClaimType);
        var session = _sessionStore.GetSession(sessionId);
        if (session is null)
        {
            _sessionAccessor.SessionId = null;
            return AnonymousState();
        }

        _sessionAccessor.SessionId = session.SessionId;
        var enrichedPrincipal = BuildPrincipal(session);
        return new AuthenticationState(enrichedPrincipal);
    }

    protected override async Task<bool> ValidateAuthenticationStateAsync(
        AuthenticationState authenticationState,
        CancellationToken cancellationToken)
    {
        var sessionId = authenticationState.User.FindFirstValue(SessionIdClaimType);
        var session = _sessionStore.GetSession(sessionId);
        if (session is null)
        {
            return false;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var apiServices = scope.ServiceProvider.GetRequiredService<ApiServices>();
        var permissionResult = await apiServices.GetPermissionsAsync(session.SessionId, cancellationToken);
        if (!permissionResult.IsSuccess || permissionResult.Data is null)
        {
            _sessionStore.RemoveSession(session.SessionId);
            return false;
        }

        _sessionStore.UpdatePermissions(session.SessionId, permissionResult.Data.Permissions);
        return true;
    }

    public async Task<bool> RefreshPermissionsAsync(CancellationToken cancellationToken = default)
    {
        var state = await base.GetAuthenticationStateAsync();
        var sessionId = state.User.FindFirstValue(SessionIdClaimType);
        var session = _sessionStore.GetSession(sessionId);
        if (session is null)
        {
            NotifyAuthenticationStateChanged(Task.FromResult(AnonymousState()));
            return false;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var apiServices = scope.ServiceProvider.GetRequiredService<ApiServices>();
        var permissionResult = await apiServices.GetPermissionsAsync(session.SessionId, cancellationToken);
        if (!permissionResult.IsSuccess || permissionResult.Data is null)
        {
            _sessionStore.RemoveSession(session.SessionId);
            _sessionAccessor.SessionId = null;
            NotifyAuthenticationStateChanged(Task.FromResult(AnonymousState()));
            return false;
        }

        _sessionStore.UpdatePermissions(session.SessionId, permissionResult.Data.Permissions);
        _sessionAccessor.SessionId = session.SessionId;
        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(BuildPrincipal(session))));
        return true;
    }

    public async Task<bool> RefreshProfileAsync(CancellationToken cancellationToken = default)
    {
        var state = await base.GetAuthenticationStateAsync();
        var sessionId = state.User.FindFirstValue(SessionIdClaimType);
        var session = _sessionStore.GetSession(sessionId);
        if (session is null)
        {
            NotifyAuthenticationStateChanged(Task.FromResult(AnonymousState()));
            return false;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var apiServices = scope.ServiceProvider.GetRequiredService<ApiServices>();
        var profileResult = await apiServices.GetCurrentAdminAsync(session.SessionId, cancellationToken);
        if (!profileResult.IsSuccess || profileResult.Data is null)
        {
            _sessionStore.RemoveSession(session.SessionId);
            _sessionAccessor.SessionId = null;
            NotifyAuthenticationStateChanged(Task.FromResult(AnonymousState()));
            return false;
        }

        _sessionStore.UpdateUser(session.SessionId, profileResult.Data.User);
        _sessionAccessor.SessionId = session.SessionId;
        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(BuildPrincipal(session))));
        return true;
    }

    public void NotifyLoggedOut(string? sessionId)
    {
        _sessionStore.RemoveSession(sessionId);
        _sessionAccessor.SessionId = null;
        NotifyAuthenticationStateChanged(Task.FromResult(AnonymousState()));
    }

    public static ClaimsPrincipal BuildPrincipal(AdminAuthSession session)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, session.User.UserId.ToString()),
            new(ClaimTypes.Name, session.User.FullName),
            new("username", session.User.Username),
            new(ClaimTypes.Email, session.User.Email),
            new(ClaimTypes.Role, session.User.Role),
            new(SessionIdClaimType, session.SessionId)
        };

        if (!string.IsNullOrWhiteSpace(session.User.ProfileImageUrl))
        {
            claims.Add(new Claim(ProfileImageClaimType, session.User.ProfileImageUrl));
        }

        foreach (var permission in session.Permissions)
        {
            claims.Add(new Claim(PermissionAuthorization.PermissionClaimType, permission));
        }

        var identity = new ClaimsIdentity(claims, "EverydayCookieAuth");
        return new ClaimsPrincipal(identity);
    }

    private static AuthenticationState AnonymousState()
    {
        return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
    }
}
