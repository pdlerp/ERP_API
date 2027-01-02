using ERP_API.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Net.Http.Headers;
using System.Security.Cryptography;

namespace ERP_API.Services
{
    public abstract class DashboardAccess : IAuthorizationFilter
    {
        private readonly ITimeLimitedDataProtector _protector;

        public int UserID { get; private set; }

        protected DashboardAccess(IDataProtectionProvider provider, string purpose)
        {
            _protector = provider.CreateProtector(purpose).ToTimeLimitedDataProtector();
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
                    {
                        UserID = id;
                        return;
                    }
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
