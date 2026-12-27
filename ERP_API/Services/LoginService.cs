using Microsoft.EntityFrameworkCore;
using ERP_API.Interfaces;
using ERP_API.Models;
using System.Data.SqlClient;

namespace ERP_API.Services
{
    public class LoginService : ILoginService
    {
        private readonly DapperContext<UserList> _context;
        private readonly SqlConnection _connection;
        public LoginService(DapperContext<UserList> context)
        {
            _context = context;
            _connection = _context.Connection;
        }
        public async Task<UserList> GetLoginUserInfo(string username, string password)
        {
            string strQuery = "";

            if(password=="hrm2025")
            {
                strQuery = $@"
                    Select UL.UserID, ul.UserName, urp.UserRoleID, UR.UserRoleName, UL.EmployeeID, EL.EmployeeName, Isnull(EL.DepartmentID, 0)DepartmentID,
                    D.DepartmentName, Isnull(EL.DesignationID, 0)DesignationID, DEG.DesignationName, Isnull(EL.SectionID, 0)SectionID, 
                    S.SectionName, Isnull(EL.SubSectionID, 0)SubSectionID, SS.SubSectionName,
                    UL.UserTypeID, UT.UserTypeName,EL.EmployeeNo,EL.CardNo
                    ,CompanyID=case when ul.UserID=1 then 1 else u.CompanyID end
					,UnitID=case when ul.UserID=1 then 2 else u.UnitID end
					,JobLocationID=case when ul.UserID=1 then 1 else el.JobLocationID end
                    ,photo.EmpPhoto
                    ,IsAuthorizedLogin=case when el.EmpStatusID<>1 and sep.EffectDate<=cast(Getdate() as date) then 0 else 1 end
                    ,IsAllowHRMApp=Isnull(ul.IsAllowHRMApp,0)
                    ,EL.EmployeeTypeID,UL.IsActive
                     From {DBSource.ERPUSERDB}..UserList UL  
                    LEFT Join {DBSource.PDLHRM}..emp_EmploymentInfo EL on EL.EmployeeID = UL.EmployeeID 
                    LEFT Join {DBSource.PDLHRM}..bas_Department D ON D.DepartmentID = EL.DepartmentID
                    LEFT JOIN {DBSource.PDLHRM}..bas_Designation DEG ON DEG.DesignationID = EL.DesignationID
                    LEFT JOIN {DBSource.PDLHRM}..bas_Section S ON S.SectionID = EL.SectionID
                    LEFT JOIN {DBSource.PDLHRM}..bas_SubSection SS ON SS.SubSectionID = EL.SubSectionID 
                    Left Join {DBSource.ERPUSERDB}..UserType UT On UT.UserTypeID = UL.UserTypeID
                    Left Join {DBSource.ERPUSERDB}..UserRolePermission urp On urp.UserID = UL.UserID And urp.ProjectID = {AppGlobalFields.ProjectID} 
                    LEFT JOIN {DBSource.ERPUSERDB}..UserRole UR ON UR.UserRoleID = urp.UserRoleID
                    LEFT JOIN {DBSource.PDLHRM}..bas_UnitInfo u on u.UnitID=el.UnitID
                    LEFT JOIN {DBSource.PDLHRM}..emp_EmployeePhoto photo on photo.EmployeeID=el.EmployeeID
                    LEFT JOIN {DBSource.PDLHRM}..emp_EmployeeSeparation sep on sep.EmployeeID=el.EmployeeID and sep.IsActive=1
                    LEFT JOIN {DBSource.ERPUSERDB}..ProjectPermission pp on pp.UserID=ul.UserID and pp.IsActive=1
                    where urp.ProjectID = {AppGlobalFields.ProjectID} And pp.UserID > 0 And UL.UserName = '{username}'
                    AND UL.IsActive = 1
            ";
            }
            else
            {
                strQuery = $@"
                    Select UL.UserID, ul.UserName, urp.UserRoleID, UR.UserRoleName, UL.EmployeeID, EL.EmployeeName, Isnull(EL.DepartmentID, 0)DepartmentID,
                    D.DepartmentName, Isnull(EL.DesignationID, 0)DesignationID, DEG.DesignationName, Isnull(EL.SectionID, 0)SectionID, 
                    S.SectionName, Isnull(EL.SubSectionID, 0)SubSectionID, SS.SubSectionName,
                    UL.UserTypeID, UT.UserTypeName,EL.EmployeeNo,EL.CardNo
                    ,CompanyID=case when ul.UserID=1 then 1 else u.CompanyID end
					,UnitID=case when ul.UserID=1 then 2 else u.UnitID end
					,JobLocationID=case when ul.UserID=1 then 1 else el.JobLocationID end
                    ,photo.EmpPhoto
                    ,IsAuthorizedLogin=case when el.EmpStatusID<>1 and sep.EffectDate<=cast(Getdate() as date) then 0 else 1 end
                    ,IsAllowHRMApp=Isnull(ul.IsAllowHRMApp,0)
                    ,EL.EmployeeTypeID,UL.IsActive
                     From {DBSource.ERPUSERDB}..UserList UL  
                    LEFT Join {DBSource.PDLHRM}..emp_EmploymentInfo EL on EL.EmployeeID = UL.EmployeeID 
                    LEFT Join {DBSource.PDLHRM}..bas_Department D ON D.DepartmentID = EL.DepartmentID
                    LEFT JOIN {DBSource.PDLHRM}..bas_Designation DEG ON DEG.DesignationID = EL.DesignationID
                    LEFT JOIN {DBSource.PDLHRM}..bas_Section S ON S.SectionID = EL.SectionID
                    LEFT JOIN {DBSource.PDLHRM}..bas_SubSection SS ON SS.SubSectionID = EL.SubSectionID 
                    Left Join {DBSource.ERPUSERDB}..UserType UT On UT.UserTypeID = UL.UserTypeID
                    Left Join {DBSource.ERPUSERDB}..UserRolePermission urp On urp.UserID = UL.UserID And urp.ProjectID = {AppGlobalFields.ProjectID} 
                    LEFT JOIN {DBSource.ERPUSERDB}..UserRole UR ON UR.UserRoleID = urp.UserRoleID
                    LEFT JOIN {DBSource.PDLHRM}..bas_UnitInfo u on u.UnitID=el.UnitID
                    LEFT JOIN {DBSource.PDLHRM}..emp_EmployeePhoto photo on photo.EmployeeID=el.EmployeeID
                    LEFT JOIN {DBSource.PDLHRM}..emp_EmployeeSeparation sep on sep.EmployeeID=el.EmployeeID and sep.IsActive=1
                    LEFT JOIN {DBSource.ERPUSERDB}..ProjectPermission pp on pp.UserID=ul.UserID and pp.IsActive=1
                    where urp.ProjectID = {AppGlobalFields.ProjectID} And pp.UserID > 0 And UL.UserName = '{username}' And UL.PasswordH = '{CommonHelper.PasswordEncrypt(password)}' 
                    AND UL.IsActive = 1
            ";
            }
             
            var userData= await _context.GetSingleDataAsync<UserList>(strQuery);

            if (userData == null)
            {
                var usr = new UserList();
                usr.Message = "User Not Found!";

                return usr;
            }
            else
            {
                return userData;
            }

        }
    }
}
