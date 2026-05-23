using Real_Estate.Models;
using System.Data;

namespace Real_Estate.Classes
{
    public class ClsBanakhat
    {
        private readonly MySQLDB _db;

        public ClsBanakhat(string connectionString)
        {
            _db = new MySQLDB(connectionString);
        }

        public ResponseModel AddBanakhat(BanakhatModel model)
        {
            try
            {
                // 1. Check if Banakhat already exists for this booking
                var checkQuery = "SELECT Id FROM banakhat WHERE BookingId = @BookingId AND IsDelete = 0";
                var existingIdObj = _db.ExecuteScalar(checkQuery, new Dictionary<string, object> { { "@BookingId", model.BookingId } });
                int banakhatId = existingIdObj != null ? Convert.ToInt32(existingIdObj) : 0;

                if (banakhatId == 0)
                {
                    // INSERT new record
                    var gui = Guid.NewGuid().ToString();
                    var insertQuery = @"
                        INSERT INTO banakhat (GUI, BookingId, templatedId, RegistrationDate, PossessionDetails, PossessionDate, DOC, DOM, IsDelete)
                        VALUES (@GUI, @BookingId, @templatedId, @RegistrationDate, @PossessionDetails, @PossessionDate, NOW(), NOW(), 0)";

                    banakhatId = (int)_db.ExecuteInsert(insertQuery, new Dictionary<string, object>
                    {
                        { "@GUI", gui },
                        { "@BookingId", model.BookingId },
                        { "@templatedId", model.TemplatedId ?? (object)DBNull.Value },
                        { "@RegistrationDate", model.RegistrationDate ?? (object)DBNull.Value },
                        { "@PossessionDetails", model.PossessionDetails ?? (object)DBNull.Value },
                        { "@PossessionDate", model.PossessionDate ?? (object)DBNull.Value }
                    });
                }
                else
                {
                    // UPDATE existing record
                    var updateQuery = @"
                        UPDATE banakhat SET
                            templatedId = @templatedId,
                            RegistrationDate = @RegistrationDate,
                            PossessionDetails = @PossessionDetails,
                            PossessionDate = @PossessionDate,
                            DOM = NOW()
                        WHERE Id = @Id";

                    _db.ExecuteQuery(updateQuery, new Dictionary<string, object>
                    {
                        { "@Id", banakhatId },
                        { "@templatedId", model.TemplatedId ?? (object)DBNull.Value },
                        { "@RegistrationDate", model.RegistrationDate ?? (object)DBNull.Value },
                        { "@PossessionDetails", model.PossessionDetails ?? (object)DBNull.Value },
                        { "@PossessionDate", model.PossessionDate ?? (object)DBNull.Value }
                    });
                }

                if (banakhatId > 0)
                {
                    // 2. Update customer_booking_order progress
                    var bookingUpdateQuery = @"
                        UPDATE customer_booking_order 
                        SET IsBanakhatDone = 1, 
                            BanakhatDate = @Date, 
                            DOM = NOW() 
                        WHERE Id = @BookingId";

                    _db.ExecuteQuery(bookingUpdateQuery, new Dictionary<string, object>
                    {
                        { "@Date", model.RegistrationDate ?? (object)DateTime.Now },
                        { "@BookingId", model.BookingId }
                    });

                    // 3. Sync Payments (Delete existing and re-insert for simplicity)
                    _db.ExecuteQuery("DELETE FROM banakhat_payment WHERE BanakhatId = @BanakhatId", new Dictionary<string, object> { { "@BanakhatId", banakhatId } });

                    if (model.Payments != null && model.Payments.Count > 0)
                    {
                        foreach (var payment in model.Payments)
                        {
                            var payQuery = @"
                                INSERT INTO banakhat_payment (BanakhatId, Amount, DueDays, DueDate, Description, IsPaid, PaidDate, PaymentStatusId, DOC, DOM, IsDelete)
                                VALUES (@BanakhatId, @Amount, @DueDays, @DueDate, @Description, @IsPaid, @PaidDate, @PaymentStatusId, NOW(), NOW(), 0)";

                            _db.ExecuteQuery(payQuery, new Dictionary<string, object>
                            {
                                { "@BanakhatId", banakhatId },
                                { "@Amount", payment.Amount },
                                { "@DueDays", payment.DueDays },
                                { "@DueDate", payment.DueDate ?? (object)DBNull.Value },
                                { "@Description", payment.Description ?? (object)DBNull.Value },
                                { "@IsPaid", payment.IsPaid },
                                { "@PaidDate", payment.PaidDate ?? (object)DBNull.Value },
                                { "@PaymentStatusId", payment.PaymentStatusId ?? 1 } // Default to 1 (Pending)
                            });
                        }
                    }

                    return new ResponseModel { Status = true, Message = "Banakhat saved successfully.", Data = banakhatId };
                }

                return new ResponseModel { Status = false, Message = "Failed to save Banakhat details." };
            }
            catch (Exception ex)
            {
                return new ResponseModel { Status = false, Message = "Error: " + ex.Message };
            }
        }

