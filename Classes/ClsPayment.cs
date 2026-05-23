using Real_Estate.Models;
using System.Data;

namespace Real_Estate.Classes
{
    /// <summary>
    /// Handles Token Payments and Booking Order operations.
    /// When a token is received for a lead, it:
    ///   1. Creates a record in customer_booking_order (lead → order)
    ///   2. Logs the token payment in payment_master
    ///   3. Updates the house status to "Booked"
    /// </summary>
    public class ClsPayment
    {
        private readonly MySQLDB _db;

        public ClsPayment(string connectionString)
        {
            _db = new MySQLDB(connectionString);
        }

        // ─────────────────────────────────────────────────────────
        //  TOKEN ADD — converts a lead into a booking order
        // ─────────────────────────────────────────────────────────

        /// <summary>
        /// Records a token payment and creates a booking order for a lead.
        /// Steps:
        ///  1. Insert into customer_booking_order
        ///  2. Insert into payment_master
        ///  3. Update house_master status to "Booked" (StatusId resolved from name)
        /// </summary>
        public ResponseModel AddToken(TokenAddViewModel model, int companyId, int projectId)
        {
            try
            {
                // Step 1: Insert booking order
                var bookingQuery = @"
                    INSERT INTO customer_booking_order
                        (LeadId, CompanyId, ProjectId, HouseId, BookingDate, TokenAmount, DiscountAmount, FinalPrice, IsDelete, DOC, DOM)
                    VALUES
                        (@LeadId, @CompanyId, @ProjectId, @HouseId, @BookingDate, @TokenAmount, @DiscountAmount, @FinalPrice, 0, NOW(), NOW())";

                var bookingParams = new Dictionary<string, object>
                {
                    { "@LeadId",         model.LeadId },
                    { "@CompanyId",      companyId },
                    { "@ProjectId",      projectId },
                    { "@HouseId",        model.HouseId },
                    { "@BookingDate",    model.BookingDate },
                    { "@TokenAmount",    model.TokenAmount },
                    { "@DiscountAmount", model.DiscountAmount },
                    { "@FinalPrice",     model.FinalPrice }
                };

                long bookingId = _db.ExecuteInsert(bookingQuery, bookingParams);
                if (bookingId <= 0)
                    return new ResponseModel { Status = false, Message = "Failed to create booking order." };

                // Step 2: Insert token payment
                var paymentQuery = @"
                    INSERT INTO payment_master
                        (BookingId, PaymentModeId, Amount, Remark, BankName, ChequeNumber, UpiId, IsDelete, DOC, DOM)
                    VALUES
                        (@BookingId, @PaymentModeId, @Amount, @Remark, @BankName, @ChequeNumber, @UpiId, 0, NOW(), NOW())";

                var paymentParams = new Dictionary<string, object>
                {
                    { "@BookingId",      bookingId },
                    { "@PaymentModeId",  model.PaymentModeId },
                    { "@Amount",         model.TokenAmount },
                    { "@Remark",         model.PaymentRemark ?? "" },
                    { "@BankName",       model.BankName ?? "" },
                    { "@ChequeNumber",   model.ChequeNumber ?? "" },
                    { "@UpiId",          model.UpiId ?? "" }
                };

                long paymentId = _db.ExecuteInsert(paymentQuery, paymentParams);

                // Step 3: Update house status to "Booked"
                var statusQuery = "SELECT Id FROM house_status_master WHERE LOWER(StatusName) LIKE '%book%' LIMIT 1";
                var statusDt = _db.GetData(statusQuery);
                if (statusDt.Rows.Count > 0)
                {
                    int bookedStatusId = Convert.ToInt32(statusDt.Rows[0]["Id"]);
                    var houseUpdateQuery = "UPDATE house_master SET StatusId = @StatusId, DOM = NOW() WHERE Id = @HouseId";
                    _db.ExecuteQuery(houseUpdateQuery, new Dictionary<string, object>
                    {
                        { "@StatusId", bookedStatusId },
                        { "@HouseId",  model.HouseId }
                    });
                }

                // Step 4: Update lead status to "Convert Order" (ID 10)
                var leadUpdateQuery = "UPDATE lead_master SET StatusId = 10, DOM = NOW() WHERE Id = @LeadId";
                _db.ExecuteQuery(leadUpdateQuery, new Dictionary<string, object> { { "@LeadId", model.LeadId } });

                return new ResponseModel
                {
                    Status  = true,
                    Message = "Token received successfully! Lead converted to Booking Order.",
                    Data    = paymentId
                };
            }
            catch (Exception ex)
            {
                return new ResponseModel { Status = false, Message = "Error: " + ex.Message };
            }
        }

