using System.Security.Claims;
using Microsoft.AspNetCore.Identity;

namespace Lynxford.Identity;

// The claims a role brings into a session. The role's type is known only when Identity is set up, hence the interface.
internal interface IRoleClaims
{
    Task<IList<Claim>> OfAsync(string roleName);
}

internal sealed class RoleClaims<TRole>(RoleManager<TRole> roles) : IRoleClaims where TRole : class
{
    public async Task<IList<Claim>> OfAsync(string roleName) =>
        roles.SupportsRoleClaims && await roles.FindByNameAsync(roleName) is { } role ? await roles.GetClaimsAsync(role) : [];
}
