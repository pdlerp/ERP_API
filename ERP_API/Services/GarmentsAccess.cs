using Microsoft.AspNetCore.DataProtection;

namespace ERP_API.Services
{
    public sealed class GarmentsAccess : DashboardAccess
    {
        public GarmentsAccess(IDataProtectionProvider provider) : base(provider, "ERP_API.Garments.v1") { }
    }
}
