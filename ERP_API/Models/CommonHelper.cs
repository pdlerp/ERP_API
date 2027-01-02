
using Microsoft.AspNetCore.Http;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace ERP_API.Models
{
    public static class CommonHelper
    {
        public static string PasswordEncrypt(string Password)
        {
            var plainTextBytes = Encoding.UTF8.GetBytes(Reverse_String(Password));
            string EncryptedPassword = Convert.ToBase64String(plainTextBytes);
            return EncryptedPassword;
        }
        public static string Reverse_String(string Password)
        {
            char[] charArray = Password.ToCharArray();
            Array.Reverse(charArray);
            string strReversePassword = new string(charArray);
            return strReversePassword;
        }
    }
    #region Static Class
    public static class AppGlobalFields
    {
        public const string NEW = "<<--System Value-->>";
        public const string ProjectID = "3";
        public const string AdminMessage = "Please contact with IT department.";
    }
    public static class DBSource
    {
        public const string NEW = "<<--System Value-->>";

        public const string PDLERP = "PDLERP";
        public const string PDLHRM = "PDLHRM";
        public const string PDLGMT = "PDLGMT";
        public const string BTLERP = "BTLERP";
        public const string ERPUSERDB = "ERPUSERDB";
    }
    #endregion Static Class

}
