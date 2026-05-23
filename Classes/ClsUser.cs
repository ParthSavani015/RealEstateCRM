using Real_Estate.Models;
using System.Data;

namespace Real_Estate.Classes
{
    public class ClsUser
    {
        private readonly MySQLDB _db;

        public ClsUser(string connectionString)
        {
            _db = new MySQLDB(connectionString);
        }

        #region User CRUD

        /// <summary>
        /// Get users filtered by projectId (scope from login session).
        /// Pass null to get all (admin only).
        /// </summary>
        public List<UserModel> GetAllUsers(int? projectId = null)
        {
            var whereClause = projectId.HasValue
                ? "WHERE u.ProjectId = @ProjectId"
                : "";

            var query = $@"SELECT u.Id, u.CompanyId, u.ProjectId, u.Name, u.Username, u.Password, 
                                  u.Mobile, u.EmailId, u.Gender, u.DOB, u.UserImage, 
                                  u.DOC, u.DOM, u.IsActive, u.Address, u.StateId, u.CityId,
                                  s.StateName, c.CityName,
                                  p.ProjectName,
                                  GROUP_CONCAT(r.Name SEPARATOR ', ') AS RoleNames
                           FROM user u
                           LEFT JOIN state_master s ON u.StateId = s.Id
                           LEFT JOIN city_master c ON u.CityId = c.Id
                           LEFT JOIN project_master p ON u.ProjectId = p.Id
                           LEFT JOIN user_role_mapping urm ON urm.UserId = u.Id
                           LEFT JOIN role_master r ON urm.RoleId = r.Id
                           {whereClause}
                           GROUP BY u.Id
                           ORDER BY u.Id DESC";

            var parameters = new Dictionary<string, object>();
            if (projectId.HasValue)
                parameters.Add("@ProjectId", projectId.Value);

            var dt    = _db.GetData(query, parameters);
            var users = new List<UserModel>();

            foreach (DataRow row in dt.Rows)
                users.Add(MapUserFromRow(row));

            return users;
        }

        /// <summary>
        /// Get a single user by Id
        /// </summary>
        public UserModel? GetUserById(int id)
        {
            var query = @"SELECT u.Id, u.CompanyId, u.ProjectId, u.Name, u.Username, u.Password, 
                                 u.Mobile, u.EmailId, u.Gender, u.DOB, u.UserImage, 
                                 u.DOC, u.DOM, u.IsActive, u.Address, u.StateId, u.CityId,
                                 s.StateName, c.CityName,
                                 p.ProjectName,
                                 GROUP_CONCAT(r.Name SEPARATOR ', ') AS RoleNames
                          FROM user u
                          LEFT JOIN state_master s ON u.StateId = s.Id
                          LEFT JOIN city_master c ON u.CityId = c.Id
                          LEFT JOIN project_master p ON u.ProjectId = p.Id
                          LEFT JOIN user_role_mapping urm ON urm.UserId = u.Id
                          LEFT JOIN role_master r ON urm.RoleId = r.Id
                          WHERE u.Id = @Id
                          GROUP BY u.Id";

            var parameters = new Dictionary<string, object> { { "@Id", id } };
            var dt = _db.GetData(query, parameters);

            if (dt.Rows.Count == 0) return null;

            var user = MapUserFromRow(dt.Rows[0]);

            // Get role IDs
            var roleQuery = "SELECT RoleId FROM user_role_mapping WHERE UserId = @UserId";
            var roleDt = _db.GetData(roleQuery, new Dictionary<string, object> { { "@UserId", id } });
            user.RoleIds = roleDt.AsEnumerable().Select(r => Convert.ToInt32(r["RoleId"])).ToList();

            return user;
        }

