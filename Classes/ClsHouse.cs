using Real_Estate.Models;
using System.Data;

namespace Real_Estate.Classes
{
    public class ClsHouse
    {
        private readonly MySQLDB _db;

        public ClsHouse(string connectionString)
        {
            _db = new MySQLDB(connectionString);
        }

        #region House CRUD

        /// <summary>
        /// Get all houses scoped by company/project with joined names
        /// </summary>
        public List<HouseModel> GetAllHouses(int? companyId = null, int? projectId = null)
        {
            var conditions = new List<string>();
            var parameters = new Dictionary<string, object>();

            if (companyId.HasValue)
            {
                conditions.Add("h.CompanyId = @CompanyId");
                parameters.Add("@CompanyId", companyId.Value);
            }
            if (projectId.HasValue)
            {
                conditions.Add("h.ProjectId = @ProjectId");
                parameters.Add("@ProjectId", projectId.Value);
            }

            var where = conditions.Count > 0 ? "WHERE " + string.Join(" AND ", conditions) : "";

            var query = $@"SELECT h.Id, h.CompanyId, h.ProjectId, h.HouseName, h.HouseCode,
                                  h.HouseTypeId, h.HouseNumber, h.EstimatePrice, h.SellPrice,
                                  h.StatusId, h.DOC, h.DOM,
                                  p.ProjectName,
                                  ht.TypeName AS HouseTypeName,
                                  hs.StatusName,
                                  (SELECT COUNT(*) FROM lead_master lm WHERE lm.InterestedPropertyId = h.Id AND lm.IsActive = 1 AND lm.StatusId != 9) AS InterestedLeadsCount,
                                  (SELECT lm.Name FROM customer_booking_order cbo JOIN lead_master lm ON cbo.LeadId = lm.Id WHERE cbo.HouseId = h.Id AND cbo.IsDelete = 0 LIMIT 1) AS BookedByLeadName,
                                  (SELECT lm.Id FROM customer_booking_order cbo JOIN lead_master lm ON cbo.LeadId = lm.Id WHERE cbo.HouseId = h.Id AND cbo.IsDelete = 0 LIMIT 1) AS BookedByLeadId
                           FROM house_master h
                           LEFT JOIN project_master p   ON h.ProjectId   = p.Id
                           LEFT JOIN house_type_master ht ON h.HouseTypeId = ht.Id
                           LEFT JOIN house_status_master hs ON h.StatusId    = hs.Id
                           {where}
                           ORDER BY h.Id DESC";

            var dt = _db.GetData(query, parameters);
            var list = new List<HouseModel>();

            foreach (DataRow row in dt.Rows)
                list.Add(MapHouseFromRow(row));

            return list;
        }

        /// <summary>
        /// Get a single house by Id
        /// </summary>
        public HouseModel? GetHouseById(int id)
        {
            var query = @"SELECT h.Id, h.CompanyId, h.ProjectId, h.HouseName, h.HouseCode,
                                 h.HouseTypeId, h.HouseNumber, h.EstimatePrice, h.SellPrice,
                                 h.StatusId, h.DOC, h.DOM,
                                 p.ProjectName,
                                 ht.TypeName AS HouseTypeName,
                                 hs.StatusName,
                                 (SELECT COUNT(*) FROM lead_master lm WHERE lm.InterestedPropertyId = h.Id AND lm.IsActive = 1 AND lm.StatusId != 9) AS InterestedLeadsCount,
                                 (SELECT lm.Name FROM customer_booking_order cbo JOIN lead_master lm ON cbo.LeadId = lm.Id WHERE cbo.HouseId = h.Id AND cbo.IsDelete = 0 LIMIT 1) AS BookedByLeadName,
                                 (SELECT lm.Id FROM customer_booking_order cbo JOIN lead_master lm ON cbo.LeadId = lm.Id WHERE cbo.HouseId = h.Id AND cbo.IsDelete = 0 LIMIT 1) AS BookedByLeadId
                          FROM house_master h
                          LEFT JOIN project_master p   ON h.ProjectId   = p.Id
                          LEFT JOIN house_type_master ht ON h.HouseTypeId = ht.Id
                          LEFT JOIN house_status_master hs ON h.StatusId    = hs.Id
                          WHERE h.Id = @Id";

            var dt = _db.GetData(query, new Dictionary<string, object> { { "@Id", id } });
            return dt.Rows.Count == 0 ? null : MapHouseFromRow(dt.Rows[0]);
        }