        /// <summary>
        /// Get booking order by ID
        /// </summary>
        public BookingOrderModel? GetBookingById(int id)
        {
            var query = @"
                SELECT b.*, l.Name AS LeadName, l.Mobile AS LeadMobile,
                       h.HouseName, h.HouseNumber, p.ProjectName,
                       (SELECT IFNULL(SUM(CASE WHEN Amount = 0 AND (Remark LIKE '%token%' OR Remark = '') THEN b.TokenAmount ELSE Amount END), b.TokenAmount) FROM payment_master WHERE BookingId = b.Id AND IsDelete = 0) AS TotalPaidAmount
                FROM customer_booking_order b
                INNER JOIN lead_master l ON l.Id = b.LeadId
                INNER JOIN house_master h ON h.Id = b.HouseId
                INNER JOIN project_master p ON p.Id = b.ProjectId
                WHERE b.Id = @Id AND b.IsDelete = 0";

            var dt = _db.GetData(query, new Dictionary<string, object> { { "@Id", id } });
            if (dt.Rows.Count == 0) return null;

            var row = dt.Rows[0];
            return MapBookingRow(row);
        }

        /// <summary>
        /// Get all booking orders for a project
        /// </summary>
        public List<BookingOrderModel> GetAllBookings(int companyId, int projectId)
        {
            var query = @"
                SELECT b.*, l.Name AS LeadName, l.Mobile AS LeadMobile,
                       h.HouseName, h.HouseNumber, p.ProjectName,
                       (SELECT IFNULL(SUM(CASE WHEN Amount = 0 AND (Remark LIKE '%token%' OR Remark = '') THEN b.TokenAmount ELSE Amount END), b.TokenAmount) FROM payment_master WHERE BookingId = b.Id AND IsDelete = 0) AS TotalPaidAmount
                FROM customer_booking_order b
                INNER JOIN lead_master l ON l.Id = b.LeadId
                INNER JOIN house_master h ON h.Id = b.HouseId
                INNER JOIN project_master p ON p.Id = b.ProjectId
                WHERE b.CompanyId = @CompanyId AND b.ProjectId = @ProjectId AND b.IsDelete = 0
                ORDER BY b.DOC DESC";

            var dt = _db.GetData(query, new Dictionary<string, object>
            {
                { "@CompanyId", companyId },
                { "@ProjectId", projectId }
            });

            return dt.AsEnumerable().Select(r => MapBookingRow(r)).ToList();
        }

        /// <summary>
        /// Get a single payment by ID
        /// </summary>
        public PaymentModel? GetPaymentById(int id)
        {
            var query = @"
                SELECT p.*, pm.ModeName
                FROM payment_master p
                LEFT JOIN payment_mode_master pm ON pm.Id = p.PaymentModeId
                WHERE p.Id = @Id AND p.IsDelete = 0
                LIMIT 1";

            var dt = _db.GetData(query, new Dictionary<string, object> { { "@Id", id } });
            if (dt.Rows.Count == 0) return null;

            var row = dt.Rows[0];
            return new PaymentModel
            {
                Id            = Convert.ToInt32(row["Id"]),
                BookingId     = Convert.ToInt32(row["BookingId"]),
                PaymentModeId = Convert.ToInt32(row["PaymentModeId"]),
                Remark        = row["Remark"] != DBNull.Value ? row["Remark"].ToString() : null,
                Amount        = row["Amount"] != DBNull.Value ? Convert.ToDecimal(row["Amount"]) : 0,
                DOC           = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                BankName      = row["BankName"] != DBNull.Value ? row["BankName"].ToString() : null,
                ChequeNumber  = row["ChequeNumber"] != DBNull.Value ? row["ChequeNumber"].ToString() : null,
                UpiId         = row["UpiId"] != DBNull.Value ? row["UpiId"].ToString() : null,
                ModeName      = row["ModeName"] != DBNull.Value ? row["ModeName"].ToString() : null
            };
        }

        /// <summary>
        /// Get all payments for a booking order
        /// </summary>
        public List<PaymentModel> GetPaymentsByBookingId(int bookingId)
        {
            var query = @"
                SELECT p.*, pm.ModeName
                FROM payment_master p
                LEFT JOIN payment_mode_master pm ON pm.Id = p.PaymentModeId
                WHERE p.BookingId = @BookingId AND p.IsDelete = 0
                ORDER BY p.DOC DESC";

            var dt = _db.GetData(query, new Dictionary<string, object> { { "@BookingId", bookingId } });
            var list = new List<PaymentModel>();

            foreach (DataRow row in dt.Rows)
            {
                list.Add(new PaymentModel
                {
                    Id            = Convert.ToInt32(row["Id"]),
                    BookingId     = Convert.ToInt32(row["BookingId"]),
                    PaymentModeId = Convert.ToInt32(row["PaymentModeId"]),
                    Remark        = row["Remark"] != DBNull.Value ? row["Remark"].ToString() : null,
                    Amount        = row["Amount"] != DBNull.Value ? Convert.ToDecimal(row["Amount"]) : 0,
                    DOC           = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                    BankName      = row["BankName"] != DBNull.Value ? row["BankName"].ToString() : null,
                    ChequeNumber  = row["ChequeNumber"] != DBNull.Value ? row["ChequeNumber"].ToString() : null,
                    UpiId         = row["UpiId"] != DBNull.Value ? row["UpiId"].ToString() : null,
                    IsDelete      = row["IsDelete"] != DBNull.Value && Convert.ToInt32(row["IsDelete"]) == 1,
                    //DOC           = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                    DOM           = row["DOM"] != DBNull.Value ? Convert.ToDateTime(row["DOM"]) : null,
                    ModeName      = row["ModeName"] != DBNull.Value ? row["ModeName"].ToString() : null
                });
            }
            return list;
        }