        /// <summary>
        /// Add a new user and map roles
        /// </summary>
        public ResponseModel AddUser(UserModel model)
        {
            var response = new ResponseModel();

            try
            {
                // Check if username already exists
                var checkQuery = "SELECT COUNT(*) FROM user WHERE Username = @Username";
                var checkParams = new Dictionary<string, object> { { "@Username", model.Username } };
                var count = Convert.ToInt32(_db.ExecuteScalar(checkQuery, checkParams));

                if (count > 0)
                {
                    response.Status = false;
                    response.Message = "Username already exists!";
                    return response;
                }

                // Insert user
                var insertQuery = @"INSERT INTO user (CompanyId, ProjectId, Name, Username, Password, Mobile, EmailId, Gender, DOB, UserImage, DOC, IsActive, Address, StateId, CityId)
                                    VALUES (@CompanyId, @ProjectId, @Name, @Username, @Password, @Mobile, @EmailId, @Gender, @DOB, @UserImage, NOW(), @IsActive, @Address, @StateId, @CityId);";
 
                var insertParams = new Dictionary<string, object>
                {
                    { "@CompanyId",  model.CompanyId ?? (object)DBNull.Value },
                    { "@ProjectId",  model.ProjectId ?? (object)DBNull.Value },
                    { "@Name",       model.Name },
                    { "@Username",   model.Username },
                    { "@Password",   model.Password  ?? (object)DBNull.Value },
                    { "@Mobile",     model.Mobile    ?? (object)DBNull.Value },
                    { "@EmailId",    model.EmailId   ?? (object)DBNull.Value },
                    { "@Gender",     model.Gender    ?? (object)DBNull.Value },
                    { "@DOB",        model.DOB       ?? (object)DBNull.Value },
                    { "@UserImage",  model.UserImage  ?? (object)DBNull.Value },
                    { "@IsActive",   model.IsActive },
                    { "@Address",    model.Address   ?? (object)DBNull.Value },
                    { "@StateId",    model.StateId   ?? (object)DBNull.Value },
                    { "@CityId",     model.CityId    ?? (object)DBNull.Value }
                };

                // Insert user + role mappings in transaction
                var userId = _db.ExecuteInsertWithChildren(insertQuery, insertParams, (newUserId) =>
                {
                    var childQueries = new List<QueryParam>();

                    if (model.RoleIds != null && model.RoleIds.Count > 0)
                    {
                        foreach (var roleId in model.RoleIds)
                        {
                            childQueries.Add(new QueryParam(
                                "INSERT INTO user_role_mapping (UserId, RoleId) VALUES (@UserId, @RoleId)",
                                new Dictionary<string, object>
                                {
                                    { "@UserId", newUserId },
                                    { "@RoleId", roleId }
                                }
                            ));
                        }
                    }

                    return childQueries;
                });

                response.Status = true;
                response.Message = "User added successfully!";
                response.Data = userId;
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }

            return response;
        }

        /// <summary>
        /// Update an existing user and re-map roles
        /// </summary>
        public ResponseModel UpdateUser(UserModel model)
        {
            var response = new ResponseModel();

            try
            {
                // Check if username exists for another user
                var checkQuery = "SELECT COUNT(*) FROM user WHERE Username = @Username AND Id != @Id";
                var checkParams = new Dictionary<string, object>
                {
                    { "@Username", model.Username },
                    { "@Id", model.Id }
                };
                var count = Convert.ToInt32(_db.ExecuteScalar(checkQuery, checkParams));

                if (count > 0)
                {
                    response.Status = false;
                    response.Message = "Username already exists!";
                    return response;
                }

                // Build transaction queries
                var queries = new List<QueryParam>();

                // 1. Update user
                queries.Add(new QueryParam(
                    @"UPDATE user SET 
                        CompanyId = @CompanyId, ProjectId = @ProjectId,
                        Name = @Name, Username = @Username, Password = @Password, Mobile = @Mobile, 
                        EmailId = @EmailId, Gender = @Gender, DOB = @DOB, UserImage = @UserImage, DOM = NOW(), IsActive = @IsActive, 
                        Address = @Address, StateId = @StateId, CityId = @CityId
                      WHERE Id = @Id",
                    new Dictionary<string, object>
                    {
                        { "@Id",        model.Id },
                        { "@CompanyId", model.CompanyId ?? (object)DBNull.Value },
                        { "@ProjectId", model.ProjectId ?? (object)DBNull.Value },
                        { "@Name",      model.Name },
                        { "@Username",  model.Username },
                        { "@Password",  model.Password  ?? (object)DBNull.Value },
                        { "@Mobile",    model.Mobile    ?? (object)DBNull.Value },
                        { "@EmailId",   model.EmailId   ?? (object)DBNull.Value },
                        { "@Gender",    model.Gender    ?? (object)DBNull.Value },
                        { "@DOB",       model.DOB       ?? (object)DBNull.Value },
                        { "@UserImage", model.UserImage  ?? (object)DBNull.Value },
                        { "@IsActive",  model.IsActive },
                        { "@Address",   model.Address   ?? (object)DBNull.Value },
                        { "@StateId",   model.StateId   ?? (object)DBNull.Value },
                        { "@CityId",    model.CityId    ?? (object)DBNull.Value }
                    }
                ));

                // 2. Delete old role mappings
                queries.Add(new QueryParam(
                    "DELETE FROM user_role_mapping WHERE UserId = @UserId",
                    new Dictionary<string, object> { { "@UserId", model.Id } }
                ));

                // 3. Insert new role mappings
                if (model.RoleIds != null && model.RoleIds.Count > 0)
                {
                    foreach (var roleId in model.RoleIds)
                    {
                        queries.Add(new QueryParam(
                            "INSERT INTO user_role_mapping (UserId, RoleId) VALUES (@UserId, @RoleId)",
                            new Dictionary<string, object>
                            {
                                { "@UserId", model.Id },
                                { "@RoleId", roleId }
                            }
                        ));
                    }
                }

                _db.ExecuteTransaction(queries);

                response.Status = true;
                response.Message = "User updated successfully!";
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }

            return response;
        }

