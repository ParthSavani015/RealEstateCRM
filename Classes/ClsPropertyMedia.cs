using Real_Estate.Models;
using System.Data;

namespace Real_Estate.Classes
{
    public class ClsPropertyMedia
    {
        private readonly MySQLDB _db;

        public ClsPropertyMedia(string connectionString)
        {
            _db = new MySQLDB(connectionString);
        }

        #region Media Types

        public List<MediaTypeModel> GetAllMediaTypes()
        {
            var query = "SELECT * FROM media_type_master WHERE IsActive = 1 ORDER BY Id";
            var dt = _db.GetData(query, new Dictionary<string, object>());
            var list = new List<MediaTypeModel>();

            foreach (DataRow row in dt.Rows)
            {
                list.Add(new MediaTypeModel
                {
                    Id = Convert.ToInt32(row["Id"]),
                    MediaTypeName = row["MediaTypeName"]?.ToString() ?? string.Empty,
                    Icon = row["Icon"]?.ToString(),
                    IsActive = row["IsActive"] != DBNull.Value && Convert.ToInt32(row["IsActive"]) == 1,
                    DOC = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                    DOM = row["DOM"] != DBNull.Value ? Convert.ToDateTime(row["DOM"]) : null
                });
            }
            return list;
        }

        #endregion

        #region Property Media CRUD

        public List<PropertyMediaModel> GetAllPropertyMedia(int? companyId = null, int? projectId = null, int? propertyId = null, int? mediaTypeId = null)
        {
            var conditions = new List<string> { "pm.IsActive = 1" };
            var parameters = new Dictionary<string, object>();

            if (companyId.HasValue)
            {
                conditions.Add("pm.CompanyId = @CompanyId");
                parameters.Add("@CompanyId", companyId.Value);
            }
            if (projectId.HasValue)
            {
                conditions.Add("pm.ProjectId = @ProjectId");
                parameters.Add("@ProjectId", projectId.Value);
            }
            if (propertyId.HasValue)
            {
                conditions.Add("pm.PropertyId = @PropertyId");
                parameters.Add("@PropertyId", propertyId.Value);
            }
            if (mediaTypeId.HasValue)
            {
                conditions.Add("pm.MediaTypeId = @MediaTypeId");
                parameters.Add("@MediaTypeId", mediaTypeId.Value);
            }

            var where = "WHERE " + string.Join(" AND ", conditions);

            var query = $@"
                SELECT pm.*,
                       mt.MediaTypeName,
                       ht.TypeName AS PropertyName,
                       NULL AS HouseNumber
                FROM property_media pm
                INNER JOIN media_type_master mt ON mt.Id = pm.MediaTypeId
                LEFT JOIN house_type_master ht ON ht.Id = pm.PropertyId
                {where}
                ORDER BY pm.SortOrder ASC, pm.Id DESC";

            var dt = _db.GetData(query, parameters);
            var list = new List<PropertyMediaModel>();

            foreach (DataRow row in dt.Rows)
            {
                list.Add(MapPropertyMediaFromRow(row));
            }
            return list;
        }

        public PropertyMediaModel? GetPropertyMediaById(int id)
        {
            var query = @"
                SELECT pm.*,
                       mt.MediaTypeName,
                       ht.TypeName AS PropertyName,
                       NULL AS HouseNumber
                FROM property_media pm
                INNER JOIN media_type_master mt ON mt.Id = pm.MediaTypeId
                INNER JOIN house_type_master ht ON ht.Id = pm.PropertyId
                WHERE pm.Id = @Id AND pm.IsActive = 1";

            var dt = _db.GetData(query, new Dictionary<string, object> { { "@Id", id } });
            return dt.Rows.Count == 0 ? null : MapPropertyMediaFromRow(dt.Rows[0]);
        }