        public ResponseModel DeleteBanakhat(int id)
        {
            try
            {
                var bookingIdObj = _db.ExecuteScalar(
                    "SELECT BookingId FROM banakhat WHERE Id = @Id",
                    new Dictionary<string, object> { { "@Id", id } });
                int bookingId = bookingIdObj != null ? Convert.ToInt32(bookingIdObj) : 0;

                _db.ExecuteQuery(
                    "UPDATE banakhat SET IsDelete = 1, DOM = NOW() WHERE Id = @Id",
                    new Dictionary<string, object> { { "@Id", id } });

                if (bookingId > 0)
                {
                    _db.ExecuteQuery(
                        "UPDATE customer_booking_order SET IsBanakhatDone = 0, BanakhatDate = NULL, DOM = NOW() WHERE Id = @BookingId",
                        new Dictionary<string, object> { { "@BookingId", bookingId } });
                }

                return new ResponseModel { Status = true, Message = "Banakhat deleted successfully." };
            }
            catch (Exception ex)
            {
                return new ResponseModel { Status = false, Message = "Error: " + ex.Message };
            }
        }

        public BanakhatModel? GetBanakhatByGUI(string gui)
        {
            var query = @"
                SELECT b.*, bo.TokenAmount, l.Name as LeadName, h.HouseNumber, p.ProjectName
                FROM banakhat b
                JOIN customer_booking_order bo ON bo.Id = b.BookingId
                JOIN lead_master l ON l.Id = bo.LeadId
                JOIN house_master h ON h.Id = bo.HouseId
                JOIN project_master p ON p.Id = bo.ProjectId
                WHERE b.GUI = @GUI AND b.IsDelete = 0";

            var dt = _db.GetData(query, new Dictionary<string, object> { { "@GUI", gui } });
            if (dt.Rows.Count > 0)
            {
                var row = dt.Rows[0];
                var model = new BanakhatModel
                {
                    Id = Convert.ToInt32(row["Id"]),
                    GUI = row["GUI"] != DBNull.Value ? row["GUI"].ToString() : null,
                    BookingId = Convert.ToInt32(row["BookingId"]),
                    TemplatedId = row["templatedId"] != DBNull.Value ? Convert.ToInt32(row["templatedId"]) : null,
                    RegistrationDate = row["RegistrationDate"] != DBNull.Value ? Convert.ToDateTime(row["RegistrationDate"]) : null,
                    PossessionDetails = row["PossessionDetails"]?.ToString(),
                    PossessionDate = row["PossessionDate"] != DBNull.Value ? Convert.ToDateTime(row["PossessionDate"]) : null,
                    DOC = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                    DOM = row["DOM"] != DBNull.Value ? Convert.ToDateTime(row["DOM"]) : null,
                    IsDelete = Convert.ToInt32(row["IsDelete"]) == 1,
                    TokenAmount = row["TokenAmount"] != DBNull.Value ? Convert.ToDecimal(row["TokenAmount"]) : 0,
                    LeadName = row["LeadName"]?.ToString(),
                    HouseNumber = row["HouseNumber"]?.ToString(),
                    ProjectName = row["ProjectName"]?.ToString()
                };

                // Get payments
                var payQuery = @"
                    SELECT bp.*, ps.StatusName 
                    FROM banakhat_payment bp
                    LEFT JOIN payment_status_master ps ON bp.PaymentStatusId = ps.Id
                    WHERE bp.BanakhatId = @BanakhatId AND bp.IsDelete = 0";
                var dtPay = _db.GetData(payQuery, new Dictionary<string, object> { { "@BanakhatId", model.Id } });
                foreach (DataRow payRow in dtPay.Rows)
                {
                    model.Payments.Add(new BanakhatPaymentModel
                    {
                        Id = Convert.ToInt32(payRow["Id"]),
                        BanakhatId = Convert.ToInt32(payRow["BanakhatId"]),
                        Amount = Convert.ToDecimal(payRow["Amount"]),
                        DueDays = Convert.ToInt32(payRow["DueDays"]),
                        DueDate = payRow["DueDate"] != DBNull.Value ? Convert.ToDateTime(payRow["DueDate"]) : null,
                        Description = payRow["Description"]?.ToString(),
                        IsPaid = Convert.ToInt32(payRow["IsPaid"]),
                        PaidDate = payRow["PaidDate"] != DBNull.Value ? Convert.ToDateTime(payRow["PaidDate"]) : null,
                        PaymentStatusId = payRow["PaymentStatusId"] != DBNull.Value ? Convert.ToInt32(payRow["PaymentStatusId"]) : (int?)null,
                        StatusName = payRow["StatusName"]?.ToString() ?? "Pending",
                        DOC = payRow["DOC"] != DBNull.Value ? Convert.ToDateTime(payRow["DOC"]) : null,
                        DOM = payRow["DOM"] != DBNull.Value ? Convert.ToDateTime(payRow["DOM"]) : null,
                    });
                }
                return model;
            }
            return null;
        }

