using Microsoft.AspNetCore.Mvc;
using Real_Estate.Classes;
using Real_Estate.Models;
using SelectPdf;

namespace Real_Estate.Controllers
{
    /// <summary>
    /// OrderController — handles all Booking Order and Payment operations.
    /// Renamed from PaymentController so the URL is /Order/BookingOrders.
    /// The Token Add action is called via AJAX from Lead/Index.
    /// </summary>
    public class OrderController : BaseController
    {
        private readonly ClsPayment      _clsPayment;
        private readonly ClsBookingOrder _clsBookingOrder;
        private readonly ClsDropDown     _clsDropDown;
        private readonly ClsCompany      _clsCompany;
        private readonly ClsLead         _clsLead;
        private readonly ClsProject      _clsProject;
        private readonly ClsEmail        _clsEmail;
        private readonly ClsHouse        _clsHouse;
        private readonly ClsBanakhat     _clsBanakhat;
        private readonly ClsAgreement    _clsAgreement;
        private readonly ClsDastavej     _clsDastavej;

        public OrderController(IConfiguration configuration) : base(configuration)
        {
            _clsPayment      = new ClsPayment(_connectionString);
            _clsBookingOrder = new ClsBookingOrder(_connectionString);
            _clsDropDown     = new ClsDropDown(_connectionString);
            _clsCompany      = new ClsCompany(_connectionString);
            _clsLead         = new ClsLead(_connectionString);
            _clsProject      = new ClsProject(_connectionString);
            _clsEmail        = new ClsEmail(_connectionString);
            _clsHouse        = new ClsHouse(_connectionString);
            _clsBanakhat     = new ClsBanakhat(_connectionString);
            _clsAgreement    = new ClsAgreement(_connectionString);
            _clsDastavej     = new ClsDastavej(_connectionString);
        }

        // ─────────────────────────────────────────────────────────
        //  TOKEN ADD — POST (AJAX from Lead/Index page)
        // ─────────────────────────────────────────────────────────

