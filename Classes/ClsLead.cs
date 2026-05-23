using Real_Estate.Models;
using System.Data;

namespace Real_Estate.Classes
{
    public class ClsLead
    {
        private readonly MySQLDB _db;

        public ClsLead(string connectionString)
        {
            _db = new MySQLDB(connectionString);
        }

        #region Lead CRUD

        /// <summary>
        /// Get all leads scoped by company/project with joined names
        /// </summary>
        public List<LeadModel> GetAllLeads(int? companyId = null, int? projectId = null)
        {
            var conditions = new List<string>();
            var parameters = new Dictionary<string, object>();

            conditions.Add("l.IsActive = 1");

            if (companyId.HasValue)
            {
                conditions.Add("l.CompanyId = @CompanyId");
                parameters.Add("@CompanyId", companyId.Value);
            }
            if (projectId.HasValue)
            {
                conditions.Add("l.ProjectId = @ProjectId");
                parameters.Add("@ProjectId", projectId.Value);
            }

            var where = conditions.Count > 0 ? "WHERE " + string.Join(" AND ", conditions) : "";

            var query = $@"SELECT l.Id, l.CompanyId, l.ProjectId,
                                  l.Name, l.Mobile, l.Email,
                                  l.Budget, l.PropertyId, l.InterestedPropertyId, l.Remark, l.LostRemark,
                                  l.Source, l.ReferanceBy, l.ReferanceMobile, l.StatusId, l.AssignedTo,
                                  l.IsActive, l.DOC, l.DOM,
                                  ls.StatusName,
                                  ht.TypeName AS HouseTypeName,
                                  hm.HouseNumber,
                                  u.Name AS AssignedToName,
                                  p.ProjectName,
                                  (SELECT lf.NextFollowupDate
                                   FROM lead_followup lf
                                   WHERE lf.LeadId = l.Id
                                   ORDER BY lf.Id DESC LIMIT 1) AS NextFollowupDate
                           FROM lead_master l
                           LEFT JOIN lead_status_master ls ON l.StatusId = ls.Id
                           LEFT JOIN house_type_master ht ON l.PropertyId = ht.Id
                           LEFT JOIN house_master hm ON l.InterestedPropertyId = hm.Id
                           LEFT JOIN user u ON l.AssignedTo = u.Id
                           LEFT JOIN project_master p ON l.ProjectId = p.Id
                           {where}
                           ORDER BY l.Id DESC";

            var dt = _db.GetData(query, parameters);
            var list = new List<LeadModel>();

            foreach (DataRow row in dt.Rows)
                list.Add(MapLeadFromRow(row));

            return list;
        }

        /// <summary>
        /// Get a single lead by Id with all details
        /// </summary>
        public LeadModel? GetLeadById(int id)
        {
            var query = @"SELECT l.Id, l.CompanyId, l.ProjectId,
                                 l.Name, l.Mobile, l.Email,
                                 l.Budget, l.PropertyId, l.InterestedPropertyId, l.Remark, l.LostRemark,
                                 l.Source, l.ReferanceBy, l.ReferanceMobile, l.StatusId, l.AssignedTo,
                                 l.IsActive, l.DOC, l.DOM,
                                 ls.StatusName,
                                 ht.TypeName AS HouseTypeName,
                                 hm.HouseNumber,
                                 u.Name AS AssignedToName,
                                 p.ProjectName,
                                 (SELECT lf.NextFollowupDate
                                  FROM lead_followup lf
                                  WHERE lf.LeadId = l.Id
                                  ORDER BY lf.Id DESC LIMIT 1) AS NextFollowupDate
                          FROM lead_master l
                          LEFT JOIN lead_status_master ls ON l.StatusId = ls.Id
                          LEFT JOIN house_type_master ht ON l.PropertyId = ht.Id
                          LEFT JOIN house_master hm ON l.InterestedPropertyId = hm.Id
                          LEFT JOIN user u ON l.AssignedTo = u.Id
                          LEFT JOIN project_master p ON l.ProjectId = p.Id
                          WHERE l.Id = @Id";

            var dt = _db.GetData(query, new Dictionary<string, object> { { "@Id", id } });
            return dt.Rows.Count == 0 ? null : MapLeadFromRow(dt.Rows[0]);
        }