        /// <summary>
        /// Returns all banakhat payment schedules across all bookings for the given project,
        /// joined with lead, house, and project info.
        /// </summary>
        public List<BanakhatPaymentScheduleItem> GetAllBanakhatPaymentSchedules(int companyId, int projectId)
        {
            var query = @"
                SELECT bp.*,
                       ps.StatusName,
                       b.BookingId AS BookingIdRaw,
                       l.Name AS LeadName,
                       l.Mobile AS LeadMobile,
                       h.HouseNumber,
                       p.ProjectName,
                       pm.Id AS PaymentMasterId
                FROM banakhat_payment bp
                INNER JOIN banakhat b ON b.Id = bp.BanakhatId AND b.IsDelete = 0
                INNER JOIN customer_booking_order cbo ON cbo.Id = b.BookingId AND cbo.IsDelete = 0
                INNER JOIN lead_master l ON l.Id = cbo.LeadId
                INNER JOIN house_master h ON h.Id = cbo.HouseId
                INNER JOIN project_master p ON p.Id = cbo.ProjectId
                LEFT JOIN payment_status_master ps ON ps.Id = bp.PaymentStatusId
                LEFT JOIN payment_master pm ON pm.BanakhatPaymentId = bp.Id AND pm.IsDelete = 0
                WHERE cbo.CompanyId = @CompanyId
                  AND cbo.ProjectId = @ProjectId
                  AND bp.IsDelete = 0
                ORDER BY bp.DueDate ASC";

            var dt = _db.GetData(query, new Dictionary<string, object>
            {
                { "@CompanyId", companyId },
                { "@ProjectId", projectId }
            });

            var list = new List<BanakhatPaymentScheduleItem>();
            foreach (DataRow row in dt.Rows)
            {
                list.Add(new BanakhatPaymentScheduleItem
                {
                    Id = Convert.ToInt32(row["Id"]),
                    BanakhatId = Convert.ToInt32(row["BanakhatId"]),
                    BookingId = row["BookingIdRaw"] != DBNull.Value ? Convert.ToInt32(row["BookingIdRaw"]) : 0,
                    Amount = row["Amount"] != DBNull.Value ? Convert.ToDecimal(row["Amount"]) : 0,
                    DueDays = row["DueDays"] != DBNull.Value ? Convert.ToInt32(row["DueDays"]) : 0,
                    DueDate = row["DueDate"] != DBNull.Value ? Convert.ToDateTime(row["DueDate"]) : null,
                    Description = row["Description"]?.ToString(),
                    IsPaid = row["IsPaid"] != DBNull.Value ? Convert.ToInt32(row["IsPaid"]) : 0,
                    PaidDate = row["PaidDate"] != DBNull.Value ? Convert.ToDateTime(row["PaidDate"]) : null,
                    StatusName = row["StatusName"]?.ToString() ?? "Pending",
                    PaymentMasterId = row["PaymentMasterId"] != DBNull.Value ? Convert.ToInt32(row["PaymentMasterId"]) : (int?)null,
                    DOC = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                    LeadName = row["LeadName"]?.ToString(),
                    LeadMobile = row["LeadMobile"]?.ToString(),
                    HouseNumber = row["HouseNumber"]?.ToString(),
                    ProjectName = row["ProjectName"]?.ToString()
                });
            }
            return list;
        }