        public ResponseModel AddPropertyMedia(PropertyMediaModel model)
        {
            var response = new ResponseModel();
            try
            {
                var query = @"
                    INSERT INTO property_media
                        (CompanyId, ProjectId, PropertyId, MediaTypeId, FileName, FilePath, ThumbnailPath,
                         Title, Description, VideoUrl, ExternalUrl, SortOrder,
                         IsFeatured, IsActive, DOC)
                    VALUES
                        (@CompanyId, @ProjectId, @PropertyId, @MediaTypeId, @FileName, @FilePath, @ThumbnailPath,
                         @Title, @Description, @VideoUrl, @ExternalUrl, @SortOrder,
                         @IsFeatured, 1, NOW())";

                var id = _db.ExecuteInsert(query, BuildParams(model));

                response.Status = true;
                response.Message = "Media added successfully!";
                response.Data = id;
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        public ResponseModel UpdatePropertyMedia(PropertyMediaModel model)
        {
            var response = new ResponseModel();
            try
            {
                var query = @"
                    UPDATE property_media SET
                        CompanyId = @CompanyId,
                        ProjectId = @ProjectId,
                        PropertyId = @PropertyId,
                        MediaTypeId = @MediaTypeId,
                        FileName = @FileName,
                        FilePath = @FilePath,
                        ThumbnailPath = @ThumbnailPath,
                        Title = @Title,
                        Description = @Description,
                        VideoUrl = @VideoUrl,
                        ExternalUrl = @ExternalUrl,
                        SortOrder = @SortOrder,
                        IsFeatured = @IsFeatured,
                        DOM = NOW()
                    WHERE Id = @Id";

                var parameters = BuildParams(model);
                parameters.Add("@Id", model.Id);

                _db.ExecuteQuery(query, parameters);

                response.Status = true;
                response.Message = "Media updated successfully!";
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        public ResponseModel DeletePropertyMedia(int id)
        {
            var response = new ResponseModel();
            try
            {
                _db.ExecuteQuery(
                    "UPDATE property_media SET IsActive = 0, DOM = NOW() WHERE Id = @Id",
                    new Dictionary<string, object> { { "@Id", id } }
                );

                response.Status = true;
                response.Message = "Media deleted successfully!";
            }
            catch (Exception ex)
            {
                response.Status = false;
                response.Message = "Error: " + ex.Message;
            }
            return response;
        }

        #endregion

        #region Helpers

        private static PropertyMediaModel MapPropertyMediaFromRow(DataRow row)
        {
            return new PropertyMediaModel
            {
                Id = Convert.ToInt32(row["Id"]),
                CompanyId = row["CompanyId"] != DBNull.Value ? Convert.ToInt32(row["CompanyId"]) : null,
                ProjectId = row["ProjectId"] != DBNull.Value ? Convert.ToInt32(row["ProjectId"]) : null,
                PropertyId = row["PropertyId"] != DBNull.Value ? Convert.ToInt32(row["PropertyId"]) : null,
                MediaTypeId = row["MediaTypeId"] != DBNull.Value ? Convert.ToInt32(row["MediaTypeId"]) : null,
                FileName = row["FileName"]?.ToString(),
                FilePath = row["FilePath"]?.ToString(),
                ThumbnailPath = row["ThumbnailPath"]?.ToString(),
                Title = row["Title"]?.ToString(),
                Description = row["Description"]?.ToString(),
                VideoUrl = row["VideoUrl"]?.ToString(),
                ExternalUrl = row["ExternalUrl"]?.ToString(),
                SortOrder = row["SortOrder"] != DBNull.Value ? Convert.ToInt32(row["SortOrder"]) : 0,
                IsFeatured = row["IsFeatured"] != DBNull.Value && Convert.ToInt32(row["IsFeatured"]) == 1,
                IsActive = row["IsActive"] != DBNull.Value && Convert.ToInt32(row["IsActive"]) == 1,
                DOC = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                DOM = row["DOM"] != DBNull.Value ? Convert.ToDateTime(row["DOM"]) : null,
                MediaTypeName = row["MediaTypeName"]?.ToString(),
                PropertyName = row["PropertyName"]?.ToString(),
                HouseNumber = row["HouseNumber"]?.ToString()
            };
        }

        private static Dictionary<string, object> BuildParams(PropertyMediaModel model)
        {
            return new Dictionary<string, object>
            {
                { "@CompanyId", model.CompanyId ?? (object)DBNull.Value },
                { "@ProjectId", model.ProjectId ?? (object)DBNull.Value },
                { "@PropertyId", model.PropertyId ?? (object)DBNull.Value },
                { "@MediaTypeId", model.MediaTypeId ?? (object)DBNull.Value },
                { "@FileName", model.FileName ?? (object)DBNull.Value },
                { "@FilePath", model.FilePath ?? (object)DBNull.Value },
                { "@ThumbnailPath", model.ThumbnailPath ?? (object)DBNull.Value },
                { "@Title", model.Title ?? (object)DBNull.Value },
                { "@Description", model.Description ?? (object)DBNull.Value },
                { "@VideoUrl", model.VideoUrl ?? (object)DBNull.Value },
                { "@ExternalUrl", model.ExternalUrl ?? (object)DBNull.Value },
                { "@SortOrder", model.SortOrder },
                { "@IsFeatured", model.IsFeatured ? 1 : 0 }
            };
        }

        #endregion
    }
}
