using Real_Estate.Models;
using System.Data;

namespace Real_Estate.Classes
{
    public class ClsAuth
    {
        private readonly MySQLDB _db;

        public ClsAuth(string connectionString)
        {
            _db = new MySQLDB(connectionString);
        }

        /// <summary>
        /// Validate user login with Username, Password and ProjectCode.
        /// ProjectCode must match a project in project_master linked to the user's company.
        /// Returns full UserModel (with CompanyId, ProjectId, ProjectName, RoleNames) or null.
        /// </summary>
        public UserModel? ValidateLogin(string username, string password, string projectCode)
        {
            // 1. Authenticate user (username + password)
            var userQuery = @"SELECT u.Id, u.Name, u.Username, u.Password, u.Mobile, u.UserImage,
                                     u.DOC, u.DOM, u.IsActive, u.Address, u.StateId, u.CityId,
                                     u.CompanyId, u.ProjectId, u.EmailId,
                                     GROUP_CONCAT(r.Name SEPARATOR ', ') AS RoleNames,
                                     GROUP_CONCAT(r.Id SEPARATOR ', ') AS RoleIds
                              FROM user u
                              LEFT JOIN user_role_mapping urm ON urm.UserId = u.Id
                              LEFT JOIN role_master r ON urm.RoleId = r.Id
                              WHERE u.Username = @Username AND u.Password = @Password AND u.IsActive = 1
                              GROUP BY u.Id
                              LIMIT 1";

            var userParams = new Dictionary<string, object>
            {
                { "@Username", username },
                { "@Password", password }
            };

            var dt = _db.GetData(userQuery, userParams);
            if (dt.Rows.Count == 0) return null;

            var row = dt.Rows[0];

            // 2. Validate ProjectCode against project_master
            var projectQuery = @"SELECT p.Id, p.ProjectName, p.CompanyId, p.Project_logo
                                 FROM project_master p
                                 WHERE p.ProjectCode = @ProjectCode AND p.IsActive = 1
                                 LIMIT 1";

            var projectParams = new Dictionary<string, object>
            {
                { "@ProjectCode", projectCode }
            };

            var projectDt = _db.GetData(projectQuery, projectParams);
            if (projectDt.Rows.Count == 0) return null; // Invalid project code

            var projectRow  = projectDt.Rows[0];
            var projectId   = Convert.ToInt32(projectRow["Id"]);
            var projectName = projectRow["ProjectName"].ToString()!;
            var companyId   = Convert.ToInt32(projectRow["CompanyId"]);

            // Parse RoleIds
            var roleIds = new List<int>();
            var roleIdsStr = row["RoleIds"]?.ToString();
            if (!string.IsNullOrEmpty(roleIdsStr))
            {
                roleIds = roleIdsStr.Split(',').Select(id => int.TryParse(id.Trim(), out var parsedId) ? parsedId : 0).Where(id => id > 0).ToList();
            }

            // 3. Build and return model
            return new UserModel
            {
                Id          = Convert.ToInt32(row["Id"]),
                Name        = row["Name"].ToString()!,
                Username    = row["Username"].ToString()!,
                Mobile      = row["Mobile"]?.ToString() ?? "",
                UserImage   = row["UserImage"]?.ToString(),
                EmailId     = row["EmailId"]?.ToString(),
                IsActive    = true,
                CompanyId   = companyId,
                ProjectId   = projectId,
                ProjectName = projectName,
                ProjectLogo = projectRow["Project_logo"]?.ToString(),
                RoleNames   = row["RoleNames"]?.ToString(),
                RoleIds     = roleIds
            };
        }
    }
}
