using Real_Estate.Models;
using System.Data;

namespace Real_Estate.Classes
{
    /// <summary>
    /// Data-access layer for customer_booking_order.
    /// Responsible for all booking order operations:
    ///   - List / detail fetch
    ///   - Milestone updates (Banakhat, Dastavej, Possession)
    ///   - Soft delete
    /// Payment recording lives in ClsPayment to keep concerns separated.
    /// </summary>
    public class ClsBookingOrder
    {
        private readonly MySQLDB _db;

        public ClsBookingOrder(string connectionString)
        {
            _db = new MySQLDB(connectionString);
        }

        // ─────────────────────────────────────────────────────────
        //  READ
        // ─────────────────────────────────────────────────────────

        /// <summary>
        /// Returns all non-deleted booking orders for the given project,
        /// joined with lead, house, and project info.
        /// </summary>
        public List<BookingOrderModel> GetAllBookings(int companyId, int projectId)
        {
            var query = @"
                SELECT b.*,
                       l.Name      AS LeadName,
                       l.Mobile    AS LeadMobile,
                       h.HouseName,
                       h.HouseNumber,
                       p.ProjectName,
                       (SELECT IFNULL(SUM(CASE WHEN Amount = 0 AND (Remark LIKE '%token%' OR Remark = '') THEN b.TokenAmount ELSE Amount END), b.TokenAmount) FROM payment_master WHERE BookingId = b.Id AND IsDelete = 0) AS TotalPaidAmount
                FROM customer_booking_order b
                INNER JOIN lead_master    l ON l.Id = b.LeadId
                INNER JOIN house_master   h ON h.Id = b.HouseId
                INNER JOIN project_master p ON p.Id = b.ProjectId
                WHERE b.CompanyId = @CompanyId
                  AND b.ProjectId = @ProjectId
                  AND b.IsDelete  = 0
                ORDER BY b.DOC DESC";

            var dt = _db.GetData(query, new Dictionary<string, object>
            {
                { "@CompanyId", companyId },
                { "@ProjectId", projectId }
            });

            return dt.AsEnumerable().Select(MapRow).ToList();
        }

        /// <summary>
        /// Returns a single booking order by Id (or null if not found / deleted).
        /// </summary>
        public BookingOrderModel? GetBookingById(int id)
        {
            var query = @"
                SELECT b.*,
                       l.Name      AS LeadName,
                       l.Mobile    AS LeadMobile,
                       h.HouseName,
                       h.HouseNumber,
                       p.ProjectName,
                       (SELECT IFNULL(SUM(CASE WHEN Amount = 0 AND (Remark LIKE '%token%' OR Remark = '') THEN b.TokenAmount ELSE Amount END), b.TokenAmount) FROM payment_master WHERE BookingId = b.Id AND IsDelete = 0) AS TotalPaidAmount
                FROM customer_booking_order b
                INNER JOIN lead_master    l ON l.Id = b.LeadId
                INNER JOIN house_master   h ON h.Id = b.HouseId
                INNER JOIN project_master p ON p.Id = b.ProjectId
                WHERE b.Id = @Id AND b.IsDelete = 0";

            var dt = _db.GetData(query, new Dictionary<string, object> { { "@Id", id } });
            return dt.Rows.Count > 0 ? MapRow(dt.Rows[0]) : null;
        }

        // ─────────────────────────────────────────────────────────
        //  UPDATE — milestone dates & flags
        // ─────────────────────────────────────────────────────────

        /// <summary>
        /// Updates the booking order record (prices, dates).
        /// </summary>
        public ResponseModel UpdateBooking(BookingOrderModel model)
        {
            try
            {
                var query = @"
                    UPDATE customer_booking_order SET
                        TokenAmount      = @TokenAmount,
                        DiscountAmount   = @DiscountAmount,
                        FinalPrice       = @FinalPrice,
                        BookingDate      = @BookingDate,
                        BanakhatDate     = @BanakhatDate,
                        IsBanakhatDone   = @IsBanakhatDone,
                        DastavejDate     = @DastavejDate,
                        IsDastavejDone   = @IsDastavejDone,
                        PossessionDate   = @PossessionDate,
                        IsPossessionDone = @IsPossessionDone,
                        DOM              = NOW()
                    WHERE Id = @Id AND IsDelete = 0";

                _db.ExecuteQuery(query, new Dictionary<string, object>
                {
                    { "@Id",               model.Id },
                    { "@TokenAmount",      model.TokenAmount },
                    { "@DiscountAmount",   model.DiscountAmount },
                    { "@FinalPrice",       model.FinalPrice },
                    { "@BookingDate",      model.BookingDate ?? (object)DBNull.Value },
                    { "@BanakhatDate",     model.BanakhatDate ?? (object)DBNull.Value },
                    { "@IsBanakhatDone",   model.IsBanakhatDone ? 1 : 0 },
                    { "@DastavejDate",     model.DastavejDate ?? (object)DBNull.Value },
                    { "@IsDastavejDone",   model.IsDastavejDone ? 1 : 0 },
                    { "@PossessionDate",   model.PossessionDate ?? (object)DBNull.Value },
                    { "@IsPossessionDone", model.IsPossessionDone ? 1 : 0 }
                });

                return new ResponseModel { Status = true, Message = "Booking updated successfully." };
            }
            catch (Exception ex)
            {
                return new ResponseModel { Status = false, Message = "Error: " + ex.Message };
            }
        }

