using Real_Estate.Models;
using System.Data;

namespace Real_Estate.Classes
{
    public class ClsProject
    {
        private readonly MySQLDB _db;

        public ClsProject(string connectionString)
        {
            _db = new MySQLDB(connectionString);
        }

        #region Project CRUD

        /// <summary>
        /// Get all projects for a company with state/city names
        /// </summary>
        public List<ProjectModel> GetAllProjects(int? companyId = null)
        {
            var where = companyId.HasValue ? "WHERE p.CompanyId = @CompanyId" : "";

            var query = $@"SELECT p.Id, p.CompanyId, p.ProjectName, p.ProjectCode,
                                  p.Location, p.TotalUnits, p.IsActive, p.DOC, p.DOM,
                                  p.Project_logo,
                                  c.CompanyName
                           FROM project_master p
                           LEFT JOIN company_master c ON p.CompanyId = c.Id
                           {where}
                           ORDER BY p.Id DESC";

            var parameters = new Dictionary<string, object>();
            if (companyId.HasValue)
                parameters.Add("@CompanyId", companyId.Value);

            var dt = _db.GetData(query, parameters);
            var list = new List<ProjectModel>();

            foreach (DataRow row in dt.Rows)
                list.Add(MapProjectFromRow(row));

            return list;
        }

        /// <summary>
        /// Get a single project by Id
        /// </summary>
        public ProjectModel? GetProjectById(int id)
        {
            var query = @"SELECT p.Id, p.CompanyId, p.ProjectName, p.ProjectCode,
                                 p.Location, p.TotalUnits, p.IsActive, p.DOC, p.DOM,
                                 p.Project_logo,
                                 c.CompanyName
                          FROM project_master p
                          LEFT JOIN company_master c ON p.CompanyId = c.Id
                          WHERE p.Id = @Id";

            var dt = _db.GetData(query, new Dictionary<string, object> { { "@Id", id } });
            return dt.Rows.Count == 0 ? null : MapProjectFromRow(dt.Rows[0]);
        }

        /// <summary>
        /// Add a new project
        /// </summary>
        public ResponseModel AddProject(ProjectModel model)
        {
            var response = new ResponseModel();
            try
            {
                // Check for duplicate ProjectCode within same company
                var checkQuery = "SELECT COUNT(*) FROM project_master WHERE ProjectCode = @ProjectCode AND CompanyId = @CompanyId";
                var count = Convert.ToInt32(_db.ExecuteScalar(checkQuery, new Dictionary<string, object>
                {
                    { "@ProjectCode", model.ProjectCode ?? "" },
                    { "@CompanyId",   model.CompanyId }
                }));

                if (count > 0)
                {
                    response.Status = false;
                    response.Message = "Project Code already exists for this company!";
                    return response;
                }

                var insertQuery = @"INSERT INTO project_master
                                        (CompanyId, ProjectName, ProjectCode, Location, TotalUnits, IsActive, DOC, Project_logo)
                                    VALUES
                                        (@CompanyId, @ProjectName, @ProjectCode, @Location, @TotalUnits, @IsActive, NOW(), @Project_logo)";

                var newId = _db.ExecuteInsert(insertQuery, BuildParams(model));

                response.Status = true;
                response.Message = "Project added successfully!";
                response.Data = newId;
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        /// <summary>
        /// Update an existing project
        /// </summary>
        public ResponseModel UpdateProject(ProjectModel model)
        {
            var response = new ResponseModel();
            try
            {
                var checkQuery = "SELECT COUNT(*) FROM project_master WHERE ProjectCode = @ProjectCode AND CompanyId = @CompanyId AND Id != @Id";
                var count = Convert.ToInt32(_db.ExecuteScalar(checkQuery, new Dictionary<string, object>
                {
                    { "@ProjectCode", model.ProjectCode ?? "" },
                    { "@CompanyId",   model.CompanyId },
                    { "@Id",          model.Id }
                }));

                if (count > 0)
                {
                    response.Status = false;
                    response.Message = "Project Code already exists for this company!";
                    return response;
                }

                var updateQuery = @"UPDATE project_master SET
                                        CompanyId    = @CompanyId,
                                        ProjectName  = @ProjectName,
                                        ProjectCode  = @ProjectCode,
                                        Location     = @Location,
                                        TotalUnits   = @TotalUnits,
                                        IsActive     = @IsActive,
                                        Project_logo = @Project_logo,
                                        DOM          = NOW()
                                    WHERE Id = @Id";

                var param = BuildParams(model);
                param.Add("@Id", model.Id);
                _db.ExecuteQuery(updateQuery, param);

                response.Status = true;
                response.Message = "Project updated successfully!";
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        /// <summary>
        /// Soft-delete a project
        /// </summary>
        public ResponseModel DeleteProject(int id)
        {
            var response = new ResponseModel();
            try
            {
                _db.ExecuteQuery(
                    "UPDATE project_master SET IsActive = 0, DOM = NOW() WHERE Id = @Id",
                    new Dictionary<string, object> { { "@Id", id } }
                );
                response.Status = true;
                response.Message = "Project deleted successfully!";
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        #endregion

        #region Private Helpers

        private Dictionary<string, object> BuildParams(ProjectModel m) =>
            new Dictionary<string, object>
            {
                { "@CompanyId",   m.CompanyId },
                { "@ProjectName", m.ProjectName },
                { "@ProjectCode", m.ProjectCode ?? (object)DBNull.Value },
                { "@Location",    m.Location    ?? (object)DBNull.Value },
                { "@TotalUnits",  m.TotalUnits },
                { "@IsActive",    m.IsActive },
                { "@Project_logo", m.Project_logo ?? (object)DBNull.Value }
            };

        private ProjectModel MapProjectFromRow(DataRow row) =>
            new ProjectModel
            {
                Id          = Convert.ToInt32(row["Id"]),
                CompanyId   = Convert.ToInt32(row["CompanyId"]),
                ProjectName = row["ProjectName"].ToString()!,
                ProjectCode = row["ProjectCode"]?.ToString(),
                Location    = row["Location"]?.ToString(),
                TotalUnits  = row["TotalUnits"] != DBNull.Value ? Convert.ToInt32(row["TotalUnits"]) : 0,
                IsActive    = row["IsActive"] != DBNull.Value && Convert.ToBoolean(row["IsActive"]),
                DOC         = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                DOM         = row["DOM"] != DBNull.Value ? Convert.ToDateTime(row["DOM"]) : null,
                Project_logo = row.Table.Columns.Contains("Project_logo") && row["Project_logo"] != DBNull.Value ? row["Project_logo"].ToString() : null,
                CompanyName = row["CompanyName"]?.ToString()
            };

        #endregion
    }
}
