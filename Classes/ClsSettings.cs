using Real_Estate.Models;
using System.Data;

namespace Real_Estate.Classes
{
    public class ClsSettings
    {
        private readonly MySQLDB _db;

        public ClsSettings(string connectionString)
        {
            _db = new MySQLDB(connectionString);
        }

        #region Role Master CRUD

        public List<RoleModel> GetAllRoles()
        {
            var query = "SELECT Id, Name AS RoleName, IsActive FROM role_master WHERE IsActive = 1 ORDER BY Name";
            var dt = _db.GetData(query);
            var roles = new List<RoleModel>();

            foreach (DataRow row in dt.Rows)
            {
                roles.Add(new RoleModel
                {
                    Id = Convert.ToInt32(row["Id"]),
                    RoleName = row["RoleName"].ToString()!,
                    IsActive = Convert.ToBoolean(row["IsActive"])
                });
            }

            return roles;
        }

        public RoleModel? GetRoleById(int id)
        {
            var query = "SELECT Id, Name AS RoleName, IsActive FROM role_master WHERE Id = @Id";
            var parameters = new Dictionary<string, object> { { "@Id", id } };
            var dt = _db.GetData(query, parameters);

            if (dt.Rows.Count == 0) return null;

            var row = dt.Rows[0];
            return new RoleModel
            {
                Id = Convert.ToInt32(row["Id"]),
                RoleName = row["RoleName"].ToString()!,
                IsActive = Convert.ToBoolean(row["IsActive"])
            };
        }