        /// <summary>
        /// Quick toggle — marks/unmarks a milestone (Banakhat / Dastavej / Possession).
        /// milestone values: "banakhat" | "dastavej" | "possession"
        /// </summary>
        public ResponseModel ToggleMilestone(int bookingId, string milestone, bool isDone, DateTime? date)
        {
            try
            {
                string col = milestone.ToLower() switch
                {
                    "banakhat"   => "IsBanakhatDone",
                    "dastavej"   => "IsDastavejDone",
                    "possession" => "IsPossessionDone",
                    _ => throw new ArgumentException("Invalid milestone: " + milestone)
                };

                string dateCol = milestone.ToLower() switch
                {
                    "banakhat"   => "BanakhatDate",
                    "dastavej"   => "DastavejDate",
                    "possession" => "PossessionDate",
                    _ => "BanakhatDate"
                };

                var query = $"UPDATE customer_booking_order SET {col} = @IsDone, {dateCol} = @Date, DOM = NOW() WHERE Id = @Id";
                _db.ExecuteQuery(query, new Dictionary<string, object>
                {
                    { "@IsDone", isDone ? 1 : 0 },
                    { "@Date",   date.HasValue ? date.Value : (object)DBNull.Value },
                    { "@Id",     bookingId }
                });

                return new ResponseModel { Status = true, Message = $"{milestone} milestone updated." };
            }
            catch (Exception ex)
            {
                return new ResponseModel { Status = false, Message = "Error: " + ex.Message };
            }
        }

        // ─────────────────────────────────────────────────────────
        //  DELETE (soft)
        // ─────────────────────────────────────────────────────────

        public ResponseModel DeleteBooking(int id)
        {
            try
            {
                _db.ExecuteQuery(
                    "UPDATE customer_booking_order SET IsDelete = 1, DOM = NOW() WHERE Id = @Id",
                    new Dictionary<string, object> { { "@Id", id } });

                return new ResponseModel { Status = true, Message = "Booking order deleted." };
            }
            catch (Exception ex)
            {
                return new ResponseModel { Status = false, Message = "Error: " + ex.Message };
            }
        }

        // ─────────────────────────────────────────────────────────
        //  PRIVATE HELPERS
        // ─────────────────────────────────────────────────────────

        /// <summary>
        /// Returns the total number of non-deleted booking orders (for the dashboard stat card).
        /// </summary>
        public int GetOrderCount(int? companyId = null, int? projectId = null)
        {
            var conditions = new List<string> { "IsDelete = 0" };
            var parameters = new Dictionary<string, object>();

            if (companyId.HasValue) { conditions.Add("CompanyId = @CompanyId"); parameters.Add("@CompanyId", companyId.Value); }
            if (projectId.HasValue) { conditions.Add("ProjectId = @ProjectId"); parameters.Add("@ProjectId", projectId.Value); }

            var query = "SELECT COUNT(*) FROM customer_booking_order WHERE " + string.Join(" AND ", conditions);
            return Convert.ToInt32(_db.ExecuteScalar(query, parameters) ?? 0);
        }

