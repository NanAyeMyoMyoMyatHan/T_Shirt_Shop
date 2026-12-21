using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Customer_Ui.API;

namespace Customer_Ui.Services;

public sealed class CustomerAuthenticationStateProvider : RevalidatingServerAuthenticationStateProvider
{
    public const string SessionIdClaimType = "sid";
    public const string ProfileImageClaimType = "profile_image_url";

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly CustomerAuthSessionStore _sessionStore;
    private readonly CircuitSessionAccessor _sessionAccessor;

    public CustomerAuthenticationStateProvider(
        ILoggerFactory loggerFactory,
        IServiceScopeFactory scopeFactory,
        CustomerAuthSessionStore sessionStore,
        CircuitSessionAccessor sessionAccessor)
        : base(loggerFactory)
    {
        _scopeFactory = scopeFactory;
        _sessionStore = sessionStore;
        _sessionAccessor = sessionAccessor;
    }

    protected override TimeSpan RevalidationInterval => TimeSpan.FromMinutes(5);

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
        var apiServices = scope.ServiceProvider.GetRequiredService<CustomerApiServices>();
        var currentCustomerResult = await apiServices.GetCurrentCustomerAsync(session.SessionId, cancellationToken);
        if (!currentCustomerResult.IsSuccess || currentCustomerResult.Data is null)
        {
            _sessionStore.RemoveSession(session.SessionId);
            return false;
        }

        return true;
    }

    public void NotifyProfileUpdated(Customer_Model.Features.Auth.CustomerUserInfoModel customer)
    {
        var session = _sessionStore.GetSession(_sessionAccessor.SessionId);
        if (session is null)
        {
            return;
        }

        _sessionStore.UpdateCustomer(session.SessionId, customer);
        var updatedPrincipal = BuildPrincipal(session);
        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(updatedPrincipal)));
    }

    public static ClaimsPrincipal BuildPrincipal(CustomerAuthSession session)
    {
        var claims = new List<Claim>
        {
            new(SessionIdClaimType, session.SessionId),
            new(ClaimTypes.NameIdentifier, session.Customer.UserId.ToString()),
            new(ClaimTypes.Name, session.Customer.FullName),
            new("username", session.Customer.Username),
            new(ClaimTypes.Email, session.Customer.Email),
            new(ClaimTypes.Role, session.Customer.Role)
        };

        if (!string.IsNullOrWhiteSpace(session.Customer.ProfileImageUrl))
        {
            claims.Add(new Claim(ProfileImageClaimType, session.Customer.ProfileImageUrl));
        }

        var identity = new ClaimsIdentity(claims, "CustomerCookie");
        return new ClaimsPrincipal(identity);
    }

    private static AuthenticationState AnonymousState()
    {
        return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
    }
}
