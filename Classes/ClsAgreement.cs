using Real_Estate.Models;
using System.Data;

namespace Real_Estate.Classes
{
    public class ClsAgreement
    {
        private readonly MySQLDB _db;

        public ClsAgreement(string connectionString)
        {
            _db = new MySQLDB(connectionString);
        }

        public List<AgreementTemplateModel> GetAllTemplates()
        {
            var query = "SELECT * FROM agreement_template WHERE IsActive = 1 ORDER BY Id DESC";
            var dt = _db.GetData(query);
            return dt.AsEnumerable().Select(MapRow).ToList();
        }

        public AgreementTemplateModel? GetTemplateById(int id)
        {
            var query = "SELECT * FROM agreement_template WHERE Id = @Id";
            var dt = _db.GetData(query, new Dictionary<string, object> { { "@Id", id } });
            return dt.Rows.Count > 0 ? MapRow(dt.Rows[0]) : null;
        }

        public ResponseModel SaveTemplate(AgreementTemplateModel model)
        {
            try
            {
                if (model.Id == 0)
                {
                    var query = @"INSERT INTO agreement_template (Title, AgreementTerms, CancellationTerms, IsActive) 
                                 VALUES (@Title, @AgreementTerms, @CancellationTerms, @IsActive)";
                    _db.ExecuteQuery(query, new Dictionary<string, object>
                    {
                        { "@Title", model.Title ?? "" },
                        { "@AgreementTerms", model.AgreementTerms ?? "" },
                        { "@CancellationTerms", model.CancellationTerms ?? "" },
                        { "@IsActive", model.IsActive }
                    });
                    return new ResponseModel { Status = true, Message = "Template created successfully!" };
                }
                else
                {
                    var query = @"UPDATE agreement_template SET 
                                 Title = @Title, 
                                 AgreementTerms = @AgreementTerms, 
                                 CancellationTerms = @CancellationTerms, 
                                 IsActive = @IsActive,
                                 DOM = CURRENT_TIMESTAMP
                                 WHERE Id = @Id";
                    _db.ExecuteQuery(query, new Dictionary<string, object>
                    {
                        { "@Id", model.Id },
                        { "@Title", model.Title ?? "" },
                        { "@AgreementTerms", model.AgreementTerms ?? "" },
                        { "@CancellationTerms", model.CancellationTerms ?? "" },
                        { "@IsActive", model.IsActive }
                    });
                    return new ResponseModel { Status = true, Message = "Template updated successfully!" };
                }
            }
            catch (Exception ex)
            {
                return new ResponseModel { Status = false, Message = ex.Message };
            }
        }

        public ResponseModel DeleteTemplate(int id)
        {
            try
            {
                var query = "DELETE FROM agreement_template WHERE Id = @Id";
                _db.ExecuteQuery(query, new Dictionary<string, object> { { "@Id", id } });
                return new ResponseModel { Status = true, Message = "Template deleted successfully!" };
            }
            catch (Exception ex)
            {
                return new ResponseModel { Status = false, Message = ex.Message };
            }
        }

        private AgreementTemplateModel MapRow(DataRow row)
        {
            return new AgreementTemplateModel
            {
                Id = Convert.ToInt32(row["Id"]),
                Title = row["Title"]?.ToString(),
                AgreementTerms = row["AgreementTerms"]?.ToString(),
                CancellationTerms = row["CancellationTerms"]?.ToString(),
                IsActive = Convert.ToInt32(row["IsActive"]),
                DOC = row["DOC"] == DBNull.Value ? null : Convert.ToDateTime(row["DOC"]),
                DOM = row["DOM"] == DBNull.Value ? null : Convert.ToDateTime(row["DOM"])
            };
        }
    }
}