        /// <summary>
        /// Soft delete a user (set IsActive = 0)
        /// </summary>
        public ResponseModel DeleteUser(int id)
        {
            var response = new ResponseModel();

            try
            {
                var query = "UPDATE user SET IsActive = 0, DOM = NOW() WHERE Id = @Id";
                var parameters = new Dictionary<string, object> { { "@Id", id } };

                _db.ExecuteQuery(query, parameters);

                response.Status = true;
                response.Message = "User deleted successfully!";
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }

            return response;
        }

        #endregion

        #region Dropdowns

        /// <summary>
        /// Get all active states
        /// </summary>
        public List<StateModel> GetStates()
        {
            var query = "SELECT Id, StateName, IsActive FROM state_master WHERE IsActive = 1 ORDER BY StateName";
            var dt = _db.GetData(query);

            return dt.AsEnumerable().Select(row => new StateModel
            {
                Id = Convert.ToInt32(row["Id"]),
                StateName = row["StateName"].ToString()!,
                IsActive = Convert.ToBoolean(row["IsActive"])
            }).ToList();
        }

        /// <summary>
        /// Get cities by state ID
        /// </summary>
        public List<CityModel> GetCitiesByState(int stateId)
        {
            var query = "SELECT Id, CityName, StateId, IsActive FROM city_master WHERE StateId = @StateId AND IsActive = 1 ORDER BY CityName";
            var parameters = new Dictionary<string, object> { { "@StateId", stateId } };
            var dt = _db.GetData(query, parameters);

            return dt.AsEnumerable().Select(row => new CityModel
            {
                Id = Convert.ToInt32(row["Id"]),
                CityName = row["CityName"].ToString()!,
                StateId = Convert.ToInt32(row["StateId"]),
                IsActive = Convert.ToBoolean(row["IsActive"])
            }).ToList();
        }

        /// <summary>
        /// Get all active roles
        /// </summary>
        public List<RoleModel> GetRoles()
        {
            var query = "SELECT Id, Name, IsActive FROM role_master WHERE IsActive = 1 ORDER BY Name";
            var dt = _db.GetData(query);

            return dt.AsEnumerable().Select(row => new RoleModel
            {
                Id = Convert.ToInt32(row["Id"]),
                RoleName = row["Name"].ToString()!,
                IsActive = Convert.ToBoolean(row["IsActive"])
            }).ToList();
        }

        #endregion

        #region Private Helpers

        private UserModel MapUserFromRow(DataRow row)
        {
            return new UserModel
            {
                Id          = Convert.ToInt32(row["Id"]),
                CompanyId   = row["CompanyId"] != DBNull.Value ? Convert.ToInt32(row["CompanyId"]) : null,
                ProjectId   = row["ProjectId"] != DBNull.Value ? Convert.ToInt32(row["ProjectId"]) : null,
                Name        = row["Name"].ToString()!,
                Username    = row["Username"].ToString()!,
                Password    = row["Password"]?.ToString(),
                Mobile      = row["Mobile"]?.ToString() ?? "",
                EmailId     = row["EmailId"]?.ToString(),
                Gender      = row["Gender"]?.ToString(),
                DOB         = row["DOB"] != DBNull.Value ? Convert.ToDateTime(row["DOB"]) : null,
                UserImage   = row["UserImage"]?.ToString(),
                DOC         = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                DOM         = row["DOM"] != DBNull.Value ? Convert.ToDateTime(row["DOM"]) : null,
                IsActive    = row["IsActive"] != DBNull.Value && Convert.ToBoolean(row["IsActive"]),
                Address     = row["Address"]?.ToString(),
                StateId     = row["StateId"] != DBNull.Value ? Convert.ToInt32(row["StateId"]) : null,
                CityId      = row["CityId"] != DBNull.Value ? Convert.ToInt32(row["CityId"]) : null,
                StateName   = row["StateName"]?.ToString(),
                CityName    = row["CityName"]?.ToString(),
                ProjectName = row.Table.Columns.Contains("ProjectName") ? row["ProjectName"]?.ToString() : null,
                RoleNames   = row["RoleNames"]?.ToString()
            };
        }

        #endregion
    }
}
