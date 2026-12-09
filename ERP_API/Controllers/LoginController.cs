using ERP_API.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ERP_API.Interfaces;
using Microsoft.EntityFrameworkCore.Metadata.Internal;

namespace ERP_API.Controllers
{
    [Route("api/erplogin")]
    [ApiController]
    public class LoginController : ControllerBase
    {
        private readonly ILoginService _service;
        private readonly IWebHostEnvironment _appEnvironment;

        public LoginController(ILoginService service, IWebHostEnvironment appEnvironment)
        {
            _appEnvironment = appEnvironment;
            _service = service;
        }

        [HttpGet]
        [Route("getloginuser/{username}/{password}/{apkVersion}")]
        public async Task<IActionResult> GetLoginUserInfo(string username, string password, string apkVersion = "")
        {
            var appVersion = GetAppVersion();

            if (apkVersion != "V0002")
            {
                return NotFound(new { error = "Update your ERP App" });
            }

            var user = await _service.GetLoginUserInfo(username, password);

            if (user == null)
            {
                return NotFound(new { error = "NULL" });
            }

            user.AppVersion = appVersion;

            return Ok(user);
        }

        [HttpGet]
        public string GetAppVersion()
        {
            var version = "";
            var builder = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);

            IConfiguration configuration = builder.Build();

            // Read the settings
            var apkConfig = new ApkConfig();
            configuration.GetSection("ApkConfig").Bind(apkConfig);

            version = apkConfig.Version;
            return version;
        }
    }
}