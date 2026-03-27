namespace InvoiceImporter.Api.Services;

internal sealed class UserIdentity(IHttpContextAccessor httpContextAccessor, IStringLocalizer<UserIdentity> localizer) : IUserIdentity
{
    public IIdentity GetIdentity()
    {
        var identity = httpContextAccessor.HttpContext?.User?.Identity ?? throw new InvalidOperationException(localizer[LocalizationKeys.UserNotAuthenticatedKey]);

        return identity;
    }
}