        /// <summary>
        /// Add a new house / property
        /// </summary>
        public ResponseModel AddHouse(HouseModel model)
        {
            var response = new ResponseModel();
            try
            {
                // Check for duplicate HouseCode within same project
                if (!string.IsNullOrEmpty(model.HouseCode))
                {
                    var checkQuery = "SELECT COUNT(*) FROM house_master WHERE HouseCode = @HouseCode AND ProjectId = @ProjectId";
                    var count = Convert.ToInt32(_db.ExecuteScalar(checkQuery, new Dictionary<string, object>
                    {
                        { "@HouseCode", model.HouseCode },
                        { "@ProjectId", model.ProjectId }
                    }));

                    if (count > 0)
                    {
                        response.Status = false;
                        response.Message = "House Code already exists for this project!";
                        return response;
                    }
                }

                var insertQuery = @"INSERT INTO house_master
                                        (CompanyId, ProjectId, HouseName, HouseCode, HouseTypeId,
                                         HouseNumber, EstimatePrice, SellPrice, StatusId, DOC)
                                    VALUES
                                        (@CompanyId, @ProjectId, @HouseName, @HouseCode, @HouseTypeId,
                                         @HouseNumber, @EstimatePrice, @SellPrice, @StatusId, NOW())";

                var newId = _db.ExecuteInsert(insertQuery, BuildParams(model));

                response.Status = true;
                response.Message = "Property added successfully!";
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
        /// Update an existing house / property
        /// </summary>
        public ResponseModel UpdateHouse(HouseModel model)
        {
            var response = new ResponseModel();
            try
            {
                // Check for duplicate HouseCode within same project (exclude self)
                if (!string.IsNullOrEmpty(model.HouseCode))
                {
                    var checkQuery = "SELECT COUNT(*) FROM house_master WHERE HouseCode = @HouseCode AND ProjectId = @ProjectId AND Id != @Id";
                    var count = Convert.ToInt32(_db.ExecuteScalar(checkQuery, new Dictionary<string, object>
                    {
                        { "@HouseCode", model.HouseCode },
                        { "@ProjectId", model.ProjectId },
                        { "@Id",        model.Id }
                    }));

                    if (count > 0)
                    {
                        response.Status = false;
                        response.Message = "House Code already exists for this project!";
                        return response;
                    }
                }

                var updateQuery = @"UPDATE house_master SET
                                        CompanyId     = @CompanyId,
                                        ProjectId     = @ProjectId,
                                        HouseName     = @HouseName,
                                        HouseCode     = @HouseCode,
                                        HouseTypeId   = @HouseTypeId,
                                        HouseNumber   = @HouseNumber,
                                        EstimatePrice = @EstimatePrice,
                                        SellPrice     = @SellPrice,
                                        StatusId      = @StatusId,
                                        DOM           = NOW()
                                    WHERE Id = @Id";

                var param = BuildParams(model);
                param.Add("@Id", model.Id);
                _db.ExecuteQuery(updateQuery, param);

                response.Status = true;
                response.Message = "Property updated successfully!";
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        /// <summary>
        /// Delete a house / property (hard delete)
        /// </summary>
        public ResponseModel DeleteHouse(int id)
        {
            var response = new ResponseModel();
            try
            {
                _db.ExecuteQuery(
                    "DELETE FROM house_master WHERE Id = @Id",
                    new Dictionary<string, object> { { "@Id", id } }
                );
                response.Status = true;
                response.Message = "Property deleted successfully!";
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        #endregion

        #region Dashboard Counts

        /// <summary>
        /// Returns property counts grouped by status for the dashboard stat cards.
        /// StatusId: 1=Available, 2=Booked, 3=Sold, 4=Hold, 5=Cancelled
        /// Optionally scoped by companyId / projectId.
        /// </summary>
        public Dictionary<int, int> GetHouseStatusCounts(int? companyId = null, int? projectId = null)
        {
            var conditions = new List<string>();
            var parameters = new Dictionary<string, object>();

            if (companyId.HasValue)
            {
                conditions.Add("CompanyId = @CompanyId");
                parameters.Add("@CompanyId", companyId.Value);
            }
            if (projectId.HasValue)
            {
                conditions.Add("ProjectId = @ProjectId");
                parameters.Add("@ProjectId", projectId.Value);
            }

            var where = conditions.Count > 0 ? "WHERE " + string.Join(" AND ", conditions) : "";

            var query = $"SELECT StatusId, COUNT(*) AS Cnt FROM house_master {where} GROUP BY StatusId";

            var dt = _db.GetData(query, parameters);
            var result = new Dictionary<int, int>();

            foreach (DataRow row in dt.Rows)
                result[Convert.ToInt32(row["StatusId"])] = Convert.ToInt32(row["Cnt"]);

            return result;
        }

        /// <summary>
        /// Returns property counts grouped by status with status names for the pie chart.
        /// Joins house_master with house_status_master.
        /// </summary>
        public List<PropertyStatusItem> GetPropertyStatusData(int? companyId = null, int? projectId = null)
        {
            var conditions = new List<string>();
            var parameters = new Dictionary<string, object>();

            if (companyId.HasValue)
            {
                conditions.Add("h.CompanyId = @CompanyId");
                parameters.Add("@CompanyId", companyId.Value);
            }
            if (projectId.HasValue)
            {
                conditions.Add("h.ProjectId = @ProjectId");
                parameters.Add("@ProjectId", projectId.Value);
            }

            var where = conditions.Count > 0 ? "AND " + string.Join(" AND ", conditions) : "";

            var query = $@"SELECT s.StatusName, COUNT(h.Id) AS Cnt 
                           FROM house_status_master s 
                           LEFT JOIN house_master h ON h.StatusId = s.Id {where}
                           WHERE s.IsActive = 1 
                           GROUP BY s.Id, s.StatusName 
                           ORDER BY s.Id";

            var dt = _db.GetData(query, parameters);
            var list = new List<PropertyStatusItem>();

            foreach (DataRow row in dt.Rows)
            {
                list.Add(new PropertyStatusItem
                {
                    StatusName = row["StatusName"]?.ToString() ?? "",
                    Count = Convert.ToInt32(row["Cnt"])
                });
            }

            return list;
        }

        #endregion

        #region Lookup Data

        /// <summary>
        /// Get all active house types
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
        /// Get all active house statuses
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

        #region Private Helpers

        private Dictionary<string, object> BuildParams(HouseModel m) =>
            new Dictionary<string, object>
            {
                { "@CompanyId",     m.CompanyId },
                { "@ProjectId",     m.ProjectId },
                { "@HouseName",     m.HouseName },
                { "@HouseCode",     m.HouseCode     ?? (object)DBNull.Value },
                { "@HouseTypeId",   m.HouseTypeId },
                { "@HouseNumber",   m.HouseNumber   ?? (object)DBNull.Value },
                { "@EstimatePrice", m.EstimatePrice },
                { "@SellPrice",     m.SellPrice },
                { "@StatusId",      m.StatusId }
            };

        private HouseModel MapHouseFromRow(DataRow row) =>
            new HouseModel
            {
                Id            = Convert.ToInt32(row["Id"]),
                CompanyId     = Convert.ToInt32(row["CompanyId"]),
                ProjectId     = Convert.ToInt32(row["ProjectId"]),
                HouseName     = row["HouseName"].ToString()!,
                HouseCode     = row["HouseCode"]?.ToString(),
                HouseTypeId   = row["HouseTypeId"] != DBNull.Value ? Convert.ToInt32(row["HouseTypeId"]) : 0,
                HouseNumber   = row["HouseNumber"]?.ToString(),
                EstimatePrice = row["EstimatePrice"] != DBNull.Value ? Convert.ToDecimal(row["EstimatePrice"]) : 0,
                SellPrice     = row["SellPrice"]     != DBNull.Value ? Convert.ToDecimal(row["SellPrice"])     : 0,
                StatusId      = row["StatusId"]      != DBNull.Value ? Convert.ToInt32(row["StatusId"])        : 0,
                DOC           = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                DOM           = row["DOM"] != DBNull.Value ? Convert.ToDateTime(row["DOM"]) : null,
                ProjectName   = row["ProjectName"]?.ToString(),
                HouseTypeName = row["HouseTypeName"]?.ToString(),
                StatusName    = row["StatusName"]?.ToString(),
                InterestedLeadsCount = row.Table.Columns.Contains("InterestedLeadsCount") && row["InterestedLeadsCount"] != DBNull.Value ? Convert.ToInt32(row["InterestedLeadsCount"]) : 0,
                BookedByLeadName = row.Table.Columns.Contains("BookedByLeadName") && row["BookedByLeadName"] != DBNull.Value ? row["BookedByLeadName"].ToString() : null,
                BookedByLeadId = row.Table.Columns.Contains("BookedByLeadId") && row["BookedByLeadId"] != DBNull.Value ? Convert.ToInt32(row["BookedByLeadId"]) : null
            };

        #endregion
    }
}
