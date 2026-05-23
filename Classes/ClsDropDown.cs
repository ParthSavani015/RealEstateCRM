using Real_Estate.Models;
using System.Data;

namespace Real_Estate.Classes
{
    /// <summary>
    /// Centralized class for all dropdown / lookup data.
    /// Every controller that needs select-list data should use this single class
    /// instead of duplicating queries across ClsUser, ClsCompany, ClsHouse, ClsLead, etc.
    /// </summary>
    public class ClsDropDown
    {
        private readonly MySQLDB _db;

        public ClsDropDown(string connectionString)
        {
            _db = new MySQLDB(connectionString);
        }

        #region Location Dropdowns

        /// <summary>
        /// Get all active states
        /// </summary>
        public List<StateModel> GetStates()
        {
            var query = "SELECT Id, StateName, IsActive FROM state_master WHERE IsActive = 1 ORDER BY StateName";
            var dt = _db.GetData(query);

            return dt.AsEnumerable().Select(row => new StateModel
            {
                Id        = Convert.ToInt32(row["Id"]),
                StateName = row["StateName"].ToString()!,
                IsActive  = Convert.ToBoolean(row["IsActive"])
            }).ToList();
        }

        /// <summary>
        /// Get cities filtered by state ID
        /// </summary>
        public List<CityModel> GetCitiesByState(int stateId)
        {
            var query = "SELECT Id, CityName, StateId, IsActive FROM city_master WHERE StateId = @StateId AND IsActive = 1 ORDER BY CityName";
            var parameters = new Dictionary<string, object> { { "@StateId", stateId } };
            var dt = _db.GetData(query, parameters);

            return dt.AsEnumerable().Select(row => new CityModel
            {
                Id       = Convert.ToInt32(row["Id"]),
                CityName = row["CityName"].ToString()!,
                StateId  = Convert.ToInt32(row["StateId"]),
                IsActive = Convert.ToBoolean(row["IsActive"])
            }).ToList();
        }

        #endregion

        #region User / Role Dropdowns

        /// <summary>
        /// Get all active roles
        /// </summary>
        public List<RoleModel> GetRoles()
        {
            var query = "SELECT Id, Name, IsActive FROM role_master WHERE IsActive = 1 ORDER BY Name";
            var dt = _db.GetData(query);

            return dt.AsEnumerable().Select(row => new RoleModel
            {
                Id       = Convert.ToInt32(row["Id"]),
                RoleName = row["Name"].ToString()!,
                IsActive = Convert.ToBoolean(row["IsActive"])
            }).ToList();
        }

        #endregion

        #region House / Property Dropdowns

        /// <summary>
        /// Get all active house types (from house_type_master)
        /// </summary>
        public List<HouseTypeModel> GetHouseTypes()
        {
            var query = "SELECT Id, TypeName, IsActive, DOC, DOM FROM house_type_master WHERE IsActive = 1 ORDER BY TypeName";
            var dt = _db.GetData(query);
            var list = new List<HouseTypeModel>();

            foreach (DataRow row in dt.Rows)
            {
                list.Add(new HouseTypeModel
                {
                    Id       = Convert.ToInt32(row["Id"]),
                    TypeName = row["TypeName"].ToString()!,
                    IsActive = row["IsActive"] != DBNull.Value && Convert.ToInt32(row["IsActive"]) == 1,
                    DOC      = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                    DOM      = row["DOM"] != DBNull.Value ? Convert.ToDateTime(row["DOM"]) : null
                });
            }
            return list;
        }

        /// <summary>
        /// Get all active house statuses (from house_status_master)
        /// </summary>
        public List<HouseStatusModel> GetHouseStatuses()
        {
            var query = "SELECT Id, StatusName, IsActive, DOC, DOM FROM house_status_master WHERE IsActive = 1 ORDER BY StatusName";
            var dt = _db.GetData(query);
            var list = new List<HouseStatusModel>();

            foreach (DataRow row in dt.Rows)
            {
                list.Add(new HouseStatusModel
                {
                    Id         = Convert.ToInt32(row["Id"]),
                    StatusName = row["StatusName"].ToString()!,
                    IsActive   = row["IsActive"] != DBNull.Value && Convert.ToInt32(row["IsActive"]) == 1,
                    DOC        = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                    DOM        = row["DOM"] != DBNull.Value ? Convert.ToDateTime(row["DOM"]) : null
                });
            }
            return list;
        }

        #endregion

        #region Lead Dropdowns

        /// <summary>
        /// Get all active lead statuses (from lead_status_master)
        /// </summary>
        public List<LeadStatusModel> GetLeadStatuses()
        {
            var query = "SELECT Id, StatusName, IsActive FROM lead_status_master WHERE IsActive = 1 ORDER BY Id";
            var dt = _db.GetData(query);
            var list = new List<LeadStatusModel>();

            foreach (DataRow row in dt.Rows)
            {
                list.Add(new LeadStatusModel
                {
                    Id         = Convert.ToInt32(row["Id"]),
                    StatusName = row["StatusName"].ToString()!,
                    IsActive   = row["IsActive"] != DBNull.Value && Convert.ToInt32(row["IsActive"]) == 1
                });
            }
            return list;
        }

        /// <summary>
        /// Get all active lead sources (from lead_source_master)
        /// </summary>
        public List<LeadSourceModel> GetLeadSources()
        {
            var query = "SELECT Id, SourceName, IsActive FROM lead_source_master WHERE IsActive = 1 ORDER BY SourceName";
            var dt = _db.GetData(query);
            var list = new List<LeadSourceModel>();

            foreach (DataRow row in dt.Rows)
            {
                list.Add(new LeadSourceModel
                {
                    Id         = Convert.ToInt32(row["Id"]),
                    SourceName = row["SourceName"].ToString()!,
                    IsActive   = row["IsActive"] != DBNull.Value && Convert.ToInt32(row["IsActive"]) == 1
                });
            }
            return list;
        }

        #endregion

        #region Payment Dropdowns

        /// <summary>
        /// Get all active payment modes (from payment_mode_master)
        /// </summary>
        public List<PaymentModeModel> GetPaymentModes()
        {
            var query = "SELECT Id, ModeName, IsActive, DOC, DOM FROM payment_mode_master WHERE IsActive = 1 ORDER BY ModeName";
            var dt = _db.GetData(query);
            var list = new List<PaymentModeModel>();

            foreach (DataRow row in dt.Rows)
            {
                list.Add(new PaymentModeModel
                {
                    Id       = Convert.ToInt32(row["Id"]),
                    ModeName = row["ModeName"].ToString()!,
                    IsActive = row["IsActive"] != DBNull.Value && Convert.ToInt32(row["IsActive"]) == 1,
                    DOC      = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                    DOM      = row["DOM"] != DBNull.Value ? Convert.ToDateTime(row["DOM"]) : null
                });
            }
            return list;
        }

        #endregion
    }
}
