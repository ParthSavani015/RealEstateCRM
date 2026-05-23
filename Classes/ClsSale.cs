using Real_Estate.Models;
using System.Data;

namespace Real_Estate.Classes
{
    public class ClsSale
    {
        private readonly MySQLDB _db;

        public ClsSale(string connectionString)
        {
            _db = new MySQLDB(connectionString);
        }

        public SalesDashboardViewModel GetSalesAnalysis(int companyId, int? projectId)
        {
            var model = new SalesDashboardViewModel();
            model.SelectedProjectId = projectId;

            // 1. PROJECT FILTER
            string projectFilter = projectId.HasValue ? " AND b.ProjectId = @ProjectId" : "";
            string paymentProjectFilter = projectId.HasValue ? " AND EXISTS (SELECT 1 FROM customer_booking_order WHERE Id = p.BookingId AND ProjectId = @ProjectId)" : "";

            var parameters = new Dictionary<string, object>
            {
                { "@CompanyId", companyId }
            };
            if (projectId.HasValue) parameters.Add("@ProjectId", projectId.Value);

            // 2. TOTAL BOOKINGS & TOTAL VALUE
            var summaryQuery = $@"
                SELECT 
                    COUNT(Id) as TotalBookings,
                    IFNULL(SUM(FinalPrice), 0) as TotalValue
                FROM customer_booking_order b
                WHERE b.CompanyId = @CompanyId AND b.IsDelete = 0 {projectFilter}";

            var summaryDt = _db.GetData(summaryQuery, parameters);
            if (summaryDt.Rows.Count > 0)
            {
                model.TotalBookings = Convert.ToInt32(summaryDt.Rows[0]["TotalBookings"]);
                model.TotalSaleValue = Convert.ToDecimal(summaryDt.Rows[0]["TotalValue"]);
            }

            // 3. TOTAL RECEIVED (All time)
            var receivedQuery = $@"
                SELECT IFNULL(SUM(Amount), 0) as TotalReceived
                FROM payment_master p
                WHERE p.IsDelete = 0 {paymentProjectFilter}";
            
            var receivedDt = _db.GetData(receivedQuery, parameters);
            if (receivedDt.Rows.Count > 0)
            {
                model.TotalReceivedAmount = Convert.ToDecimal(receivedDt.Rows[0]["TotalReceived"]);
            }

            // 4. MONTHLY RECEIVED (This Month)
            var monthlyQuery = $@"
                SELECT IFNULL(SUM(Amount), 0) as MonthlyReceived
                FROM payment_master p
                WHERE p.IsDelete = 0 
                AND MONTH(p.DOC) = MONTH(NOW()) 
                AND YEAR(p.DOC) = YEAR(NOW())
                {paymentProjectFilter}";

            var monthlyDt = _db.GetData(monthlyQuery, parameters);
            if (monthlyDt.Rows.Count > 0)
            {
                model.MonthlyReceivedAmount = Convert.ToDecimal(monthlyDt.Rows[0]["MonthlyReceived"]);
            }

            // 5. PAYMENT MODE BREAKDOWN
            var modeQuery = $@"
                SELECT 
                    pm.ModeName,
                    IFNULL(SUM(p.Amount), 0) as TotalAmount
                FROM payment_mode_master pm
                LEFT JOIN payment_master p ON p.PaymentModeId = pm.Id AND p.IsDelete = 0 {paymentProjectFilter}
                GROUP BY pm.Id, pm.ModeName";

            var modeDt = _db.GetData(modeQuery, parameters);
            foreach (DataRow row in modeDt.Rows)
            {
                model.PaymentModeBreakdown.Add(new PaymentModeAnalysis
                {
                    ModeName = row["ModeName"].ToString() ?? "Other",
                    Amount = Convert.ToDecimal(row["TotalAmount"])
                });
            }

            // 6. MONTHLY TREND (Last 6 Months)
            var trendQuery = $@"
                SELECT 
                    DATE_FORMAT(DOC, '%b %Y') as MonthLabel,
                    IFNULL(SUM(Amount), 0) as Amount,
                    DATE_FORMAT(DOC, '%Y-%m') as MonthSort
                FROM payment_master p
                WHERE IsDelete = 0 {paymentProjectFilter}
                AND DOC >= DATE_SUB(NOW(), INTERVAL 6 MONTH)
                GROUP BY MonthLabel, MonthSort
                ORDER BY MonthSort ASC";

            var trendDt = _db.GetData(trendQuery, parameters);
            foreach (DataRow row in trendDt.Rows)
            {
                model.MonthlyTrend.Add(new KeyValuePair<string, decimal>(row["MonthLabel"].ToString()!, Convert.ToDecimal(row["Amount"])));
            }

            return model;
        }
    }
}