        [HttpPost]
        public IActionResult TokenAdd(TokenAddViewModel model)
        {
            if (SessionCompanyId == null || SessionProjectId == null)
                return Json(new ResponseModel { Status = false, Message = "Session expired. Please log in again." });

            var result = _clsPayment.AddToken(model, SessionCompanyId.Value, SessionProjectId.Value);

            // Automated Email Trigger
            if (result.Status)
            {
                try
                {
                    // Fetch details for placeholders
                    var lead = _clsLead.GetLeadById(model.LeadId);
                    if (lead != null && !string.IsNullOrWhiteSpace(lead.Email))
                    {
                        var project = _clsProject.GetProjectById(SessionProjectId.Value);
                        var company = _clsCompany.GetCompany(); // Get default company
                        var house   = _clsHouse.GetHouseById(model.HouseId);

                        var templateData = new Dictionary<string, string>
                        {
                            { "Name", lead.Name },
                            { "Amount", model.TokenAmount.ToString("N2") },
                            { "UnitNumber", house?.HouseNumber ?? "N/A" },
                            { "ProjectName", project?.ProjectName ?? "Our Project" },
                            { "ReceiptNo", result.Data?.ToString() ?? "TKN-" + model.LeadId },
                            { "Date", DateTime.Now.ToString("dd MMM yyyy") },
                            { "CompanyName", company?.CompanyName ?? "Our Real Estate" }
                        };

                        // Send the email in background with PDF attachment
                        Task.Run(() => {
                            try {
                                byte[]? pdfBytes = null;
                                int paymentId = Convert.ToInt32(result.Data);
                                string receiptHtml = GenerateReceiptHtml(paymentId);
                                if (!string.IsNullOrEmpty(receiptHtml)) {
                                    pdfBytes = GenerateReceiptPdf(receiptHtml);
                                }
                                _clsEmail.SendEmailWithTemplate(lead.Email, "Token_Received_Email", templateData, pdfBytes, "Token_Receipt_" + model.LeadId + ".pdf");
                            } catch (Exception ex) {
                                System.Diagnostics.Debug.WriteLine("Async Token Email/PDF Error: " + ex.Message);
                            }
                        });
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("Token-Email Error: " + ex.Message);
                }
            }

            return Json(result);
        }

        // ─────────────────────────────────────────────────────────
        //  BOOKING ORDER LIST
        // ─────────────────────────────────────────────────────────

        public IActionResult BookingOrders()
        {
            if (SessionCompanyId == null || SessionProjectId == null)
                return RedirectToAction("Index", "Home");

            var model = new BookingOrderPageViewModel
            {
                Orders       = _clsBookingOrder.GetAllBookings(SessionCompanyId.Value, SessionProjectId.Value),
                PaymentModes = _clsDropDown.GetPaymentModes(),
                CompanyId    = SessionCompanyId.Value,
                ProjectId    = SessionProjectId
            };
            return View(model);
        }

        // ─────────────────────────────────────────────────────────
        // ─────────────────────────────────────────────────────────
        //  GET SINGLE BOOKING (AJAX)
        // ─────────────────────────────────────────────────────────

        [HttpGet]
        public IActionResult GetBooking(int id)
        {
            var booking = _clsBookingOrder.GetBookingById(id);
            if (booking == null)
                return Json(new ResponseModel { Status = false, Message = "Booking not found." });
            return Json(new ResponseModel { Status = true, Data = booking });
        }

        // ─────────────────────────────────────────────────────────
        //  UPDATE BOOKING (AJAX)
        // ─────────────────────────────────────────────────────────

        [HttpPost]
        public IActionResult UpdateBooking(BookingOrderModel model)
        {
            var result = _clsBookingOrder.UpdateBooking(model);
            return Json(result);
        }

        // ─────────────────────────────────────────────────────────
        //  TOGGLE MILESTONE (AJAX)
        // ─────────────────────────────────────────────────────────

        [HttpPost]
        public IActionResult ToggleMilestone(int bookingId, string milestone, bool isDone, DateTime? date)
        {
            var result = _clsBookingOrder.ToggleMilestone(bookingId, milestone, isDone, date);
            return Json(result);
        }

        // ─────────────────────────────────────────────────────────
        //  DELETE BOOKING (AJAX)
        // ─────────────────────────────────────────────────────────

        [HttpPost]
        public IActionResult DeleteBooking(int id)
        {
            var result = _clsBookingOrder.DeleteBooking(id);
            return Json(result);
        }

        // ─────────────────────────────────────────────────────────
        //  ADD PAYMENT to booking (AJAX)
        // ─────────────────────────────────────────────────────────

        [HttpPost]
        public IActionResult AddPayment(PaymentModel model)
        {
            model.AddedBy = SessionUserId;
            var result = _clsPayment.AddPayment(model);

            // Automated Email Trigger for Regular Payment
            if (result.Status)
            {
                try
                {
                    var booking = _clsBookingOrder.GetBookingById(model.BookingId);
                    if (booking != null)
                    {
                        var lead = _clsLead.GetLeadById(booking.LeadId);
                        if (lead != null && !string.IsNullOrWhiteSpace(lead.Email))
                        {
                            var project = _clsProject.GetProjectById(booking.ProjectId);
                            var company = _clsCompany.GetCompany();
                            var modes   = _clsDropDown.GetPaymentModes();
                            var mode    = modes.FirstOrDefault(m => m.Id == model.PaymentModeId)?.ModeName ?? "Direct";

                            var templateData = new Dictionary<string, string>
                            {
                                { "Name", lead.Name },
                                { "Amount", model.Amount.ToString("N2") },
                                { "Mode", mode },
                                { "ProjectName", project?.ProjectName ?? "Our Project" },
                                { "Date", (model.DOC ?? DateTime.Now).ToString("dd MMM yyyy") },
                                { "CompanyName", company?.CompanyName ?? "Our Real Estate" }
                            };

                            // Send email with PDF in background
                            Task.Run(() => {
                                try {
                                    byte[]? pdfBytes = null;
                                    int paymentId = Convert.ToInt32(result.Data);
                                    string receiptHtml = GenerateReceiptHtml(paymentId);
                                    if (!string.IsNullOrEmpty(receiptHtml)) {
                                        pdfBytes = GenerateReceiptPdf(receiptHtml);
                                    }
                                    _clsEmail.SendEmailWithTemplate(lead.Email, "Payment_Received_Email", templateData, pdfBytes, "Payment_Receipt.pdf");
                                } catch (Exception ex) {
                                    System.Diagnostics.Debug.WriteLine("Async Payment Email/PDF Error: " + ex.Message);
                                }
                            });
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("Payment-Email Error: " + ex.Message);
                }
            }

            return Json(result);
        }

        // ─────────────────────────────────────────────────────────
        //  GET PAYMENTS FOR A BOOKING (AJAX)
        // ─────────────────────────────────────────────────────────

        [HttpGet]
        public IActionResult GetPayments(int bookingId)
        {
            var payments = _clsPayment.GetPaymentsByBookingId(bookingId);
            return Json(new ResponseModel { Status = true, Data = payments });
        }

        // ─────────────────────────────────────────────────────────
        //  PAYMENT MODES (AJAX)
        // ─────────────────────────────────────────────────────────

        [HttpGet]
        public IActionResult GetPaymentModes()
        {
            var modes = _clsDropDown.GetPaymentModes();
            return Json(new ResponseModel { Status = true, Data = modes });
        }

        // ─────────────────────────────────────────────────────────
        //  BANAKHAT ACTIONS (AJAX)
        // ─────────────────────────────────────────────────────────

        [HttpGet]
        public IActionResult GetBanakhat(int bookingId)
        {
            var banakhat = _clsBanakhat.GetBanakhatByBookingId(bookingId);
            var booking = _clsBookingOrder.GetBookingById(bookingId);
            var templates = _clsAgreement.GetAllTemplates();

            if (booking == null) return Json(new ResponseModel { Status = false, Message = "Booking not found." });

            if (banakhat == null)
            {
                banakhat = new BanakhatModel
                {
                    BookingId = bookingId,
                    TokenAmount = booking.TokenAmount,
                    FinalPrice = booking.FinalPrice,
                    TotalPaidAmount = booking.TotalPaidAmount,
                    LeadName = booking.LeadName,
                    HouseNumber = booking.HouseNumber,
                    ProjectName = booking.ProjectName,
                    AvailableTemplates = templates
                };
                return Json(new ResponseModel { Status = true, Data = banakhat, Message = "New" });
            }

            // Always sync these from Booking
            banakhat.TokenAmount = booking.TokenAmount;
            banakhat.FinalPrice = booking.FinalPrice;
            banakhat.TotalPaidAmount = booking.TotalPaidAmount;
            banakhat.LeadName = booking.LeadName;
            banakhat.HouseNumber = booking.HouseNumber;
            banakhat.ProjectName = booking.ProjectName;
            banakhat.AvailableTemplates = templates;

            return Json(new ResponseModel { Status = true, Data = banakhat, Message = "Existing" });
        }

        [HttpPost]
        public IActionResult BanakhatAdd([FromBody] BanakhatModel model)
        {
            var result = _clsBanakhat.AddBanakhat(model);
            return Json(result);
        }

        [HttpPost]
        public IActionResult DeleteBanakhat(int id)
        {
            var result = _clsBanakhat.DeleteBanakhat(id);
            return Json(result);
        }

        [HttpPost]
        public IActionResult AddBanakhatPayment(int bookingId, decimal amount, int dueDays, DateTime? dueDate, string? description)
        {
            if (bookingId <= 0)
                return Json(new ResponseModel { Status = false, Message = "Booking is required." });

            var result = _clsBanakhat.AddSingleBanakhatPayment(bookingId, amount, dueDays, dueDate, description);
            return Json(result);
        }

        // ─────────────────────────────────────────────────────────
        //  DASTAVEJ ACTIONS (AJAX)
        // ─────────────────────────────────────────────────────────

        [HttpGet]
        public IActionResult GetDastavej(int bookingId)
        {
            var dastavej = _clsDastavej.GetDastavejByBookingId(bookingId);
            var booking = _clsBookingOrder.GetBookingById(bookingId);
            var banakhat = _clsBanakhat.GetBanakhatByBookingId(bookingId);

            if (booking == null) return Json(new ResponseModel { Status = false, Message = "Booking not found." });

            if (dastavej == null)
            {
                dastavej = new DastavejModel
                {
                    BookingId = bookingId,
                    BanakhatId = banakhat?.Id,
                    FinalPrice = booking.FinalPrice,
                    TotalPaidAmount = booking.TotalPaidAmount,
                    LeadName = booking.LeadName,
                    HouseNumber = booking.HouseNumber,
                    ProjectName = booking.ProjectName
                };
                return Json(new ResponseModel { Status = true, Data = dastavej, Message = "New" });
            }

            // Sync display info
            dastavej.FinalPrice = booking.FinalPrice;
            dastavej.TotalPaidAmount = booking.TotalPaidAmount;
            dastavej.LeadName = booking.LeadName;
            dastavej.HouseNumber = booking.HouseNumber;
            dastavej.ProjectName = booking.ProjectName;

            return Json(new ResponseModel { Status = true, Data = dastavej, Message = "Existing" });
        }

        [HttpPost]
        public IActionResult AddDastavej([FromBody] DastavejModel model)
        {
            var result = _clsDastavej.AddDastavej(model);
            return Json(result);
        }

        // ─────────────────────────────────────────────────────────
        //  PAYMENT RECEIPT (printable page)
        // ─────────────────────────────────────────────────────────

        [HttpGet]
        public IActionResult PaymentReceipt(int paymentId)
        {
            if (SessionCompanyId == null || SessionProjectId == null)
                return RedirectToAction("Index", "Home");

            var payment = _clsPayment.GetPaymentById(paymentId);
            if (payment == null)
                return NotFound("Payment not found.");

            var booking = _clsBookingOrder.GetBookingById(payment.BookingId);
            if (booking == null)
                return NotFound("Booking not found.");

            var company = _clsCompany.GetCompany();
            var lead = _clsLead.GetLeadById(booking.LeadId);
            var project = _clsProject.GetProjectById(booking.ProjectId);

            var model = new PaymentReceiptViewModel
            {
                Payment  = payment,
                Booking  = booking,
                Company  = company,
                Lead     = lead,
                Project  = project
            };

            return View(model);
        }

        // ─────────────────────────────────────────────────────────
        //  BANAKHAT PDF (printable page)
        // ─────────────────────────────────────────────────────────

        [HttpGet]
        public IActionResult BanakhatPdf(string? gui, int? bookingId)
        {
            if (SessionCompanyId == null || SessionProjectId == null)
                return RedirectToAction("Index", "Home");

            BanakhatModel? banakhat = null;
            if (!string.IsNullOrEmpty(gui))
                banakhat = _clsBanakhat.GetBanakhatByGUI(gui);
            else if (bookingId.HasValue && bookingId > 0)
                banakhat = _clsBanakhat.GetBanakhatByBookingId(bookingId.Value);

            if (banakhat == null)
                return NotFound("Banakhat not found.");

            var booking = _clsBookingOrder.GetBookingById(banakhat.BookingId);
            if (booking == null)
                return NotFound("Booking not found.");

            var company = _clsCompany.GetCompany();
            var lead = _clsLead.GetLeadById(booking.LeadId);
            var project = _clsProject.GetProjectById(booking.ProjectId);
            // var house = _clsHouse.GetHouseById(booking.HouseId);
            
            AgreementTemplateModel? template = null;
            if (banakhat.TemplatedId.HasValue && banakhat.TemplatedId > 0)
            {
                template = _clsAgreement.GetTemplateById(banakhat.TemplatedId.Value);
            }

            var model = new BanakhatPdfViewModel
            {
                Booking = booking,
                Banakhat = banakhat,
                Company = company,
                Lead = lead,
                Project = project,
                Template = template
            };

            return View(model);
        }

        // ─────────────────────────────────────────────────────────
        //  PRIVATE HELPERS
        // ─────────────────────────────────────────────────────────

        private byte[] GenerateReceiptPdf(string htmlContent)
        {
            try
            {
                HtmlToPdf converter = new HtmlToPdf();
                
                // Set some basic PDF options
                converter.Options.PdfPageSize = PdfPageSize.A4;
                converter.Options.PdfPageOrientation = PdfPageOrientation.Portrait;
                converter.Options.MarginLeft = 10;
                converter.Options.MarginRight = 10;
                converter.Options.MarginTop = 10;
                converter.Options.MarginBottom = 10;

                PdfDocument doc = converter.ConvertHtmlString(htmlContent);
                byte[] pdf = doc.Save();
                doc.Close();
                return pdf;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("PDF Generation Error: " + ex.Message);
                return null;
            }
        }

        private string GetReceiptHtml(string template, Dictionary<string, string> data)
        {
            string html = template;
            foreach (var item in data)
            {
                html = html.Replace($"{{{{{item.Key}}}}}", item.Value);
            }
            return html;
        }

        private string GenerateReceiptHtml(int paymentId)
        {
            try
            {
                var payment = _clsPayment.GetPaymentById(paymentId);
                if (payment == null) return "";

                var booking = _clsBookingOrder.GetBookingById(payment.BookingId);
                if (booking == null) return "";

                var company = _clsCompany.GetCompany();
                var lead = _clsLead.GetLeadById(booking.LeadId);
                var project = _clsProject.GetProjectById(booking.ProjectId);

                var receiptDate = payment.DOC ?? DateTime.Now;
                var receiptNo = $"REC-{payment.Id:D6}";

                // Build full HTML with CSS to match PaymentReceipt.cshtml
                string html = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: 'Segoe UI', Arial, sans-serif; color: #1e293b; line-height: 1.5; margin: 0; padding: 20px; }}
        .container {{ width: 100%; max-width: 800px; margin: auto; border: 1px solid #e2e8f0; border-radius: 12px; overflow: hidden; }}
        .header {{ background: #2563eb; color: white; padding: 30px; position: relative; }}
        .company-name {{ font-size: 24px; font-weight: bold; margin: 0; }}
        .company-info {{ font-size: 14px; opacity: 0.9; margin-top: 5px; }}
        .badge {{ background: rgba(255,255,255,0.2); padding: 5px 15px; border-radius: 20px; font-size: 12px; display: inline-block; margin-top: 10px; }}
        .body {{ padding: 40px; }}
        .meta {{ display: flex; justify-content: space-between; border-bottom: 2px dashed #e2e8f0; padding-bottom: 20px; margin-bottom: 20px; }}
        .meta-item label {{ display: block; font-size: 11px; text-transform: uppercase; color: #64748b; font-weight: 600; }}
        .meta-item span {{ font-weight: 600; font-size: 15px; }}
        .amount-box {{ background: #f0f9ff; border: 1px solid #bae6fd; border-radius: 12px; padding: 25px; text-align: center; margin-bottom: 30px; }}
        .amount-label {{ font-size: 13px; color: #0369a1; text-transform: uppercase; font-weight: bold; }}
        .amount-val {{ font-size: 32px; font-weight: 800; color: #0c4a6e; }}
        .grid {{ display: grid; grid-template-columns: 1fr 1fr; gap: 20px; }}
        .item {{ background: #f8fafc; padding: 15px; border-radius: 10px; }}
        .item label {{ display: block; font-size: 11px; color: #64748b; font-weight: 600; text-transform: uppercase; }}
        .item span {{ display: block; font-weight: 600; font-size: 14px; margin-top: 2px; }}
        .footer {{ padding: 30px; border-top: 1px solid #f1f5f9; display: flex; justify-content: space-between; align-items: flex-end; }}
        .sig-box {{ border-top: 1px solid #1e293b; padding-top: 10px; width: 200px; text-align: center; }}
        .sig-label {{ font-size: 12px; font-weight: 600; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <p class='company-name'>{company?.CompanyName ?? "Real Estate"}</p>
            <p class='company-info'>{company?.Address}<br>Mobile: {company?.Mobile}</p>
            <span class='badge'>Official Payment Receipt</span>
        </div>
        <div class='body'>
            <div style='display:table; width:100%; border-bottom: 2px dashed #e2e8f0; padding-bottom:20px; margin-bottom:20px;'>
                <div style='display:table-cell;'>
                    <label style='display:block; font-size:11px; color:#64748b;'>RECEIPT NO</label>
                    <span style='font-weight:600;'>{receiptNo}</span>
                </div>
                <div style='display:table-cell; text-align:right;'>
                    <label style='display:block; font-size:11px; color:#64748b;'>DATE</label>
                    <span style='font-weight:600;'>{receiptDate:dd MMM yyyy}</span>
                </div>
            </div>

            <div class='amount-box'>
                <p class='amount-label'>Amount Received</p>
                <p class='amount-val'>₹{payment.Amount:N2}</p>
            </div>

            <div style='display:table; width:100%; border-spacing: 10px;'>
                <div style='display:table-row;'>
                    <div style='display:table-cell; background:#f8fafc; padding:15px; border-radius:10px; width:50%;'>
                        <label style='display:block; font-size:11px; color:#64748b;'>RECEIVED FROM</label>
                        <span style='font-weight:600;'>{lead?.Name}</span>
                    </div>
                    <div style='display:table-cell; background:#f8fafc; padding:15px; border-radius:10px; width:50%;'>
                        <label style='display:block; font-size:11px; color:#64748b;'>PROJECT</label>
                        <span style='font-weight:600;'>{project?.ProjectName}</span>
                    </div>
                </div>
                <div style='display:table-row; height: 10px;'></div>
                <div style='display:table-row;'>
                    <div style='display:table-cell; background:#f8fafc; padding:15px; border-radius:10px;'>
                        <label style='display:block; font-size:11px; color:#64748b;'>PROPERTY / UNIT</label>
                        <span style='font-weight:600;'>{booking.HouseNumber}</span>
                    </div>
                    <div style='display:table-cell; background:#f8fafc; padding:15px; border-radius:10px;'>
                        <label style='display:block; font-size:11px; color:#64748b;'>PAYMENT MODE</label>
                        <span style='font-weight:600;'>{payment.ModeName}</span>
                    </div>
                </div>
            </div>

            <div style='margin-top:20px; background:#f8fafc; padding:15px; border-radius:10px;'>
                 <label style='display:block; font-size:11px; color:#64748b;'>REMARK</label>
                 <span style='font-weight:600;'>{payment.Remark}</span>
            </div>
        </div>
        <div class='footer'>
             <div style='display:table; width:100%; margin-top:40px;'>
                <div style='display:table-cell; vertical-align:bottom; width:50%;'>
                    <div style='border-top:1px solid #334155; width:200px; padding-top:5px;'>
                        <p style='margin:0; font-size:12px; font-weight:600;'>Customer Signature</p>
                    </div>
                </div>
                <div style='display:table-cell; vertical-align:bottom; width:50%; text-align:right;'>
                    <div style='border-top:1px solid #334155; width:200px; padding-top:5px; margin-left:auto;'>
                        <p style='margin:0; font-size:12px; font-weight:600;'>Authorized Signatory</p>
                    </div>
                </div>
             </div>
        </div>
    </div>
</body>
</html>";
                return html;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("GenerateReceiptHtml Error: " + ex.Message);
                return "";
            }
        }
    }
}