        /// <summary>
        /// Add a single banakhat payment schedule entry for a booking.
        /// If no banakhat record exists for the booking, one is created automatically.
        /// </summary>
        public ResponseModel AddSingleBanakhatPayment(int bookingId, decimal amount, int dueDays, DateTime? dueDate, string? description)
        {
            try
            {
                // 1. Find or create banakhat for this booking
                var checkQuery = "SELECT Id FROM banakhat WHERE BookingId = @BookingId AND IsDelete = 0";
                var existingIdObj = _db.ExecuteScalar(checkQuery, new Dictionary<string, object> { { "@BookingId", bookingId } });
                int banakhatId = existingIdObj != null ? Convert.ToInt32(existingIdObj) : 0;

                if (banakhatId == 0)
                {
                    var gui = Guid.NewGuid().ToString();
                    var insertQuery = @"
                        INSERT INTO banakhat (GUI, BookingId, templatedId, RegistrationDate, PossessionDetails, PossessionDate, DOC, DOM, IsDelete)
                        VALUES (@GUI, @BookingId, NULL, NULL, NULL, NULL, NOW(), NOW(), 0)";

                    banakhatId = (int)_db.ExecuteInsert(insertQuery, new Dictionary<string, object>
                    {
                        { "@GUI", gui },
                        { "@BookingId", bookingId }
                    });

                    // Mark booking as banakhat done
                    _db.ExecuteQuery(
                        "UPDATE customer_booking_order SET IsBanakhatDone = 1, BanakhatDate = NOW(), DOM = NOW() WHERE Id = @BookingId",
                        new Dictionary<string, object> { { "@BookingId", bookingId } }
                    );
                }

                if (banakhatId == 0)
                    return new ResponseModel { Status = false, Message = "Failed to create banakhat record." };

                // 2. Insert banakhat_payment
                var payQuery = @"
                    INSERT INTO banakhat_payment (BanakhatId, Amount, DueDays, DueDate, Description, IsPaid, PaidDate, PaymentStatusId, DOC, DOM, IsDelete)
                    VALUES (@BanakhatId, @Amount, @DueDays, @DueDate, @Description, 0, NULL, 1, NOW(), NOW(), 0)";

                long paymentId = _db.ExecuteInsert(payQuery, new Dictionary<string, object>
                {
                    { "@BanakhatId", banakhatId },
                    { "@Amount", amount },
                    { "@DueDays", dueDays },
                    { "@DueDate", dueDate ?? (object)DBNull.Value },
                    { "@Description", description ?? (object)DBNull.Value }
                });

                return new ResponseModel { Status = true, Message = "Banakhat payment schedule added successfully.", Data = paymentId };
            }
            catch (Exception ex)
            {
                return new ResponseModel { Status = false, Message = "Error: " + ex.Message };
            }
        }

