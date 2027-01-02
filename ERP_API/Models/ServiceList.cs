using ERP_API.Interfaces;
using ERP_API.Services;
using System.ComponentModel.Design;

namespace ERP_API.Models
{
    public class ServiceList
    {
        public static void RegisterServiceList(IServiceCollection services)
        {
            services.AddScoped<ILoginService, LoginService>();
            services.AddScoped<IDenimFabricService, DenimFabricService>();
            services.AddScoped<IGarmentsService, GarmentsService>();
            services.AddScoped<GarmentsAccess>();
            services.AddScoped<IBTLService, BTLService>();
            services.AddScoped<BTLAccess>();
            services.AddScoped<IHRMService, HRMService>();
            services.AddDataProtection();
            services.AddScoped<HRMAccess>();
        }
    }
}