        /// <summary>
        /// Add an additional payment to an existing booking order.
        /// If BanakhatPaymentId is provided, also marks the banakhat_payment as paid.
        /// </summary>
        public ResponseModel AddPayment(PaymentModel model)
        {
            try
            {
                var query = @"
                    INSERT INTO payment_master
                        (BookingId, PaymentModeId, BanakhatPaymentId, Amount, Remark, BankName, ChequeNumber, UpiId, IsDelete, DOC, DOM, AddedBy)
                    VALUES
                        (@BookingId, @PaymentModeId, @BanakhatPaymentId, @Amount, @Remark, @BankName, @ChequeNumber, @UpiId, 0, NOW(), NOW(), @AddedBy)";

                long paymentId = _db.ExecuteInsert(query, new Dictionary<string, object>
                {
                    { "@BookingId",         model.BookingId },
                    { "@PaymentModeId",     model.PaymentModeId },
                    { "@BanakhatPaymentId", (object?)model.BanakhatPaymentId ?? DBNull.Value },
                    { "@Amount",            model.Amount },
                    { "@Remark",            model.Remark ?? "" },
                    { "@BankName",          model.BankName ?? "" },
                    { "@ChequeNumber",      model.ChequeNumber ?? "" },
                    { "@UpiId",             model.UpiId ?? "" },
                    { "@AddedBy",           (object?)model.AddedBy ?? DBNull.Value }
                });

                // If this is a banakhat payment, mark it as paid and update status
                if (model.BanakhatPaymentId.HasValue && model.BanakhatPaymentId.Value > 0)
                {
                    _db.ExecuteQuery(
                        "UPDATE banakhat_payment SET IsPaid = 1, PaymentStatusId = 2, PaidDate = NOW(), DOM = NOW() WHERE Id = @Id",
                        new Dictionary<string, object> { { "@Id", model.BanakhatPaymentId.Value } }
                    );
                }

                return new ResponseModel { Status = true, Message = "Payment recorded successfully.", Data = paymentId };
            }
            catch (Exception ex)
            {
                return new ResponseModel { Status = false, Message = "Error: " + ex.Message };
            }
        }

        // ─── Private helper ───────────────────────────────────────

        private static BookingOrderModel MapBookingRow(DataRow row)
        {
            return new BookingOrderModel
            {
                Id               = Convert.ToInt32(row["Id"]),
                LeadId           = Convert.ToInt32(row["LeadId"]),
                CompanyId        = Convert.ToInt32(row["CompanyId"]),
                ProjectId        = Convert.ToInt32(row["ProjectId"]),
                HouseId          = Convert.ToInt32(row["HouseId"]),
                BookingDate      = row["BookingDate"] != DBNull.Value ? Convert.ToDateTime(row["BookingDate"]) : null,
                TokenAmount      = row["TokenAmount"] != DBNull.Value ? Convert.ToDecimal(row["TokenAmount"]) : 0,
                DiscountAmount   = row["DiscountAmount"] != DBNull.Value ? Convert.ToDecimal(row["DiscountAmount"]) : 0,
                FinalPrice       = row["FinalPrice"] != DBNull.Value ? Convert.ToDecimal(row["FinalPrice"]) : 0,
                IsDelete         = row["IsDelete"] != DBNull.Value && Convert.ToInt32(row["IsDelete"]) == 1,
                DOC              = row["DOC"] != DBNull.Value ? Convert.ToDateTime(row["DOC"]) : null,
                DOM              = row["DOM"] != DBNull.Value ? Convert.ToDateTime(row["DOM"]) : null,
                IsBanakhatDone   = row["IsBanakhatDone"] != DBNull.Value && Convert.ToInt32(row["IsBanakhatDone"]) == 1,
                IsDastavejDone   = row["IsDastavejDone"] != DBNull.Value && Convert.ToInt32(row["IsDastavejDone"]) == 1,
                IsPossessionDone = row["IsPossessionDone"] != DBNull.Value && Convert.ToInt32(row["IsPossessionDone"]) == 1,
                TotalPaidAmount  = row["TotalPaidAmount"]  != DBNull.Value ? Convert.ToDecimal(row["TotalPaidAmount"]) : 0,
                LeadName         = row["LeadName"]         != DBNull.Value ? row["LeadName"].ToString() : null,
                LeadMobile       = row["LeadMobile"] != DBNull.Value ? row["LeadMobile"].ToString() : null,
                HouseName        = row["HouseName"] != DBNull.Value ? row["HouseName"].ToString() : null,
                HouseNumber      = row["HouseNumber"] != DBNull.Value ? row["HouseNumber"].ToString() : null,
                ProjectName      = row["ProjectName"] != DBNull.Value ? row["ProjectName"].ToString() : null
            };
        }
    }
}
