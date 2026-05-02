namespace InvoiceImporter.SharedKernel.Extensions;

/// <summary>
/// Extension methods for <see cref="IPrincipal"/> and <see cref="IIdentity"/> .
/// </summary>
public static class PrincipalExtensions
{
    /// <summary>
    /// Gets the subject identifier.
    /// </summary>
    /// <param name="principal">The principal.</param>
    /// <returns>The value of the subject identifier claim.</returns>
    [DebuggerStepThrough]
    public static string GetSubjectId(this IPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);
        ArgumentNullException.ThrowIfNull(principal.Identity);
        return principal.Identity.GetSubjectId();
    }

    /// <summary>
    /// Gets the subject identifier.
    /// </summary>
    /// <param name="identity">The identity.</param>
    /// <returns>The value of the subject identifier claim.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the identity is not a <see cref="ClaimsIdentity"/> or the sub claim is missing.</exception>
    [DebuggerStepThrough]
    public static string GetSubjectId(this IIdentity identity)
    {
        ArgumentNullException.ThrowIfNull(identity);
        var id = identity as ClaimsIdentity ?? throw new InvalidOperationException($"Identity must be a {nameof(ClaimsIdentity)}.");
        // Check both the mapped ClaimTypes.NameIdentifier and the raw "sub" claim (Auth0 with MapInboundClaims=false)
        var claim = id.FindFirst(ClaimTypes.NameIdentifier)
            ?? id.FindFirst("sub")
            ?? throw new InvalidOperationException("sub claim is missing");
        return claim.Value;
    }

    /// <summary>
    /// Gets the display name.
    /// </summary>
    /// <param name="principal">The principal.</param>
    [DebuggerStepThrough]
    public static string GetDisplayName(this ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);
        ArgumentNullException.ThrowIfNull(principal.Identity);
        var name = principal.Identity.Name;

        if (!string.IsNullOrEmpty(name))
        {
            return name;
        }

        var sub = principal.FindFirst(ClaimTypes.Name);
        if (sub != null)
        {
            return sub.Value;
        }

        return string.Empty;
    }

    /// <summary>
    /// Gets the tenant identifier.
    /// </summary>
    /// <param name="principal">The principal.</param>
    /// <returns>The tenant identifier, or <see cref="string.Empty"/> if not present.</returns>
    [DebuggerStepThrough]
    public static string GetTenant(this ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);
        return principal.FindFirst(ApplicationClaimTypes.TenantId)?.Value ?? string.Empty;
    }

    /// <summary>
    /// Gets the permissions.
    /// </summary>
    /// <param name="principal">The principal.</param>
    /// <returns>All permission values from the principal's claims.</returns>
    [DebuggerStepThrough]
    public static IEnumerable<string> GetPermissions(this ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);
        return principal.FindAll(ApplicationClaimTypes.Permissions).Select(c => c.Value);
    }

    /// <summary>
    /// Determines whether this instance is authenticated.
    /// </summary>
    /// <param name="principal">The principal.</param>
    /// <returns>
    ///   <c>true</c> if the specified principal is authenticated; otherwise, <c>false</c>.
    /// </returns>
    [DebuggerStepThrough]
    public static bool IsAuthenticated(this IPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);
        ArgumentNullException.ThrowIfNull(principal.Identity);
        return principal.Identity.IsAuthenticated;
    }
}