        /// <summary>
        /// Returns monthly sales totals (sum of payments) for the given period.
        /// period: "12" = last 12 months, "6" = last 6 months, "thisyear" = current calendar year.
        /// Joins payment_master with customer_booking_order to scope by company/project.
        /// </summary>
        public List<MonthlySalesItem> GetMonthlySalesData(int? companyId = null, int? projectId = null, string period = "12")
        {
            var conditions = new List<string> { "p.IsDelete = 0", "b.IsDelete = 0" };
            var parameters = new Dictionary<string, object>();

            if (companyId.HasValue)
            {
                conditions.Add("b.CompanyId = @CompanyId");
                parameters.Add("@CompanyId", companyId.Value);
            }
            if (projectId.HasValue)
            {
                conditions.Add("b.ProjectId = @ProjectId");
                parameters.Add("@ProjectId", projectId.Value);
            }

            // Determine date filter and month count based on period
            int monthCount;
            string dateFilter;
            if (period == "6")
            {
                monthCount = 6;
                dateFilter = "AND p.DOC >= DATE_SUB(CURDATE(), INTERVAL 6 MONTH)";
            }
            else if (period == "thisyear")
            {
                monthCount = DateTime.Now.Month; // Jan to current month
                dateFilter = $"AND YEAR(p.DOC) = {DateTime.Now.Year}";
            }
            else
            {
                monthCount = 12;
                dateFilter = "AND p.DOC >= DATE_SUB(CURDATE(), INTERVAL 12 MONTH)";
            }

            var where = string.Join(" AND ", conditions);

            var query = $@"
                SELECT DATE_FORMAT(p.DOC, '%b') AS MonthName, 
                       MONTH(p.DOC) AS MonthNum,
                       YEAR(p.DOC) AS YearNum,
                       SUM(p.Amount) AS TotalAmount
                FROM payment_master p
                INNER JOIN customer_booking_order b ON b.Id = p.BookingId
                WHERE {where}
                  {dateFilter}
                GROUP BY YEAR(p.DOC), MONTH(p.DOC), DATE_FORMAT(p.DOC, '%b')
                ORDER BY YearNum, MonthNum";

            var dt = _db.GetData(query, parameters);

            // Build a full month list (fill missing months with 0)
            var result = new List<MonthlySalesItem>();
            var now = DateTime.Now;

            if (period == "thisyear")
            {
                // Jan to current month of this year
                for (int m = 1; m <= monthCount; m++)
                {
                    var date = new DateTime(now.Year, m, 1);
                    var monthName = date.ToString("MMM");

                    decimal amount = 0;
                    foreach (DataRow row in dt.Rows)
                    {
                        if (Convert.ToInt32(row["MonthNum"]) == m && Convert.ToInt32(row["YearNum"]) == now.Year)
                        {
                            amount = Convert.ToDecimal(row["TotalAmount"]);
                            break;
                        }
                    }
                    result.Add(new MonthlySalesItem { Month = monthName, Amount = amount });
                }
            }
            else
            {
                for (int i = monthCount - 1; i >= 0; i--)
                {
                    var date = now.AddMonths(-i);
                    var monthName = date.ToString("MMM");
                    var monthNum = date.Month;
                    var yearNum = date.Year;

                    decimal amount = 0;
                    foreach (DataRow row in dt.Rows)
                    {
                        if (Convert.ToInt32(row["MonthNum"]) == monthNum && Convert.ToInt32(row["YearNum"]) == yearNum)
                        {
                            amount = Convert.ToDecimal(row["TotalAmount"]);
                            break;
                        }
                    }
                    result.Add(new MonthlySalesItem { Month = monthName, Amount = amount });
                }
            }

            return result;
        }

        private BookingOrderModel MapRow(DataRow row)
        {
            return new BookingOrderModel
            {
                Id               = Convert.ToInt32(row["Id"]),
                LeadId           = Convert.ToInt32(row["LeadId"]),
                CompanyId        = Convert.ToInt32(row["CompanyId"]),
                ProjectId        = Convert.ToInt32(row["ProjectId"]),
                HouseId          = Convert.ToInt32(row["HouseId"]),
                BookingDate      = row["BookingDate"]    != DBNull.Value ? Convert.ToDateTime(row["BookingDate"])    : null,
                TokenAmount      = row["TokenAmount"]    != DBNull.Value ? Convert.ToDecimal(row["TokenAmount"])    : 0,
                DiscountAmount   = row["DiscountAmount"] != DBNull.Value ? Convert.ToDecimal(row["DiscountAmount"]) : 0,
                FinalPrice       = row["FinalPrice"]     != DBNull.Value ? Convert.ToDecimal(row["FinalPrice"])     : 0,
                IsDelete         = row["IsDelete"]       != DBNull.Value && Convert.ToInt32(row["IsDelete"]) == 1,
                DOC              = row["DOC"]            != DBNull.Value ? Convert.ToDateTime(row["DOC"])            : null,
                DOM              = row["DOM"]            != DBNull.Value ? Convert.ToDateTime(row["DOM"])            : null,
                BanakhatDate     = row["BanakhatDate"]   != DBNull.Value ? Convert.ToDateTime(row["BanakhatDate"])   : null,
                DastavejDate     = row["DastavejDate"]   != DBNull.Value ? Convert.ToDateTime(row["DastavejDate"])   : null,
                PossessionDate   = row["PossessionDate"] != DBNull.Value ? Convert.ToDateTime(row["PossessionDate"]) : null,
                IsBanakhatDone   = row["IsBanakhatDone"]   != DBNull.Value && Convert.ToInt32(row["IsBanakhatDone"])   == 1,
                IsDastavejDone   = row["IsDastavejDone"]   != DBNull.Value && Convert.ToInt32(row["IsDastavejDone"])   == 1,
                IsPossessionDone = row["IsPossessionDone"] != DBNull.Value && Convert.ToInt32(row["IsPossessionDone"]) == 1,
                TotalPaidAmount  = row["TotalPaidAmount"]  != DBNull.Value ? Convert.ToDecimal(row["TotalPaidAmount"]) : 0,
                LeadName         = row["LeadName"]    != DBNull.Value ? row["LeadName"].ToString()    : null,
                LeadMobile       = row["LeadMobile"]  != DBNull.Value ? row["LeadMobile"].ToString()  : null,
                HouseName        = row["HouseName"]   != DBNull.Value ? row["HouseName"].ToString()   : null,
                HouseNumber      = row["HouseNumber"] != DBNull.Value ? row["HouseNumber"].ToString()  : null,
                ProjectName      = row["ProjectName"] != DBNull.Value ? row["ProjectName"].ToString()  : null,
            };
        }
    }
}
