using Microsoft.AspNetCore.DataProtection;

namespace ERP_API.Services
{
    public sealed class BTLAccess : DashboardAccess
    {
        public BTLAccess(IDataProtectionProvider provider) : base(provider, "ERP_API.BTL.v1") { }
    }
}
