using Real_Estate.Models;
using System.Data;

namespace Real_Estate.Classes
{
    public class ClsDastavej
    {
        private readonly MySQLDB _db;

        public ClsDastavej(string connectionString)
        {
            _db = new MySQLDB(connectionString);
        }

        public bool IsPaymentCompleted(int banakhatId)
        {
            var query = "SELECT COUNT(*) FROM banakhat_payment WHERE BanakhatId = @BanakhatId AND IsPaid = 0 AND IsDelete = 0";
            var pending = Convert.ToInt32(_db.ExecuteScalar(query, new Dictionary<string, object> { { "@BanakhatId", banakhatId } }));
            return pending == 0;
        }

        public void UpdateBookingStatus(int bookingId, DateTime? possessionDate)
        {
            var query = @"
                UPDATE customer_booking_order 
                SET IsDastavejDone = 1, 
                    DastavejDate = NOW(), 
                    PossessionDate = @PossessionDate,
                    DOM = NOW()
                WHERE Id = @Id";

            _db.ExecuteQuery(query, new Dictionary<string, object>
            {
                { "@Id", bookingId },
                { "@PossessionDate", possessionDate ?? (object)DBNull.Value }
            });
        }

        public ResponseModel AddDastavej(DastavejModel model)
        {
            try
            {
                // Validation: Payment completion check
                if (model.BanakhatId.HasValue && model.BanakhatId > 0)
                {
                    if (!IsPaymentCompleted(model.BanakhatId.Value))
                    {
                        return new ResponseModel { Status = false, Message = "Cannot proceed with Dastavej. Some Banakhat payments are still pending." };
                    }
                }

                // Check if Dastavej already exists
                var checkQuery = "SELECT Id FROM dastavej WHERE BookingId = @BookingId AND IsDelete = 0";
                var existingIdObj = _db.ExecuteScalar(checkQuery, new Dictionary<string, object> { { "@BookingId", model.BookingId } });
                int dastavejId = existingIdObj != null ? Convert.ToInt32(existingIdObj) : 0;

                if (dastavejId == 0)
                {
                    // INSERT
                    var insertQuery = @"
                        INSERT INTO dastavej (
                            BanakhatId, BookingId, FinalAmount, RegistrationDate, StampDuty, 
                            RegistrationCharges, PossessionDate, DocumentPath, RegistrationNumber, 
                            Remarks, DOC, DOM, IsDelete
                        ) VALUES (
                            @BanakhatId, @BookingId, @FinalAmount, @RegistrationDate, @StampDuty, 
                            @RegistrationCharges, @PossessionDate, @DocumentPath, @RegistrationNumber, 
                            @Remarks, NOW(), NOW(), 0
                        )";

                    dastavejId = (int)_db.ExecuteInsert(insertQuery, new Dictionary<string, object>
                    {
                        { "@BanakhatId", model.BanakhatId ?? (object)DBNull.Value },
                        { "@BookingId", model.BookingId ?? (object)DBNull.Value },
                        { "@FinalAmount", model.FinalAmount ?? (object)DBNull.Value },
                        { "@RegistrationDate", model.RegistrationDate ?? (object)DBNull.Value },
                        { "@StampDuty", model.StampDuty ?? (object)DBNull.Value },
                        { "@RegistrationCharges", model.RegistrationCharges ?? (object)DBNull.Value },
                        { "@PossessionDate", model.PossessionDate ?? (object)DBNull.Value },
                        { "@DocumentPath", model.DocumentPath ?? (object)DBNull.Value },
                        { "@RegistrationNumber", model.RegistrationNumber ?? (object)DBNull.Value },
                        { "@Remarks", model.Remarks ?? (object)DBNull.Value }
                    });
                }
                else
                {
                    // UPDATE
                    var updateQuery = @"
                        UPDATE dastavej SET
                            BanakhatId = @BanakhatId,
                            FinalAmount = @FinalAmount,
                            RegistrationDate = @RegistrationDate,
                            StampDuty = @StampDuty,
                            RegistrationCharges = @RegistrationCharges,
                            PossessionDate = @PossessionDate,
                            DocumentPath = @DocumentPath,
                            RegistrationNumber = @RegistrationNumber,
                            Remarks = @Remarks,
                            DOM = NOW()
                        WHERE Id = @Id";

                    _db.ExecuteQuery(updateQuery, new Dictionary<string, object>
                    {
                        { "@Id", dastavejId },
                        { "@BanakhatId", model.BanakhatId ?? (object)DBNull.Value },
                        { "@FinalAmount", model.FinalAmount ?? (object)DBNull.Value },
                        { "@RegistrationDate", model.RegistrationDate ?? (object)DBNull.Value },
                        { "@StampDuty", model.StampDuty ?? (object)DBNull.Value },
                        { "@RegistrationCharges", model.RegistrationCharges ?? (object)DBNull.Value },
                        { "@PossessionDate", model.PossessionDate ?? (object)DBNull.Value },
                        { "@DocumentPath", model.DocumentPath ?? (object)DBNull.Value },
                        { "@RegistrationNumber", model.RegistrationNumber ?? (object)DBNull.Value },
                        { "@Remarks", model.Remarks ?? (object)DBNull.Value }
                    });
                }

                if (dastavejId > 0)
                {
                    // Update booking status
                    UpdateBookingStatus(model.BookingId ?? 0, model.PossessionDate);
                    return new ResponseModel { Status = true, Message = "Dastavej details saved successfully.", Data = dastavejId };
                }

                return new ResponseModel { Status = false, Message = "Failed to save Dastavej details." };
            }
            catch (Exception ex)
            {
                return new ResponseModel { Status = false, Message = "Error: " + ex.Message };
            }
        }

        public DastavejModel? GetDastavejByBookingId(int bookingId)
        {
            var query = @"
                SELECT * FROM dastavej 
                WHERE BookingId = @BookingId AND IsDelete = 0";

            var dt = _db.GetData(query, new Dictionary<string, object> { { "@BookingId", bookingId } });
            if (dt.Rows.Count > 0)
            {
                var row = dt.Rows[0];
                return new DastavejModel
                {
                    Id = Convert.ToInt32(row["Id"]),
                    BanakhatId = row["BanakhatId"] != DBNull.Value ? Convert.ToInt32(row["BanakhatId"]) : null,
                    BookingId = Convert.ToInt32(row["BookingId"]),
                    FinalAmount = row["FinalAmount"] != DBNull.Value ? Convert.ToDecimal(row["FinalAmount"]) : null,
                    RegistrationDate = row["RegistrationDate"] != DBNull.Value ? Convert.ToDateTime(row["RegistrationDate"]) : null,
                    StampDuty = row["StampDuty"] != DBNull.Value ? Convert.ToDecimal(row["StampDuty"]) : null,
                    RegistrationCharges = row["RegistrationCharges"] != DBNull.Value ? Convert.ToDecimal(row["RegistrationCharges"]) : null,
                    PossessionDate = row["PossessionDate"] != DBNull.Value ? Convert.ToDateTime(row["PossessionDate"]) : null,
                    DocumentPath = row["DocumentPath"]?.ToString(),
                    RegistrationNumber = row["RegistrationNumber"]?.ToString(),
                    Remarks = row["Remarks"]?.ToString(),
                    DOC = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                    DOM = row["DOM"] != DBNull.Value ? Convert.ToDateTime(row["DOM"]) : null,
                    IsDelete = Convert.ToInt32(row["IsDelete"]) == 1
                };
            }
            return null;
        }
    }
}