        public ResponseModel SaveRole(RoleModel model)
        {
            var response = new ResponseModel();
            try
            {
                var parameters = new Dictionary<string, object>
                {
                    { "@Name", model.RoleName },
                    { "@IsActive", model.IsActive ? 1 : 0 }
                };

                if (model.Id > 0)
                {
                    parameters.Add("@Id", model.Id);
                    var query = "UPDATE role_master SET Name = @Name, IsActive = @IsActive WHERE Id = @Id";
                    _db.ExecuteQuery(query, parameters);
                    response.Message = "Role updated successfully!";
                }
                else
                {
                    var query = "INSERT INTO role_master (Name, IsActive) VALUES (@Name, @IsActive)";
                    _db.ExecuteInsert(query, parameters);
                    response.Message = "Role added successfully!";
                }
                response.Status = true;
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        public ResponseModel DeleteRole(int id)
        {
            var response = new ResponseModel();
            try
            {
                var query = "UPDATE role_master SET IsActive = 0 WHERE Id = @Id";
                var parameters = new Dictionary<string, object> { { "@Id", id } };
                _db.ExecuteQuery(query, parameters);
                response.Status = true;
                response.Message = "Role deleted successfully!";
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        #endregion

        #region Page Master CRUD

        public List<PageModel> GetAllPages()
        {
            var query = "SELECT * FROM page_master WHERE IsActive = 1 ORDER BY PageName";
            var dt = _db.GetData(query);
            var pages = new List<PageModel>();

            foreach (DataRow row in dt.Rows)
            {
                pages.Add(new PageModel
                {
                    Id = Convert.ToInt32(row["Id"]),
                    PageName = row["PageName"].ToString()!,
                    PageUrl = row["PageUrl"]?.ToString(),
                    Icon = row["Icon"]?.ToString(),
                    ParentId = row["ParentId"] != DBNull.Value ? Convert.ToInt32(row["ParentId"]) : null,
                    IsActive = Convert.ToBoolean(row["IsActive"]),
                    DOC = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                    DOM = row["DOM"] != DBNull.Value ? Convert.ToDateTime(row["DOM"]) : null
                });
            }

            return pages;
        }

        public PageModel? GetPageById(int id)
        {
            var query = "SELECT * FROM page_master WHERE Id = @Id";
            var parameters = new Dictionary<string, object> { { "@Id", id } };
            var dt = _db.GetData(query, parameters);

            if (dt.Rows.Count == 0) return null;

            var row = dt.Rows[0];
            return new PageModel
            {
                Id = Convert.ToInt32(row["Id"]),
                PageName = row["PageName"].ToString()!,
                PageUrl = row["PageUrl"]?.ToString(),
                Icon = row["Icon"]?.ToString(),
                ParentId = row["ParentId"] != DBNull.Value ? Convert.ToInt32(row["ParentId"]) : null,
                IsActive = Convert.ToBoolean(row["IsActive"])
            };
        }

        public ResponseModel SavePage(PageModel model)
        {
            var response = new ResponseModel();
            try
            {
                var parameters = new Dictionary<string, object>
                {
                    { "@PageName", model.PageName },
                    { "@PageUrl", string.IsNullOrEmpty(model.PageUrl) ? (object)DBNull.Value : model.PageUrl },
                    { "@Icon", string.IsNullOrEmpty(model.Icon) ? (object)DBNull.Value : model.Icon },
                    { "@ParentId", model.ParentId.HasValue ? model.ParentId.Value : (object)DBNull.Value },
                    { "@IsActive", model.IsActive ? 1 : 0 }
                };

                if (model.Id > 0)
                {
                    parameters.Add("@Id", model.Id);
                    var query = "UPDATE page_master SET PageName = @PageName, PageUrl = @PageUrl, Icon = @Icon, ParentId = @ParentId, IsActive = @IsActive WHERE Id = @Id";
                    _db.ExecuteQuery(query, parameters);
                    response.Message = "Page updated successfully!";
                }
                else
                {
                    var query = "INSERT INTO page_master (PageName, PageUrl, Icon, ParentId, IsActive) VALUES (@PageName, @PageUrl, @Icon, @ParentId, @IsActive)";
                    _db.ExecuteInsert(query, parameters);
                    response.Message = "Page added successfully!";
                }
                response.Status = true;
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        public ResponseModel DeletePage(int id)
        {
            var response = new ResponseModel();
            try
            {
                var query = "UPDATE page_master SET IsActive = 0 WHERE Id = @Id";
                var parameters = new Dictionary<string, object> { { "@Id", id } };
                _db.ExecuteQuery(query, parameters);
                response.Status = true;
                response.Message = "Page deleted successfully!";
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        #endregion

        #region Role Page Access

        public List<RolePageAccessModel> GetRolePageAccess(int roleId)
        {
            var query = @"SELECT p.Id AS PageId, p.PageName, p.PageUrl, 
                                 rpa.Id, rpa.RoleId,
                                 COALESCE(rpa.CanView, 0) AS CanView, 
                                 COALESCE(rpa.CanAdd, 0) AS CanAdd, 
                                 COALESCE(rpa.CanEdit, 0) AS CanEdit, 
                                 COALESCE(rpa.CanDelete, 0) AS CanDelete
                          FROM page_master p
                          LEFT JOIN role_page_access rpa ON p.Id = rpa.PageId AND rpa.RoleId = @RoleId
                          WHERE p.IsActive = 1
                          ORDER BY p.PageName";

            var parameters = new Dictionary<string, object> { { "@RoleId", roleId } };
            var dt = _db.GetData(query, parameters);
            var accessList = new List<RolePageAccessModel>();

            foreach (DataRow row in dt.Rows)
            {
                accessList.Add(new RolePageAccessModel
                {
                    Id = row["Id"] != DBNull.Value ? Convert.ToInt32(row["Id"]) : 0,
                    RoleId = roleId,
                    PageId = Convert.ToInt32(row["PageId"]),
                    PageName = row["PageName"].ToString()!,
                    PageUrl = row["PageUrl"]?.ToString(),
                    CanView = Convert.ToBoolean(row["CanView"]),
                    CanAdd = Convert.ToBoolean(row["CanAdd"]),
                    CanEdit = Convert.ToBoolean(row["CanEdit"]),
                    CanDelete = Convert.ToBoolean(row["CanDelete"])
                });
            }

            return accessList;
        }

        public ResponseModel SaveRolePageAccess(int roleId, List<RolePageAccessModel> accessList)
        {
            var response = new ResponseModel();
            try
            {
                if (roleId <= 0)
                {
                    return new ResponseModel { Status = false, Message = "Invalid Role ID." };
                }

                var queries = new List<QueryParam>();

                // Delete existing access for this role to avoid duplicates or handle updates simply
                queries.Add(new QueryParam("DELETE FROM role_page_access WHERE RoleId = @RoleId", new Dictionary<string, object> { { "@RoleId", roleId } }));

                if (accessList != null && accessList.Count > 0)
                {
                    foreach (var access in accessList)
                    {
                        queries.Add(new QueryParam(
                            @"INSERT INTO role_page_access (RoleId, PageId, CanView, CanAdd, CanEdit, CanDelete, DOC, DOM)
                              VALUES (@RoleId, @PageId, @CanView, @CanAdd, @CanEdit, @CanDelete, NOW(), NOW())",
                            new Dictionary<string, object>
                            {
                                { "@RoleId", roleId },
                                { "@PageId", access.PageId },
                                { "@CanView", access.CanView ? 1 : 0 },
                                { "@CanAdd", access.CanAdd ? 1 : 0 },
                                { "@CanEdit", access.CanEdit ? 1 : 0 },
                                { "@CanDelete", access.CanDelete ? 1 : 0 }
                            }
                        ));
                    }
                }

                _db.ExecuteTransaction(queries);
                response.Status = true;
                response.Message = "Role access updated successfully!";
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        #endregion

        #region User Page Access

        public List<UserPageAccessModel> GetUserPageAccess(int userId)
        {
            var query = @"SELECT p.Id AS PageId, p.PageName, p.PageUrl, 
                                 upa.Id, upa.UserId,
                                 upa.CanView, upa.CanAdd, upa.CanEdit, upa.CanDelete
                          FROM page_master p
                          LEFT JOIN user_page_access upa ON p.Id = upa.PageId AND upa.UserId = @UserId
                          WHERE p.IsActive = 1
                          ORDER BY p.PageName";

            var parameters = new Dictionary<string, object> { { "@UserId", userId } };
            var dt = _db.GetData(query, parameters);
            var accessList = new List<UserPageAccessModel>();

            foreach (DataRow row in dt.Rows)
            {
                accessList.Add(new UserPageAccessModel
                {
                    Id = row["Id"] != DBNull.Value ? Convert.ToInt32(row["Id"]) : 0,
                    UserId = userId,
                    PageId = Convert.ToInt32(row["PageId"]),
                    PageName = row["PageName"].ToString()!,
                    PageUrl = row["PageUrl"]?.ToString(),
                    CanView = row["CanView"] != DBNull.Value ? Convert.ToBoolean(row["CanView"]) : (bool?)null,
                    CanAdd = row["CanAdd"] != DBNull.Value ? Convert.ToBoolean(row["CanAdd"]) : (bool?)null,
                    CanEdit = row["CanEdit"] != DBNull.Value ? Convert.ToBoolean(row["CanEdit"]) : (bool?)null,
                    CanDelete = row["CanDelete"] != DBNull.Value ? Convert.ToBoolean(row["CanDelete"]) : (bool?)null
                });
            }

            return accessList;
        }

        public ResponseModel SaveUserPageAccess(int userId, List<UserPageAccessModel> accessList)
        {
            var response = new ResponseModel();
            try
            {
                if (userId <= 0)
                {
                    return new ResponseModel { Status = false, Message = "Invalid User ID." };
                }

                var queries = new List<QueryParam>();

                queries.Add(new QueryParam("DELETE FROM user_page_access WHERE UserId = @UserId", new Dictionary<string, object> { { "@UserId", userId } }));

                if (accessList != null && accessList.Count > 0)
                {
                    foreach (var access in accessList)
                    {
                        // Only save if at least one permission is set (override)
                        if (access.CanView.HasValue || access.CanAdd.HasValue || access.CanEdit.HasValue || access.CanDelete.HasValue)
                        {
                            queries.Add(new QueryParam(
                                @"INSERT INTO user_page_access (UserId, PageId, CanView, CanAdd, CanEdit, CanDelete, DOC, DOM)
                                  VALUES (@UserId, @PageId, @CanView, @CanAdd, @CanEdit, @CanDelete, NOW(), NOW())",
                                new Dictionary<string, object>
                                {
                                    { "@UserId", userId },
                                    { "@PageId", access.PageId },
                                    { "@CanView", access.CanView.HasValue ? (access.CanView.Value ? 1 : 0) : (object)DBNull.Value },
                                    { "@CanAdd", access.CanAdd.HasValue ? (access.CanAdd.Value ? 1 : 0) : (object)DBNull.Value },
                                    { "@CanEdit", access.CanEdit.HasValue ? (access.CanEdit.Value ? 1 : 0) : (object)DBNull.Value },
                                    { "@CanDelete", access.CanDelete.HasValue ? (access.CanDelete.Value ? 1 : 0) : (object)DBNull.Value }
                                }
                            ));
                        }
                    }
                }

                _db.ExecuteTransaction(queries);
                response.Status = true;
                response.Message = "User specific access updated successfully!";
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        #endregion
        #region Access Verification

        public bool HasAccess(int userId, List<int> roleIds, string url)
        {
            if (string.IsNullOrEmpty(url)) return true;

            // Normalize URL for comparison
            string normalizedUrl = url.Split('?')[0].TrimEnd('/');
            if (string.IsNullOrEmpty(normalizedUrl) || normalizedUrl == "/") 
                normalizedUrl = "/Home/Index";

            // Find matching page in DB
            var queryPage = @"SELECT Id, PageUrl FROM page_master WHERE IsActive = 1";
            var dtPage = _db.GetData(queryPage);

            int? matchedPageId = null;

            foreach (DataRow row in dtPage.Rows)
            {
                string dbUrl = row["PageUrl"]?.ToString() ?? "";
                string normDbUrl = dbUrl.Split('?')[0].TrimEnd('/');
                
                if (string.Equals(normDbUrl, normalizedUrl, StringComparison.OrdinalIgnoreCase) || 
                    string.Equals("/" + normDbUrl.TrimStart('/'), normalizedUrl, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(normDbUrl, "/" + normalizedUrl.TrimStart('/'), StringComparison.OrdinalIgnoreCase))
                {
                    matchedPageId = Convert.ToInt32(row["Id"]);
                    break;
                }
            }

            // If page is not registered in RBAC, we assume it's open to all logged-in users.
            if (!matchedPageId.HasValue) return true;

            int pageId = matchedPageId.Value;

            // 1. Check User Specific Overrides First
            var queryUser = "SELECT CanView FROM user_page_access WHERE UserId = @UserId AND PageId = @PageId LIMIT 1";
            var dtUser = _db.GetData(queryUser, new Dictionary<string, object> { { "@UserId", userId }, { "@PageId", pageId } });

            if (dtUser.Rows.Count > 0 && dtUser.Rows[0]["CanView"] != DBNull.Value)
            {
                return Convert.ToBoolean(dtUser.Rows[0]["CanView"]);
            }

            // 2. Fallback to Role Permissions
            if (roleIds != null && roleIds.Count > 0)
            {
                string rolesCsv = string.Join(",", roleIds);
                var queryRole = $"SELECT CanView FROM role_page_access WHERE RoleId IN ({rolesCsv}) AND PageId = @PageId ORDER BY CanView DESC LIMIT 1";
                var dtRole = _db.GetData(queryRole, new Dictionary<string, object> { { "@PageId", pageId } });

                if (dtRole.Rows.Count > 0 && dtRole.Rows[0]["CanView"] != DBNull.Value)
                {
                    return Convert.ToBoolean(dtRole.Rows[0]["CanView"]);
                }
            }

            // Default deny if registered but no permissions explicitly allow it
            return false;
        }

        #endregion
    }
}
