using Real_Estate.Models;
using System.Data;

namespace Real_Estate.Classes
{
    public class ClsCompany
    {
        private readonly MySQLDB _db;

        public ClsCompany(string connectionString)
        {
            _db = new MySQLDB(connectionString);
        }

        #region Company Profile

        /// <summary>
        /// Get the company profile (first active record)
        /// </summary>
        public CompanyModel? GetCompany()
        {
            var query = @"SELECT c.Id, c.CompanyName, c.OwnerName, c.Email, c.Mobile, 
                                 c.Address, c.StateId, c.CityId, c.GSTNumber, c.Logo, 
                                 c.IsActive, c.DOC, c.DOM,
                                 s.StateName, ct.CityName
                          FROM company_master c
                          LEFT JOIN state_master s ON c.StateId = s.Id
                          LEFT JOIN city_master ct ON c.CityId = ct.Id
                          WHERE c.IsActive = 1
                          ORDER BY c.Id
                          LIMIT 1";

            var dt = _db.GetData(query);

            if (dt.Rows.Count == 0) return null;

            return MapCompanyFromRow(dt.Rows[0]);
        }

        /// <summary>
        /// Get a specific company by Id
        /// </summary>
        public CompanyModel? GetCompanyById(int id)
        {
            var query = @"SELECT c.Id, c.CompanyName, c.OwnerName, c.Email, c.Mobile, 
                                 c.Address, c.StateId, c.CityId, c.GSTNumber, c.Logo, 
                                 c.IsActive, c.DOC, c.DOM,
                                 s.StateName, ct.CityName
                          FROM company_master c
                          LEFT JOIN state_master s ON c.StateId = s.Id
                          LEFT JOIN city_master ct ON c.CityId = ct.Id
                          WHERE c.Id = @Id";

            var dt = _db.GetData(query, new Dictionary<string, object> { { "@Id", id } });

            if (dt.Rows.Count == 0) return null;

            return MapCompanyFromRow(dt.Rows[0]);
        }

        /// <summary>
        /// Save or update company profile
        /// </summary>
        public ResponseModel SaveCompany(CompanyModel model)
        {
            var response = new ResponseModel();

            try
            {
                if (model.Id > 0)
                {
                    // Update existing
                    var updateQuery = @"UPDATE company_master SET 
                                            CompanyName = @CompanyName,
                                            OwnerName = @OwnerName,
                                            Email = @Email,
                                            Mobile = @Mobile,
                                            Address = @Address,
                                            StateId = @StateId,
                                            CityId = @CityId,
                                            GSTNumber = @GSTNumber,
                                            Logo = @Logo,
                                            DOM = NOW()
                                        WHERE Id = @Id";

                    var updateParams = BuildParams(model);
                    updateParams.Add("@Id", model.Id);

                    _db.ExecuteQuery(updateQuery, updateParams);

                    response.Status = true;
                    response.Message = "Company profile updated successfully!";
                }
                else
                {
                    // Insert new
                    var insertQuery = @"INSERT INTO company_master 
                                            (CompanyName, OwnerName, Email, Mobile, Address, StateId, CityId, GSTNumber, Logo, IsActive, DOC)
                                        VALUES 
                                            (@CompanyName, @OwnerName, @Email, @Mobile, @Address, @StateId, @CityId, @GSTNumber, @Logo, 1, NOW())";

                    var insertParams = BuildParams(model);

                    var newId = _db.ExecuteInsert(insertQuery, insertParams);

                    response.Status = true;
                    response.Message = "Company profile created successfully!";
                    response.Data = newId;
                }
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

        #endregion

        #region Private Helpers

        private Dictionary<string, object> BuildParams(CompanyModel model)
        {
            return new Dictionary<string, object>
            {
                { "@CompanyName", model.CompanyName ?? (object)DBNull.Value },
                { "@OwnerName", model.OwnerName ?? (object)DBNull.Value },
                { "@Email", model.Email ?? (object)DBNull.Value },
                { "@Mobile", model.Mobile ?? (object)DBNull.Value },
                { "@Address", model.Address ?? (object)DBNull.Value },
                { "@StateId", model.StateId ?? (object)DBNull.Value },
                { "@CityId", model.CityId ?? (object)DBNull.Value },
                { "@GSTNumber", model.GSTNumber ?? (object)DBNull.Value },
                { "@Logo", model.Logo ?? (object)DBNull.Value }
            };
        }

        private CompanyModel MapCompanyFromRow(DataRow row)
        {
            return new CompanyModel
            {
                Id = Convert.ToInt32(row["Id"]),
                CompanyName = row["CompanyName"]?.ToString() ?? "",
                OwnerName = row["OwnerName"]?.ToString() ?? "",
                Email = row["Email"]?.ToString() ?? "",
                Mobile = row["Mobile"]?.ToString() ?? "",
                Address = row["Address"]?.ToString() ?? "",
                StateId = row["StateId"] != DBNull.Value ? Convert.ToInt32(row["StateId"]) : null,
                CityId = row["CityId"] != DBNull.Value ? Convert.ToInt32(row["CityId"]) : null,
                GSTNumber = row["GSTNumber"]?.ToString() ?? "",
                Logo = row["Logo"]?.ToString(),
                IsActive = row["IsActive"] != DBNull.Value && Convert.ToBoolean(row["IsActive"]),
                DOC = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                DOM = row["DOM"] != DBNull.Value ? Convert.ToDateTime(row["DOM"]) : null,
                StateName = row["StateName"]?.ToString(),
                CityName = row["CityName"]?.ToString()
            };
        }

        #endregion
    }
}
