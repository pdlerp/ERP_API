using ERP_API.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Net.Http.Headers;
using System.Security.Cryptography;

namespace ERP_API.Services
{
    // The mobile app has no PDLGMT browser session. Use a separate sign-in token for this dashboard.
    public sealed class GarmentsAccess : IAuthorizationFilter
    {
        private readonly ITimeLimitedDataProtector _protector;

        public GarmentsAccess(IDataProtectionProvider provider)
        {
            _protector = provider.CreateProtector("ERP_API.Garments.v1").ToTimeLimitedDataProtector();
        }

        public string? Issue(UserList user)
        {
            if (user.UserID <= 0 || user.IsActive != 1 || user.IsAuthorizedLogin != 1)
                return null;

            return _protector.Protect(user.UserID.ToString(), TimeSpan.FromHours(8));
        }

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            if (AuthenticationHeaderValue.TryParse(context.HttpContext.Request.Headers.Authorization, out var header)
                && header.Scheme.Equals("Bearer", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(header.Parameter))
            {
                try
                {
                    if (int.TryParse(_protector.Unprotect(header.Parameter, out _), out int id) && id > 0)
                        return;
                }
                catch (Exception ex) when (ex is CryptographicException or FormatException)
                {
                    // Invalid or expired sign-in.
                }
            }

            context.Result = new UnauthorizedResult();
        }
    }
}
