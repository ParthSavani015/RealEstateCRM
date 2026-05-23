namespace Real_Estate.Models
{
    // ─── Login ───
    public class LoginModel
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string ProjectCode { get; set; } = string.Empty;
    }

    // ─── Dashboard Real-Time Stats DTO (sent via SignalR) ───
    public class DashboardStatsDto
    {
        public int TotalProperties { get; set; }
        public int AvailableUnits { get; set; }
        public int TotalOrders { get; set; }
        public int TotalLeads { get; set; }
        public int AvailableProperties { get; set; }
        public int HoldProperties { get; set; }
        public int BookedCount { get; set; }
    }

    // ─── Dashboard ───
    public class DashboardViewModel
    {
        public int TotalProperties { get; set; }
        public int AvailableUnits { get; set; }
        public int TotalOrders { get; set; }
        public int TotalLeads { get; set; }
        public int AvailableProperties { get; set; }
        public int HoldProperties { get; set; }
        public int BookedCount { get; set; }
        public List<RecentActivity> RecentActivities { get; set; } = new();
        public List<TodoListModel> Todos { get; set; } = new();
        public List<TodoPriorityTypeModel> Priorities { get; set; } = new();
        public List<PropertyStatusItem> PropertyStatusData { get; set; } = new();
        public List<MonthlySalesItem> SalesOverviewData { get; set; } = new();
    }

    public class PropertyStatusItem
    {
        public string StatusName { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class MonthlySalesItem
    {
        public string Month { get; set; } = string.Empty;
        public decimal Amount { get; set; }
    }

    public class RecentActivity
    {
        public int Id { get; set; }
        public string Description { get; set; } = string.Empty;
        public string User { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public DateTime Date { get; set; }
    }

    // ─── User (matches DB table: user) ───
    public class UserModel
    {
        public int Id { get; set; }
        public int? CompanyId { get; set; }   // FK → company_master
        public int? ProjectId { get; set; }   // FK → project_master
        public string Name { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string? Password { get; set; }
        public string? EmailId { get; set; }
        public string? Gender { get; set; }
        public DateTime? DOB { get; set; }
        public string Mobile { get; set; } = string.Empty;
        public string? UserImage { get; set; }
        public DateTime? DOC { get; set; }  // Date of Creation
        public DateTime? DOM { get; set; }  // Date of Modification
        public bool IsActive { get; set; } = true;
        public string? Address { get; set; }
        public int? StateId { get; set; }
        public int? CityId { get; set; }

        // Display helpers (joined from other tables)
        public string? StateName { get; set; }
        public string? CityName { get; set; }
        public string? ProjectName { get; set; }
        public string? ProjectLogo { get; set; }
        public string? RoleNames { get; set; }      // comma-separated role names
        public List<int> RoleIds { get; set; } = new(); // for multiselect binding
    }

    // ─── State Master ───
    public class StateModel
    {
        public int Id { get; set; }
        public string StateName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }

    // ─── City Master ───
    public class CityModel
    {
        public int Id { get; set; }
        public string CityName { get; set; } = string.Empty;
        public int StateId { get; set; }
        public bool IsActive { get; set; }
    }

    // ─── Role Master ───
    public class RoleModel
    {
        public int Id { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }

    // ─── Company Master (matches DB table: company_master) ───
    public class CompanyModel
    {
        public int Id { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string OwnerName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Mobile { get; set; } = string.Empty;
        public string? Address { get; set; }
        public int? StateId { get; set; }
        public int? CityId { get; set; }
        public string? GSTNumber { get; set; }
        public string? Logo { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime? DOC { get; set; }
        public DateTime? DOM { get; set; }

        // Display helpers
        public string? StateName { get; set; }
        public string? CityName { get; set; }
    }

    // ─── Company Profile Page ViewModel ───
    public class CompanyProfileViewModel
    {
        public CompanyModel Company { get; set; } = new();
        public List<StateModel> States { get; set; } = new();
    }

    // ─── Project Master (matches DB table: project_master) ───
    public class ProjectModel
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public string? ProjectCode { get; set; }
        public string? Location { get; set; }
        public int TotalUnits { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime? DOC { get; set; }
        public DateTime? DOM { get; set; }
        public string? Project_logo { get; set; }

        // Display helpers
        public string? CompanyName { get; set; }
    }

    // ─── Project Details Page ViewModel ───
    public class ProjectPageViewModel
    {
        public List<ProjectModel> Projects { get; set; } = new();
        public int CompanyId { get; set; }
        public string CompanyName { get; set; } = string.Empty;
    }

    // ─── House Master (matches DB table: house_master) ───
    public class HouseModel
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public int ProjectId { get; set; }
        public string HouseName { get; set; } = string.Empty;
        public string? HouseCode { get; set; }
        public int HouseTypeId { get; set; }
        public string? HouseNumber { get; set; }
        public decimal EstimatePrice { get; set; }
        public decimal SellPrice { get; set; }
        public int StatusId { get; set; }
        public DateTime? DOC { get; set; }
        public DateTime? DOM { get; set; }

        // Display helpers (joined from other tables)
        public string? ProjectName { get; set; }
        public string? HouseTypeName { get; set; }
        public string? StatusName { get; set; }
        public int InterestedLeadsCount { get; set; }
        public string? BookedByLeadName { get; set; }
        public int? BookedByLeadId { get; set; }
    }

    // ─── House Type Master (matches DB table: house_type_master) ───
    public class HouseTypeModel
    {
        public int Id { get; set; }
        public string TypeName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime? DOC { get; set; }
        public DateTime? DOM { get; set; }
    }

    // ─── House Status Master (matches DB table: house_status_master) ───
    public class HouseStatusModel
    {
        public int Id { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime? DOC { get; set; }
        public DateTime? DOM { get; set; }
    }

    // ─── House / Property Page ViewModel ───
    public class HousePageViewModel
    {
        public List<HouseModel> Houses { get; set; } = new();
        public List<ProjectModel> Projects { get; set; } = new();
        public List<HouseTypeModel> HouseTypes { get; set; } = new();
        public List<HouseStatusModel> HouseStatuses { get; set; } = new();
        public int CompanyId { get; set; }
        public int? ProjectId { get; set; }
    }

    // ─── User Role Mapping ───
    public class UserRoleMappingModel
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int RoleId { get; set; }
    }

    // ─── User Page ViewModel ───
    public class UserPageViewModel
    {
        public List<UserModel> Users { get; set; } = new();
        public List<RoleModel> Roles { get; set; } = new();
        public List<StateModel> States { get; set; } = new();
    }

    // ─── Common Response Model ───
    public class ResponseModel
    {
        public bool Status { get; set; }
        public string Message { get; set; } = string.Empty;
        public object? Data { get; set; }
    }

    // ─── Old ViewModels (kept for other pages) ───

    public class RoleViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int UserCount { get; set; }
        public List<string> Permissions { get; set; } = new();
    }

    public class ProjectViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public int TotalUnits { get; set; }
        public int SoldUnits { get; set; }
        public decimal Budget { get; set; }
        public DateTime StartDate { get; set; }
        public string Progress { get; set; } = string.Empty;
    }

    public class PropertyViewModel
    {
        public int Id { get; set; }
        public string PropertyName { get; set; } = string.Empty;
        public string UnitNo { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Project { get; set; } = string.Empty;
        public double Area { get; set; }
    }

    public class MaterialViewModel
    {
        public int Id { get; set; }
        public string MaterialName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public string InOut { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public string Unit { get; set; } = string.Empty;
        public string Project { get; set; } = string.Empty;
    }

    // ─── Lead Master (matches DB table: lead_master) ───
    public class LeadModel
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public int ProjectId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Mobile { get; set; } = string.Empty;
        public string? Email { get; set; }
        public decimal Budget { get; set; }
        public int PropertyId { get; set; }
        public int? InterestedPropertyId { get; set; }
        public string? Source { get; set; }
        public string? Remark { get; set; }
        public string? LostRemark { get; set; }
        public string? ReferanceBy { get; set; }
        public string? ReferanceMobile { get; set; }
        public int StatusId { get; set; }
        public int AssignedTo { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime? DOC { get; set; }
        public DateTime? DOM { get; set; }

        // Display helpers (joined from other tables)
        public string? StatusName { get; set; }
        public string? HouseTypeName { get; set; }
        public string? AssignedToName { get; set; }
        public string? ProjectName { get; set; }
        public DateTime? NextFollowupDate { get; set; }
        public string? HouseNumber { get; set; }
    }

    // ─── Lead Follow-up (matches DB table: lead_followup) ───
    public class LeadFollowupModel
    {
        public int Id { get; set; }
        public int LeadId { get; set; }
        public DateTime? FollowupDate { get; set; }
        public string? Remark { get; set; }
        public DateTime? NextFollowupDate { get; set; }
        public int? InterestedPropertyId { get; set; }
        public int StatusId { get; set; }
        public int? AddedBy { get; set; }
        public DateTime? DOC { get; set; }

        // Display helper
        public string? StatusName { get; set; }
        public string? AddedByName { get; set; }
        public string? LeadName { get; set; }
        public string? LeadMobile { get; set; }
    }

    // ─── Lead Status Master (matches DB table: lead_status_master) ───
    public class LeadStatusModel
    {
        public int Id { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }

    // ─── Lead Source Master (matches DB table: lead_source_master) ───
    public class LeadSourceModel
    {
        public int Id { get; set; }
        public string SourceName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }

    // ─── Lead Page ViewModel ───
    public class LeadPageViewModel
    {
        public List<LeadModel> Leads { get; set; } = new();
        public List<LeadStatusModel> Statuses { get; set; } = new();
        public List<LeadSourceModel> Sources { get; set; } = new();
        public List<HouseTypeModel> HouseTypes { get; set; } = new();
        public List<HouseModel> Properties { get; set; } = new();
        public List<UserModel> Users { get; set; } = new();
        public List<PaymentModeModel> PaymentModes { get; set; } = new();   // for Token Add modal
        public int CompanyId { get; set; }
        public int? ProjectId { get; set; }
        public int DefaultStatusId { get; set; }  // auto-bind "New Lead" status for new leads
    }

    // ─── Follow-up Page ViewModel ───
    public class FollowupPageViewModel
    {
        public List<LeadFollowupModel> Followups { get; set; } = new();
        public List<LeadStatusModel> Statuses { get; set; } = new();
        public int CompanyId { get; set; }
        public int? ProjectId { get; set; }
    }

    public class SaleViewModel
    {
        public int Id { get; set; }
        public string PropertyName { get; set; } = string.Empty;
        public string BuyerName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateTime SaleDate { get; set; }
        public string PaymentStatus { get; set; } = string.Empty;
        public string Agent { get; set; } = string.Empty;
    }

    // ─── Payment Mode Master (matches DB table: payment_mode_master) ───
    public class PaymentModeModel
    {
        public int Id { get; set; }
        public string ModeName { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public DateTime? DOC { get; set; }
        public DateTime? DOM { get; set; }
    }

    // ─── Payment Master (matches DB table: payment_master) ───
    public class PaymentModel
    {
        public int Id { get; set; }
        public int BookingId { get; set; }
        public int PaymentModeId { get; set; }
        public int? BanakhatPaymentId { get; set; }
        public string? Remark { get; set; }
        public DateTime? DOC { get; set; }
        public DateTime? DOM { get; set; }
        public bool IsDelete { get; set; } = false;
        public string? BankName { get; set; }
        public string? ChequeNumber { get; set; }
        public string? UpiId { get; set; }
        public decimal Amount { get; set; }
        public int? AddedBy { get; set; }

        // Display helpers
        public string? ModeName { get; set; }
    }

    // ─── Payment Receipt Page ViewModel ───
    public class PaymentReceiptViewModel
    {
        public PaymentModel Payment { get; set; } = new PaymentModel();
        public BookingOrderModel Booking { get; set; } = new BookingOrderModel();
        public CompanyModel? Company { get; set; }
        public LeadModel? Lead { get; set; }
        public ProjectModel? Project { get; set; }
    }

    public class BanakhatPdfViewModel
    {
        public BookingOrderModel Booking { get; set; } = new BookingOrderModel();
        public BanakhatModel Banakhat { get; set; } = new BanakhatModel();
        public CompanyModel? Company { get; set; }
        public LeadModel? Lead { get; set; }
        public ProjectModel? Project { get; set; }
        public HouseModel? House { get; set; }
        public AgreementTemplateModel? Template { get; set; }
    }

    // ─── Customer Booking Order (matches DB table: customer_booking_order) ───
    public class BookingOrderModel
    {
        public int Id { get; set; }
        public int LeadId { get; set; }
        public int CompanyId { get; set; }
        public int ProjectId { get; set; }
        public int HouseId { get; set; }
        public DateTime? BookingDate { get; set; }
        public decimal TokenAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal FinalPrice { get; set; }
        public bool IsDelete { get; set; } = false;
        public DateTime? DOC { get; set; }
        public DateTime? DOM { get; set; }
        public DateTime? BanakhatDate { get; set; }
        public DateTime? DastavejDate { get; set; }
        public DateTime? PossessionDate { get; set; }
        public bool IsBanakhatDone { get; set; } = false;
        public bool IsDastavejDone { get; set; } = false;
        public bool IsPossessionDone { get; set; } = false;
        public decimal TotalPaidAmount { get; set; }

        // Display helpers
        public string? LeadName { get; set; }
        public string? LeadMobile { get; set; }
        public string? HouseName { get; set; }
        public string? HouseNumber { get; set; }
        public string? ProjectName { get; set; }
    }

    // ─── Token Add ViewModel (for the modal form) ───
    public class TokenAddViewModel
    {
        // Lead context
        public int LeadId { get; set; }
        public string LeadName { get; set; } = string.Empty;
        public string LeadMobile { get; set; } = string.Empty;

        // Booking order fields
        public int HouseId { get; set; }
        public decimal TokenAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal FinalPrice { get; set; }
        public DateTime BookingDate { get; set; } = DateTime.Today;

        // First payment fields
        public int PaymentModeId { get; set; }
        public string? BankName { get; set; }
        public string? ChequeNumber { get; set; }
        public string? UpiId { get; set; }
        public string? PaymentRemark { get; set; }
    }

    // ─── Booking Order Page ViewModel ───
    public class BookingOrderPageViewModel
    {
        public List<BookingOrderModel> Orders { get; set; } = new();
        public List<PaymentModeModel> PaymentModes { get; set; } = new();
        public int CompanyId { get; set; }
        public int? ProjectId { get; set; }
    }

    // ─── Email Template Model ───
    public class EmailTemplateModel
    {
        public int Id { get; set; }
        public string TemplateName { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public DateTime DOC { get; set; }
        public DateTime DOM { get; set; }
    }

    // ─── Email Log Model ───
    public class EmailLogModel
    {
        public int Id { get; set; }
        public string ToEmail { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public int? EmailStatusId { get; set; }
        public string? ErrorMessage { get; set; }
        public DateTime? SentAt { get; set; }
        public DateTime DOC { get; set; }
        public string? StatusName { get; set; }
    }

    // ─── Email Queue Model ───
    public class EmailQueueModel
    {
        public int Id { get; set; }
        public string ToEmail { get; set; } = string.Empty;
        public int? TemplateId { get; set; }
        public string? Payload { get; set; }
        public int? StatusId { get; set; }
        public DateTime DOC { get; set; }
        public DateTime SendAt { get; set; }
        public bool IsDelete { get; set; } = false;
        public string? TemplateName { get; set; }
        public string? StatusName { get; set; }
    }

    // ─── Email Settings Model ───
    public class EmailSettingsModel
    {
        public int Id { get; set; }
        public string? FromEmail { get; set; }
        public string? DisplayName { get; set; }
        public string? Host { get; set; }
        public string? Port { get; set; }
        public string? Username { get; set; }
        public string? Password { get; set; }
        public bool EnableSSL { get; set; } = true;
        public bool IsActive { get; set; } = true;
        public int? CompanyId { get; set; }
        public DateTime DOC { get; set; }
    }

    // ─── Email Status Model ───
    public class EmailStatusModel
    {
        public int Id { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime DOC { get; set; }
    }

    // ─── Email Page ViewModel ───
    public class EmailPageViewModel
    {
        public List<EmailTemplateModel> Templates { get; set; } = new();
        public List<EmailLogModel> Logs { get; set; } = new();
        public List<EmailQueueModel> Queue { get; set; } = new();
        public EmailSettingsModel? Settings { get; set; }
    }

    // ─── Send Email Request ───
    public class SendEmailRequest
    {
        public string ToEmail { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public int? TemplateId { get; set; }
        public Dictionary<string, string>? TemplateData { get; set; }
    }

    // ─── Sales Analysis Models ───
    public class SalesDashboardViewModel
    {
        public int TotalBookings { get; set; }
        public decimal TotalSaleValue { get; set; }
        public decimal TotalReceivedAmount { get; set; }
        public decimal MonthlyReceivedAmount { get; set; }
        public decimal TotalPendingAmount => TotalSaleValue - TotalReceivedAmount;
        public decimal CollectionEfficiency => TotalSaleValue > 0 ? (TotalReceivedAmount / TotalSaleValue) * 100 : 0;

        public List<PaymentModeAnalysis> PaymentModeBreakdown { get; set; } = new();
        public List<KeyValuePair<string, decimal>> MonthlyTrend { get; set; } = new();

        // Project list for filtering
        public List<ProjectModel> Projects { get; set; } = new();
        public int? SelectedProjectId { get; set; }
    }

    public class PaymentModeAnalysis
    {
        public string ModeName { get; set; } = "";
        public decimal Amount { get; set; }
    }

    // ─── Banakhat (matches DB table: banakhat) ───
    public class BanakhatModel
    {
        public int Id { get; set; }
        public string? GUI { get; set; }
        public int BookingId { get; set; }
        public int? TemplatedId { get; set; }
        public DateTime? RegistrationDate { get; set; }
        public string? PossessionDetails { get; set; }
        public DateTime? PossessionDate { get; set; }
        public DateTime? DOC { get; set; }
        public DateTime? DOM { get; set; }
        public bool IsDelete { get; set; } = false;

        // Display helpers
        public List<BanakhatPaymentModel> Payments { get; set; } = new();
        public decimal TokenAmount { get; set; }
        public decimal FinalPrice { get; set; }
        public decimal TotalPaidAmount { get; set; }
        public string? LeadName { get; set; }
        public string? HouseNumber { get; set; }
        public string? ProjectName { get; set; }
        public List<AgreementTemplateModel> AvailableTemplates { get; set; } = new();
    }

    // ─── Banakhat Payment (matches DB table: banakhat_payment) ───
    public class BanakhatPaymentModel
    {
        public int Id { get; set; }
        public int BanakhatId { get; set; }
        public decimal Amount { get; set; }
        public int DueDays { get; set; }
        public DateTime? DueDate { get; set; }
        public string? Description { get; set; }
        public int IsPaid { get; set; } = 0;
        public string? StatusName { get; set; }
        public DateTime? PaidDate { get; set; }
        public int? PaymentStatusId { get; set; }
        public int? PaymentMasterId { get; set; }
        public DateTime? DOC { get; set; }
        public DateTime? DOM { get; set; }
        public bool IsDelete { get; set; } = false;
    }

    // ─── Dastavej (matches DB table: dastavej) ───
    public class DastavejModel
    {
        public int Id { get; set; }
        public int? BanakhatId { get; set; }
        public int? BookingId { get; set; }
        public decimal? FinalAmount { get; set; }
        public DateTime? RegistrationDate { get; set; }
        public decimal? StampDuty { get; set; }
        public decimal? RegistrationCharges { get; set; }
        public DateTime? PossessionDate { get; set; }
        public string? DocumentPath { get; set; }
        public string? RegistrationNumber { get; set; }
        public int? CreatedBy { get; set; }
        public int? UpdatedBy { get; set; }
        public DateTime? DOC { get; set; }
        public DateTime? DOM { get; set; }
        public string? Remarks { get; set; }
        public bool IsDelete { get; set; } = false;

        // Display helpers
        public string? LeadName { get; set; }
        public string? HouseNumber { get; set; }
        public string? ProjectName { get; set; }
        public decimal TotalPaidAmount { get; set; }
        public decimal FinalPrice { get; set; }
    }

    // ─── Agreement Template ───
    public class AgreementTemplateModel
    {
        public int Id { get; set; }
        public string? Title { get; set; }
        public string? AgreementTerms { get; set; }
        public string? CancellationTerms { get; set; }
        public int IsActive { get; set; } = 1;
        public DateTime? DOC { get; set; }
        public DateTime? DOM { get; set; }
    }

    // ─── Access Control (RBAC) ───

    public class PageModel
    {
        public int Id { get; set; }
        public string PageName { get; set; } = string.Empty;
        public string? PageUrl { get; set; }
        public string? Icon { get; set; }
        public int? ParentId { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime? DOC { get; set; }
        public DateTime? DOM { get; set; }
    }

    public class RolePageAccessModel
    {
        public int Id { get; set; }
        public int RoleId { get; set; }
        public int PageId { get; set; }
        public bool CanView { get; set; }
        public bool CanAdd { get; set; }
        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
        public DateTime? DOC { get; set; }
        public DateTime? DOM { get; set; }

        // Display helpers
        public string? PageName { get; set; }
        public string? PageUrl { get; set; }
    }

    public class UserPageAccessModel
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int PageId { get; set; }
        public bool? CanView { get; set; }
        public bool? CanAdd { get; set; }
        public bool? CanEdit { get; set; }
        public bool? CanDelete { get; set; }
        public DateTime? DOC { get; set; }
        public DateTime? DOM { get; set; }

        // Display helpers
        public string? PageName { get; set; }
        public string? PageUrl { get; set; }
    }

    public class AccessControlViewModel
    {
        public List<RoleModel> Roles { get; set; } = new();
        public List<UserModel> Users { get; set; } = new();
        public List<PageModel> Pages { get; set; } = new();
        public List<RolePageAccessModel> RoleAccess { get; set; } = new();
        public List<UserPageAccessModel> UserAccess { get; set; } = new();
        public int? SelectedRoleId { get; set; }
        public int? SelectedUserId { get; set; }
    }

    // ─── Banakhat Payment Schedule Item (for Outstanding Payments page) ───
    public class BanakhatPaymentScheduleItem
    {
        public int Id { get; set; }
        public int BanakhatId { get; set; }
        public int BookingId { get; set; }
        public decimal Amount { get; set; }
        public int DueDays { get; set; }
        public DateTime? DueDate { get; set; }
        public string? Description { get; set; }
        public int IsPaid { get; set; }
        public DateTime? PaidDate { get; set; }
        public string? StatusName { get; set; }
        public int? PaymentMasterId { get; set; }
        public DateTime? DOC { get; set; }

        // Display helpers
        public string? LeadName { get; set; }
        public string? LeadMobile { get; set; }
        public string? HouseNumber { get; set; }
        public string? ProjectName { get; set; }
    }

    // ─── Outstanding Payment Page ViewModel ───
    public class OutstandingPaymentPageViewModel
    {
        public List<BookingOrderModel> Orders { get; set; } = new();
        public List<PaymentModeModel> PaymentModes { get; set; } = new();
        public List<BanakhatPaymentScheduleItem> BanakhatSchedule { get; set; } = new();
        public int CompanyId { get; set; }
        public int? ProjectId { get; set; }
    }

    // ─── Media Type Master (matches DB table: media_type_master) ───
    public class MediaTypeModel
    {
        public int Id { get; set; }
        public string MediaTypeName { get; set; } = string.Empty;
        public string? Icon { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime? DOC { get; set; }
        public DateTime? DOM { get; set; }
    }

    // ─── Property Media (matches DB table: property_media) ───
    public class PropertyMediaModel
    {
        public int Id { get; set; }
        public int? CompanyId { get; set; }
        public int? ProjectId { get; set; }
        public int? PropertyId { get; set; }
        public int? MediaTypeId { get; set; }
        public string? FileName { get; set; }
        public string? FilePath { get; set; }
        public string? ThumbnailPath { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? VideoUrl { get; set; }
        public string? ExternalUrl { get; set; }
        public int SortOrder { get; set; }
        public bool IsFeatured { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime? DOC { get; set; }
        public DateTime? DOM { get; set; }

        // Display helpers
        public string? MediaTypeName { get; set; }
        public string? PropertyName { get; set; }
        public string? HouseNumber { get; set; }
    }

    // ─── Property Media Page ViewModel ───
    public class PropertyMediaPageViewModel
    {
        public List<PropertyMediaModel> MediaItems { get; set; } = new();
        public List<MediaTypeModel> MediaTypes { get; set; } = new();
        public List<HouseModel> Properties { get; set; } = new();
        public List<HouseTypeModel> HouseTypes { get; set; } = new();
        public int CompanyId { get; set; }
        public int? ProjectId { get; set; }
    }

    // ─── Notification Type ───
    public class NotificationTypeModel
    {
        public int Id { get; set; }
        public string? TypeName { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime? DOC { get; set; }
        public string? DOM { get; set; }
    }

    // ─── Notification ───
    public class NotificationModel
    {
        public int Id { get; set; }
        public int? UserId { get; set; }
        public string? Title { get; set; }
        public string? Message { get; set; }
        public int? TypeId { get; set; }
        public string? ActionUrl { get; set; }
        public int? IsRead { get; set; } = 0;
        public DateTime? DOC { get; set; }

        // Display helpers
        public string? TypeName { get; set; }
        public string? TimeAgo { get; set; }
    }

    // ─── Todo Priority Type ───
    public class TodoPriorityTypeModel
    {
        public int Id { get; set; }
        public string? TypeName { get; set; }
        public int? IsActive { get; set; }
        public DateTime? DOC { get; set; }
        public DateTime? DOM { get; set; }
    }

    // ─── Todo List ───
    public class TodoListModel
    {
        public int Id { get; set; }
        public int? UserId { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public int? PriorityId { get; set; }
        public DateTime? DueDate { get; set; }
        public bool? IsCompleted { get; set; }
        public DateTime? DOC { get; set; }
        public DateTime? DOM { get; set; }

        // Display properties
        public string? PriorityName { get; set; }
    }
}