        /// <summary>
        /// Add a new lead
        /// </summary>
        public ResponseModel AddLead(LeadModel model, string currentUserName = "A user")
        {
            var response = new ResponseModel();
            try
            {
                // Check for duplicate mobile in same project
                if (!string.IsNullOrEmpty(model.Mobile))
                {
                    var checkQuery = "SELECT COUNT(*) FROM lead_master WHERE Mobile = @Mobile AND ProjectId = @ProjectId AND IsActive = 1";
                    var count = Convert.ToInt32(_db.ExecuteScalar(checkQuery, new Dictionary<string, object>
                    {
                        { "@Mobile", model.Mobile },
                        { "@ProjectId", model.ProjectId }
                    }));

                    if (count > 0)
                    {
                        response.Status = false;
                        response.Message = "A lead with this mobile number already exists!";
                        return response;
                    }
                }

                var insertQuery = @"INSERT INTO lead_master
                                        (CompanyId, ProjectId, Name, Mobile, Email,
                                         Budget, PropertyId, InterestedPropertyId, Remark, LostRemark, Source, ReferanceBy, ReferanceMobile, StatusId, AssignedTo,
                                         IsActive, DOC)
                                    VALUES
                                        (@CompanyId, @ProjectId, @Name, @Mobile, @Email,
                                         @Budget, @PropertyId, @InterestedPropertyId, @Remark, @LostRemark, @Source, @ReferanceBy, @ReferanceMobile, @StatusId, @AssignedTo,
                                         1, NOW())";

                var newId = _db.ExecuteInsert(insertQuery, BuildLeadParams(model));

                response.Status = true;
                response.Message = "Lead added successfully!";
                response.Data = newId;

                // Send notification to the assigned user
                if (model.AssignedTo > 0)
                {
                    var statusQuery = "SELECT StatusName FROM lead_status_master WHERE Id = @StatusId";
                    var statusDt = _db.GetData(statusQuery, new Dictionary<string, object> { { "@StatusId", model.StatusId } });
                    var statusName = statusDt.Rows.Count > 0 ? statusDt.Rows[0]["StatusName"]?.ToString() : "New";

                    string houseNo = "";
                    if ((model.InterestedPropertyId ?? 0) > 0)
                    {
                        var houseQuery = "SELECT HouseNumber FROM house_master WHERE Id = @Id";
                        var houseDt = _db.GetData(houseQuery, new Dictionary<string, object> { { "@Id", model.InterestedPropertyId } });
                        if (houseDt.Rows.Count > 0)
                        {
                            houseNo = houseDt.Rows[0]["HouseNumber"]?.ToString() ?? "";
                        }
                    }

                    string message = $"{currentUserName} added lead '{model.Name}' with status '{statusName}'";
                    if (!string.IsNullOrEmpty(houseNo))
                    {
                        message += $" for House No '{houseNo}'";
                    }
                    message += " and assigned it to you.";

                    SendNotification(model.AssignedTo, "New Lead Assigned", message, 2, $"/Lead/Index");
                }
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        /// <summary>
        /// Send a notification related to a lead
        /// </summary>
        public void SendNotification(int? userId, string title, string message, int? typeId, string? actionUrl)
        {
            var query = @"INSERT INTO notification (UserId, Title, Message, TypeId, ActionUrl, IsRead, DOC)
                          VALUES (@UserId, @Title, @Message, @TypeId, @ActionUrl, 0, NOW())";

            var parameters = new Dictionary<string, object>
            {
                { "@UserId", userId ?? (object)DBNull.Value },
                { "@Title", title ?? (object)DBNull.Value },
                { "@Message", message ?? (object)DBNull.Value },
                { "@TypeId", typeId ?? (object)DBNull.Value },
                { "@ActionUrl", actionUrl ?? (object)DBNull.Value }
            };

            _db.ExecuteQuery(query, parameters);
        }

        /// <summary>
        /// Update an existing lead
        /// </summary>
        public ResponseModel UpdateLead(LeadModel model, string currentUserName = "A user")
        {
            var response = new ResponseModel();
            try
            {
                // Check for duplicate mobile (exclude self)
                if (!string.IsNullOrEmpty(model.Mobile))
                {
                    var checkQuery = "SELECT COUNT(*) FROM lead_master WHERE Mobile = @Mobile AND ProjectId = @ProjectId AND Id != @Id AND IsActive = 1";
                    var count = Convert.ToInt32(_db.ExecuteScalar(checkQuery, new Dictionary<string, object>
                    {
                        { "@Mobile", model.Mobile },
                        { "@ProjectId", model.ProjectId },
                        { "@Id", model.Id }
                    }));

                    if (count > 0)
                    {
                        response.Status = false;
                        response.Message = "A lead with this mobile number already exists!";
                        return response;
                    }
                }

                var updateQuery = @"UPDATE lead_master SET
                                        Name                 = @Name,
                                        Mobile               = @Mobile,
                                        Email                = @Email,
                                        Budget               = @Budget,
                                        PropertyId           = @PropertyId,
                                        InterestedPropertyId = @InterestedPropertyId,
                                        Source               = @Source,
                                        Remark               = @Remark,
                                        LostRemark           = @LostRemark,
                                        ReferanceBy          = @ReferanceBy,
                                        ReferanceMobile      = @ReferanceMobile,
                                        StatusId             = @StatusId,
                                        AssignedTo           = @AssignedTo,
                                        DOM                  = NOW()
                                    WHERE Id = @Id";

                var param = BuildLeadParams(model);
                param.Add("@Id", model.Id);
                _db.ExecuteQuery(updateQuery, param);

                response.Status = true;
                response.Message = "Lead updated successfully!";

                // Send notification to the assigned user
                if (model.AssignedTo > 0)
                {
                    var statusQuery = "SELECT StatusName FROM lead_status_master WHERE Id = @StatusId";
                    var statusDt = _db.GetData(statusQuery, new Dictionary<string, object> { { "@StatusId", model.StatusId } });
                    var statusName = statusDt.Rows.Count > 0 ? statusDt.Rows[0]["StatusName"]?.ToString() : "Updated";

                    string houseNo = "";
                    if ((model.InterestedPropertyId ?? 0) > 0)
                    {
                        var houseQuery = "SELECT HouseNumber FROM house_master WHERE Id = @Id";
                        var houseDt = _db.GetData(houseQuery, new Dictionary<string, object> { { "@Id", model.InterestedPropertyId } });
                        if (houseDt.Rows.Count > 0)
                        {
                            houseNo = houseDt.Rows[0]["HouseNumber"]?.ToString() ?? "";
                        }
                    }

                    string message = $"{currentUserName} updated lead '{model.Name}' status to '{statusName}'";
                    if (!string.IsNullOrEmpty(houseNo))
                    {
                        message += $" for House No '{houseNo}'";
                    }
                    message += ".";

                    SendNotification(model.AssignedTo, "Lead Updated", message, 2, $"/Lead/Index");
                }

                // 🔥 NEW: If lead is marked as Lost (Status 9), release the property hold (back to Available - Status 1)
                if (model.StatusId == 9 && (model.InterestedPropertyId ?? 0) > 0)
                {
                    _db.ExecuteQuery("UPDATE house_master SET StatusId = 1, DOM = NOW() WHERE Id = @Id AND StatusId = 4",
                        new Dictionary<string, object> { { "@Id", model.InterestedPropertyId.Value } });
                }
                // If lead is marked as Interested (Status 4), ensure property is on Hold (Status 4)
                else if (model.StatusId == 4 && (model.InterestedPropertyId ?? 0) > 0)
                {
                    _db.ExecuteQuery("UPDATE house_master SET StatusId = 4, DOM = NOW() WHERE Id = @Id AND StatusId = 1",
                        new Dictionary<string, object> { { "@Id", model.InterestedPropertyId.Value } });
                }
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        /// <summary>
        /// Soft delete a lead
        /// </summary>
        public ResponseModel DeleteLead(int id)
        {
            var response = new ResponseModel();
            try
            {
                _db.ExecuteQuery(
                    "UPDATE lead_master SET IsActive = 0, DOM = NOW() WHERE Id = @Id",
                    new Dictionary<string, object> { { "@Id", id } }
                );
                response.Status = true;
                response.Message = "Lead deleted successfully!";
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        public List<LeadModel> GetOtherInterestedLeads(int propertyId, int excludeLeadId)
        {
            var query = @"SELECT Id, Name, Budget 
                          FROM lead_master 
                          WHERE InterestedPropertyId = @PropertyId 
                          AND Id != @ExcludeLeadId 
                          AND IsActive = 1
                          AND StatusId != 9
                          ORDER BY Budget DESC";

            var dt = _db.GetData(query, new Dictionary<string, object> 
            { 
                { "@PropertyId", propertyId },
                { "@ExcludeLeadId", excludeLeadId }
            });

            var list = new List<LeadModel>();
            foreach (DataRow row in dt.Rows)
            {
                list.Add(new LeadModel
                {
                    Id = Convert.ToInt32(row["Id"]),
                    Name = row["Name"].ToString() ?? string.Empty,
                    Budget = row["Budget"] != DBNull.Value ? Convert.ToDecimal(row["Budget"]) : 0
                });
            }
            return list;
        }

        #endregion

        #region Follow-up CRUD

        /// <summary>
        /// Add a follow-up entry for a lead
        /// </summary>
        public ResponseModel AddFollowup(LeadFollowupModel model)
        {
            var response = new ResponseModel();
            try
            {
                var insertQuery = @"INSERT INTO lead_followup
                                        (LeadId, FollowupDate, Remark, NextFollowupDate, StatusId, AddedBy, DOC)
                                    VALUES
                                        (@LeadId, @FollowupDate, @Remark, @NextFollowupDate, @StatusId, @AddedBy, NOW())";

                var parameters = new Dictionary<string, object>
                {
                    { "@LeadId",          model.LeadId },
                    { "@FollowupDate",    model.FollowupDate ?? (object)DBNull.Value },
                    { "@Remark",          model.Remark ?? (object)DBNull.Value },
                    { "@NextFollowupDate", model.NextFollowupDate ?? (object)DBNull.Value },
                    { "@StatusId",        model.StatusId > 0 ? model.StatusId : (object)DBNull.Value },
                    { "@AddedBy",         model.AddedBy ?? (object)DBNull.Value }
                };

                var newId = _db.ExecuteInsert(insertQuery, parameters);

                // Also update the lead's status & property if provided
                if (model.StatusId > 0 || model.InterestedPropertyId.HasValue)
                {
                    var updateParts = new List<string>();
                    var updateParams = new Dictionary<string, object> { { "@LeadId", model.LeadId } };

                    if (model.StatusId > 0)
                    {
                        updateParts.Add("StatusId = @StatusId");
                        updateParams.Add("@StatusId", model.StatusId);
                    }
                    if (model.InterestedPropertyId.HasValue)
                    {
                        updateParts.Add("InterestedPropertyId = @InterestedPropertyId");
                        updateParams.Add("@InterestedPropertyId", model.InterestedPropertyId.Value);
                    }

                    if (updateParts.Count > 0)
                    {
                        var updateMasterQuery = $"UPDATE lead_master SET {string.Join(", ", updateParts)}, DOM = NOW() WHERE Id = @LeadId";
                        _db.ExecuteQuery(updateMasterQuery, updateParams);
                    }

                    // ALSO update the property status in house_master
                    if (model.InterestedPropertyId.HasValue)
                    {
                        // If status is Lost (9), set property to Available (1). Otherwise set to Hold (4).
                        int houseStatus = (model.StatusId == 9) ? 1 : 4;
                        _db.ExecuteQuery(
                            "UPDATE house_master SET StatusId = @StatusId, DOM = NOW() WHERE Id = @PropertyId",
                            new Dictionary<string, object> { 
                                { "@StatusId", houseStatus },
                                { "@PropertyId", model.InterestedPropertyId.Value } 
                            }
                        );
                    }
                    else if (model.StatusId == 9)
                    {
                        // If status changed to Lost but no property ID in model, release the current lead's property
                        _db.ExecuteQuery(@"UPDATE house_master h 
                                           INNER JOIN lead_master l ON l.InterestedPropertyId = h.Id 
                                           SET h.StatusId = 1, h.DOM = NOW() 
                                           WHERE l.Id = @LeadId AND h.StatusId = 4",
                            new Dictionary<string, object> { { "@LeadId", model.LeadId } });
                    }
                }

                response.Status = true;
                response.Message = "Follow-up added successfully!";
                response.Data = newId;

                // Send notification to the assigned user
                var leadDataQuery = "SELECT AssignedTo, Name FROM lead_master WHERE Id = @LeadId";
                var leadDt = _db.GetData(leadDataQuery, new Dictionary<string, object> { { "@LeadId", model.LeadId } });
                
                var userNameQuery = "SELECT Name FROM user WHERE Id = @UserId";
                var userDt = _db.GetData(userNameQuery, new Dictionary<string, object> { { "@UserId", model.AddedBy } });
                var addedByName = userDt.Rows.Count > 0 ? userDt.Rows[0]["Name"]?.ToString() : "A user";

                if (leadDt.Rows.Count > 0)
                {
                    var assignedTo = leadDt.Rows[0]["AssignedTo"] != DBNull.Value ? Convert.ToInt32(leadDt.Rows[0]["AssignedTo"]) : 0;
                    var leadName = leadDt.Rows[0]["Name"]?.ToString() ?? "Lead";

                    if (assignedTo > 0)
                    {
                        SendNotification(assignedTo, "Follow-up Added", $"{addedByName} added a follow-up for lead '{leadName}'.", 2, $"/Lead/Index");
                    }
                }
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        /// <summary>
        /// Get all follow-ups for a lead (newest first)
        /// </summary>
        public List<LeadFollowupModel> GetFollowupsByLeadId(int leadId)
        {
            var query = @"SELECT lf.Id, lf.LeadId, lf.FollowupDate, lf.Remark,
                                 lf.NextFollowupDate, lf.StatusId, lf.DOC, lf.AddedBy,
                                 ls.StatusName,
                                 u.Name AS AddedByName
                          FROM lead_followup lf
                          LEFT JOIN lead_status_master ls ON lf.StatusId = ls.Id
                          LEFT JOIN user u ON lf.AddedBy = u.Id
                          WHERE lf.LeadId = @LeadId
                          ORDER BY lf.Id DESC";

            var dt = _db.GetData(query, new Dictionary<string, object> { { "@LeadId", leadId } });
            var list = new List<LeadFollowupModel>();

            foreach (DataRow row in dt.Rows)
            {
                list.Add(new LeadFollowupModel
                {
                    Id              = Convert.ToInt32(row["Id"]),
                    LeadId          = Convert.ToInt32(row["LeadId"]),
                    FollowupDate    = row["FollowupDate"] != DBNull.Value ? Convert.ToDateTime(row["FollowupDate"]) : null,
                    Remark          = row["Remark"]?.ToString(),
                    NextFollowupDate = row["NextFollowupDate"] != DBNull.Value ? Convert.ToDateTime(row["NextFollowupDate"]) : null,
                    StatusId        = row["StatusId"] != DBNull.Value ? Convert.ToInt32(row["StatusId"]) : 0,
                    AddedBy         = row["AddedBy"] != DBNull.Value ? Convert.ToInt32(row["AddedBy"]) : 0,
                    DOC             = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                    StatusName      = row["StatusName"]?.ToString(),
                    AddedByName     = row["AddedByName"]?.ToString()
                });
            }
            return list;
        }

        #endregion

        #region Lookup Data

        /// <summary>
        /// Get all active lead statuses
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
        /// Get all active lead sources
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
        /// Get all active houses (properties) for dropdowns
        /// </summary>
        public List<HouseModel> GetProperties(int? projectId = null)
        {
            var query = @"
        SELECT h.Id, h.HouseName, h.HouseNumber, s.StatusName
        FROM house_master h
        INNER JOIN house_status_master s ON h.StatusId = s.Id
        WHERE s.StatusName IN ('Available', 'Hold')";

            if (projectId.HasValue)
                query += " AND h.ProjectId = @ProjectId";

            query += " ORDER BY h.HouseNumber";

            var dt = _db.GetData(query, projectId.HasValue ? new Dictionary<string, object> { { "@ProjectId", projectId.Value } } : null);

            var list = new List<HouseModel>();

            foreach (DataRow row in dt.Rows)
            {
                list.Add(new HouseModel
                {
                    Id = Convert.ToInt32(row["Id"]),
                    HouseName = row["HouseName"].ToString()!,
                    HouseNumber = row["HouseNumber"].ToString(),
                    StatusName = row["StatusName"].ToString() // 👈 add this in model
                });
            }

            return list;
        }
        #endregion

        #region Private Helpers

        private Dictionary<string, object> BuildLeadParams(LeadModel m) =>
            new Dictionary<string, object>
            {
                { "@CompanyId",            m.CompanyId },
                { "@ProjectId",            m.ProjectId },
                { "@Name",                 m.Name ?? (object)DBNull.Value },
                { "@Mobile",               m.Mobile ?? (object)DBNull.Value },
                { "@Email",                m.Email ?? (object)DBNull.Value },
                { "@Budget",               m.Budget },
                { "@PropertyId", m.PropertyId > 0 ? m.PropertyId : (object)DBNull.Value },
                { "@InterestedPropertyId", m.InterestedPropertyId ?? (object)DBNull.Value },
                { "@Source",               m.Source ?? (object)DBNull.Value },
                { "@Remark",               m.Remark ?? (object)DBNull.Value },
                { "@LostRemark",           m.LostRemark ?? (object)DBNull.Value },
                { "@ReferanceBy",          m.ReferanceBy ?? (object)DBNull.Value },
                { "@ReferanceMobile",      m.ReferanceMobile ?? (object)DBNull.Value },
                { "@StatusId",             m.StatusId > 0 ? m.StatusId : (object)DBNull.Value },
                { "@AssignedTo",           m.AssignedTo > 0 ? m.AssignedTo : (object)DBNull.Value }
            };

        private LeadModel MapLeadFromRow(DataRow row) =>
            new LeadModel
            {
                Id                   = Convert.ToInt32(row["Id"]),
                CompanyId            = Convert.ToInt32(row["CompanyId"]),
                ProjectId            = Convert.ToInt32(row["ProjectId"]),
                Name                 = row["Name"]?.ToString() ?? string.Empty,
                Mobile               = row["Mobile"]?.ToString() ?? string.Empty,
                Email                = row["Email"]?.ToString(),
                Budget               = row["Budget"] != DBNull.Value ? Convert.ToDecimal(row["Budget"]) : 0,
                PropertyId           = row["PropertyId"] != DBNull.Value ? Convert.ToInt32(row["PropertyId"]) : 0,
                InterestedPropertyId = row["InterestedPropertyId"] != DBNull.Value ? (int?)Convert.ToInt32(row["InterestedPropertyId"]) : null,
                Source               = row["Source"]?.ToString(),
                Remark               = row["Remark"]?.ToString(),
                LostRemark           = row["LostRemark"]?.ToString(),
                ReferanceBy          = row["ReferanceBy"]?.ToString(),
                ReferanceMobile      = row["ReferanceMobile"]?.ToString(),
                StatusId             = row["StatusId"] != DBNull.Value ? Convert.ToInt32(row["StatusId"]) : 0,
                AssignedTo           = row["AssignedTo"] != DBNull.Value ? Convert.ToInt32(row["AssignedTo"]) : 0,
                IsActive             = row["IsActive"] != DBNull.Value && Convert.ToInt32(row["IsActive"]) == 1,
                DOC                  = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                DOM                  = row["DOM"] != DBNull.Value ? Convert.ToDateTime(row["DOM"]) : null,
                StatusName           = row["StatusName"]?.ToString(),
                HouseTypeName        = row["HouseTypeName"]?.ToString(),
                HouseNumber          = row["HouseNumber"]?.ToString(),
                AssignedToName       = row["AssignedToName"]?.ToString(),
                ProjectName          = row["ProjectName"]?.ToString(),
                NextFollowupDate     = row["NextFollowupDate"] != DBNull.Value ? Convert.ToDateTime(row["NextFollowupDate"]) : null
            };

        /// <summary>
        /// Get detailed follow-up list for lead details view
        /// </summary>
        public List<LeadFollowupModel> GetLeadFollowupList(int leadId)
        {
            var query = @"SELECT lf.*, ls.StatusName, u.Name AS AddedByName
                          FROM lead_followup lf
                          LEFT JOIN lead_status_master ls ON lf.StatusId = ls.Id
                          LEFT JOIN user u ON lf.AddedBy = u.Id
                          WHERE lf.LeadId = @LeadId
                          ORDER BY lf.FollowupDate DESC, lf.Id DESC";

            var dt = _db.GetData(query, new Dictionary<string, object> { { "@LeadId", leadId } });
            var list = new List<LeadFollowupModel>();

            foreach (DataRow row in dt.Rows)
            {
                list.Add(new LeadFollowupModel
                {
                    Id              = Convert.ToInt32(row["Id"]),
                    LeadId          = Convert.ToInt32(row["LeadId"]),
                    FollowupDate    = row["FollowupDate"] != DBNull.Value ? Convert.ToDateTime(row["FollowupDate"]) : null,
                    Remark          = row["Remark"]?.ToString(),
                    NextFollowupDate = row["NextFollowupDate"] != DBNull.Value ? Convert.ToDateTime(row["NextFollowupDate"]) : null,
                    StatusId        = row["StatusId"] != DBNull.Value ? Convert.ToInt32(row["StatusId"]) : 0,
                    AddedBy         = row["AddedBy"] != DBNull.Value ? Convert.ToInt32(row["AddedBy"]) : 0,
                    DOC             = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                    StatusName      = row["StatusName"]?.ToString(),
                    AddedByName     = row["AddedByName"]?.ToString()
                });
            }
            return list;
        }

        /// <summary>
        /// Get all follow-ups for the current project (for the global follow-up list)
        /// </summary>
        public List<LeadFollowupModel> GetAllFollowups(int companyId, int projectId)
        {
            var query = @"SELECT lf.*, ls.StatusName, u.Name AS AddedByName,
                                 l.Name AS LeadName, l.Mobile AS LeadMobile
                          FROM lead_followup lf
                          INNER JOIN lead_master l ON lf.LeadId = l.Id
                          LEFT JOIN lead_status_master ls ON lf.StatusId = ls.Id
                          LEFT JOIN user u ON lf.AddedBy = u.Id
                          WHERE l.CompanyId = @CompanyId AND l.ProjectId = @ProjectId
                          ORDER BY lf.FollowupDate DESC, lf.Id DESC";

            var dt = _db.GetData(query, new Dictionary<string, object> 
            { 
                { "@CompanyId", companyId },
                { "@ProjectId", projectId } 
            });
            
            var list = new List<LeadFollowupModel>();
            foreach (DataRow row in dt.Rows)
            {
                list.Add(new LeadFollowupModel
                {
                    Id              = Convert.ToInt32(row["Id"]),
                    LeadId          = Convert.ToInt32(row["LeadId"]),
                    FollowupDate    = row["FollowupDate"] != DBNull.Value ? Convert.ToDateTime(row["FollowupDate"]) : null,
                    Remark          = row["Remark"]?.ToString(),
                    NextFollowupDate = row["NextFollowupDate"] != DBNull.Value ? Convert.ToDateTime(row["NextFollowupDate"]) : null,
                    StatusId        = row["StatusId"] != DBNull.Value ? Convert.ToInt32(row["StatusId"]) : 0,
                    AddedBy         = row["AddedBy"] != DBNull.Value ? Convert.ToInt32(row["AddedBy"]) : 0,
                    DOC             = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                    StatusName      = row["StatusName"]?.ToString(),
                    AddedByName     = row["AddedByName"]?.ToString(),
                    LeadName        = row["LeadName"]?.ToString(),
                    LeadMobile      = row["LeadMobile"]?.ToString()
                });
            }
            return list;
        }

        /// <summary>
        /// Update an existing follow-up record
        /// </summary>
        public ResponseModel UpdateFollowup(LeadFollowupModel model)
        {
            var response = new ResponseModel();
            try
            {
                var query = @"UPDATE lead_followup 
                              SET FollowupDate = @FollowupDate, 
                                  Remark = @Remark, 
                                  NextFollowupDate = @NextFollowupDate, 
                                  StatusId = @StatusId 
                              WHERE Id = @Id";

                var parameters = new Dictionary<string, object>
                {
                    { "@Id",               model.Id },
                    { "@FollowupDate",     model.FollowupDate ?? (object)DBNull.Value },
                    { "@Remark",           model.Remark ?? (object)DBNull.Value },
                    { "@NextFollowupDate", model.NextFollowupDate ?? (object)DBNull.Value },
                    { "@StatusId",         model.StatusId > 0 ? model.StatusId : (object)DBNull.Value }
                };

                _db.ExecuteQuery(query, parameters);

                // We don't necessarily update lead_master here because this is editing a historical record.
                // However, if the user wants the lead's current status to change, they usually do that via a NEW follow-up.
                // For simplicity, we'll just update the follow-up record itself.

                response.Status = true;
                response.Message = "Follow-up updated successfully!";

                // Send notification to the assigned user
                var followUpQuery = "SELECT LeadId FROM lead_followup WHERE Id = @Id";
                var followUpDt = _db.GetData(followUpQuery, new Dictionary<string, object> { { "@Id", model.Id } });
                if (followUpDt.Rows.Count > 0)
                {
                    var leadId = Convert.ToInt32(followUpDt.Rows[0]["LeadId"]);
                    
                    var leadDataQuery = "SELECT AssignedTo, Name FROM lead_master WHERE Id = @LeadId";
                    var leadDt = _db.GetData(leadDataQuery, new Dictionary<string, object> { { "@LeadId", leadId } });
                    
                    var userNameQuery = "SELECT Name FROM user WHERE Id = @UserId";
                    var userDt = _db.GetData(userNameQuery, new Dictionary<string, object> { { "@UserId", model.AddedBy } });
                    var updatedByName = userDt.Rows.Count > 0 ? userDt.Rows[0]["Name"]?.ToString() : "A user";

                    if (leadDt.Rows.Count > 0)
                    {
                        var assignedTo = leadDt.Rows[0]["AssignedTo"] != DBNull.Value ? Convert.ToInt32(leadDt.Rows[0]["AssignedTo"]) : 0;
                        var leadName = leadDt.Rows[0]["Name"]?.ToString() ?? "Lead";

                        if (assignedTo > 0)
                        {
                            SendNotification(assignedTo, "Follow-up Updated", $"{updatedByName} updated a follow-up for lead '{leadName}'.", 2, $"/Lead/Details?id={leadId}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        /// <summary>
        /// Returns the total number of active leads (for the dashboard stat card).
        /// </summary>
        public int GetLeadCount(int? companyId = null, int? projectId = null)
        {
            var conditions = new List<string> { "IsActive = 1" };
            var parameters = new Dictionary<string, object>();

            if (companyId.HasValue) { conditions.Add("CompanyId = @CompanyId"); parameters.Add("@CompanyId", companyId.Value); }
            if (projectId.HasValue) { conditions.Add("ProjectId = @ProjectId"); parameters.Add("@ProjectId", projectId.Value); }

            var query = "SELECT COUNT(*) FROM lead_master WHERE " + string.Join(" AND ", conditions);
            return Convert.ToInt32(_db.ExecuteScalar(query, parameters) ?? 0);
        }

        #endregion
    }
}
