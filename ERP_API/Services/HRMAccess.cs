using ERP_API.Interfaces;
using ERP_API.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Net.Http.Headers;
using System.Security.Cryptography;

namespace ERP_API.Services
{
    public sealed class HRMAccess : IAsyncAuthorizationFilter
    {
        private readonly IHRMService _service;
        private readonly ITimeLimitedDataProtector _protector;

        public HRMAccess(IHRMService service, IDataProtectionProvider provider)
        {
            _service = service;
            _protector = provider.CreateProtector("ERP_API.HRM.v1").ToTimeLimitedDataProtector();
        }

        public async Task<string?> IssueAsync(UserList user)
        {
            if (user.UserID <= 0 || user.IsActive != 1 ||
                !await _service.CanAccessHRM(user.UserID, user.EmployeeID))
                return null;

            return _protector.Protect($"{user.UserID}:{user.EmployeeID}", TimeSpan.FromHours(8));
        }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            if (!AuthenticationHeaderValue.TryParse(context.HttpContext.Request.Headers.Authorization, out var header)
                || !header.Scheme.Equals("Bearer", StringComparison.OrdinalIgnoreCase)
                || string.IsNullOrEmpty(header.Parameter))
            {
                context.Result = new UnauthorizedResult();
                return;
            }

            string[] ids;
            try
            {
                ids = _protector.Unprotect(header.Parameter, out _).Split(':');
            }
            catch (Exception ex) when (ex is CryptographicException or FormatException)
            {
                context.Result = new UnauthorizedResult();
                return;
            }

            if (ids.Length != 2 || !int.TryParse(ids[0], out var userId) || !int.TryParse(ids[1], out var employeeId))
                context.Result = new UnauthorizedResult();
            else if (!await _service.CanAccessHRM(userId, employeeId))
                context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
        }
    }
}
