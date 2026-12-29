using ERP_API.Models;

namespace ERP_API.Interfaces
{
    public interface ILoginService
    {
        public Task<UserList> GetLoginUserInfo(string username, string password, bool includeHRM = false);
       
    }
}