        public BanakhatModel? GetBanakhatByBookingId(int bookingId)
        {
            var query = @"
                SELECT b.*, bo.TokenAmount, l.Name as LeadName, h.HouseNumber, p.ProjectName
                FROM banakhat b
                JOIN customer_booking_order bo ON bo.Id = b.BookingId
                JOIN lead_master l ON l.Id = bo.LeadId
                JOIN house_master h ON h.Id = bo.HouseId
                JOIN project_master p ON p.Id = bo.ProjectId
                WHERE b.BookingId = @BookingId AND b.IsDelete = 0";

            var dt = _db.GetData(query, new Dictionary<string, object> { { "@BookingId", bookingId } });
            if (dt.Rows.Count > 0)
            {
                var row = dt.Rows[0];
                var model = new BanakhatModel
                {
                    Id = Convert.ToInt32(row["Id"]),
                    GUI = row["GUI"] != DBNull.Value ? row["GUI"].ToString() : null,
                    BookingId = Convert.ToInt32(row["BookingId"]),
                    TemplatedId = row["templatedId"] != DBNull.Value ? Convert.ToInt32(row["templatedId"]) : null,
                    RegistrationDate = row["RegistrationDate"] != DBNull.Value ? Convert.ToDateTime(row["RegistrationDate"]) : null,
                    PossessionDetails = row["PossessionDetails"]?.ToString(),
                    PossessionDate = row["PossessionDate"] != DBNull.Value ? Convert.ToDateTime(row["PossessionDate"]) : null,
                    DOC = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                    DOM = row["DOM"] != DBNull.Value ? Convert.ToDateTime(row["DOM"]) : null,
                    IsDelete = Convert.ToInt32(row["IsDelete"]) == 1,
                    TokenAmount = row["TokenAmount"] != DBNull.Value ? Convert.ToDecimal(row["TokenAmount"]) : 0,
                    LeadName = row["LeadName"]?.ToString(),
                    HouseNumber = row["HouseNumber"]?.ToString(),
                    ProjectName = row["ProjectName"]?.ToString()
                };

                // Get payments with linked payment_master Id for receipts
                var payQuery = @"
                    SELECT bp.*, ps.StatusName, pm.Id AS PaymentMasterId
                    FROM banakhat_payment bp
                    LEFT JOIN payment_status_master ps ON bp.PaymentStatusId = ps.Id
                    LEFT JOIN payment_master pm ON pm.BanakhatPaymentId = bp.Id AND pm.IsDelete = 0
                    WHERE bp.BanakhatId = @BanakhatId AND bp.IsDelete = 0";
                var dtPay = _db.GetData(payQuery, new Dictionary<string, object> { { "@BanakhatId", model.Id } });
                foreach (DataRow payRow in dtPay.Rows)
                {
                    model.Payments.Add(new BanakhatPaymentModel
                    {
                        Id = Convert.ToInt32(payRow["Id"]),
                        BanakhatId = Convert.ToInt32(payRow["BanakhatId"]),
                        Amount = Convert.ToDecimal(payRow["Amount"]),
                        DueDays = Convert.ToInt32(payRow["DueDays"]),
                        DueDate = payRow["DueDate"] != DBNull.Value ? Convert.ToDateTime(payRow["DueDate"]) : null,
                        Description = payRow["Description"]?.ToString(),
                        IsPaid = Convert.ToInt32(payRow["IsPaid"]),
                        PaidDate = payRow["PaidDate"] != DBNull.Value ? Convert.ToDateTime(payRow["PaidDate"]) : null,
                        PaymentStatusId = payRow["PaymentStatusId"] != DBNull.Value ? Convert.ToInt32(payRow["PaymentStatusId"]) : (int?)null,
                        PaymentMasterId = payRow["PaymentMasterId"] != DBNull.Value ? Convert.ToInt32(payRow["PaymentMasterId"]) : (int?)null,
                        StatusName = payRow["StatusName"]?.ToString() ?? "Pending",
                        DOC = payRow["DOC"] != DBNull.Value ? Convert.ToDateTime(payRow["DOC"]) : null,
                        DOM = payRow["DOM"] != DBNull.Value ? Convert.ToDateTime(payRow["DOM"]) : null,
                        IsDelete = Convert.ToInt32(payRow["IsDelete"]) == 1
                    });
                }

                return model;
            }

            return null;
        }
    }
}
