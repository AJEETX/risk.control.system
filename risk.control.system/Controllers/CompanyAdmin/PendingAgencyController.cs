using AspNetCoreHero.ToastNotification.Abstractions;
using Hangfire;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using risk.control.system.AppConstant;
using risk.control.system.Services.AgencyAdmin;
using risk.control.system.Services.Common;
using risk.control.system.Services.Manager;
using SmartBreadcrumbs.Attributes;

namespace risk.control.system.Controllers.CompanyAdmin
{
    [Breadcrumb("Manage Agency")]
    [Authorize(Roles = $"{COMPANY_ADMIN.DISPLAY_NAME}")]
    public class PendingAgencyController(
            IManageAgencyService manageAgencyService,
            IEncryptionService encryptionService,
            IAgencyBulkUploadService agencyBulkUploadService,
            IErrorNotifyService errorNotifyService,
            INavigationService navigationService,
            INotyfService notifyService,
            ICompanyAgencyService companyAgencyService,
            ICaseNotificationService caseNotificationService,
            IBackgroundJobClient backgroundJobClient,
             IHttpContextAccessor httpContextAccessor,
            ILogger<PendingAgencyController> logger) : Controller
    {
        private readonly IEncryptionService _encryptionService = encryptionService;
        private readonly IAgencyBulkUploadService _agencyBulkUploadService = agencyBulkUploadService;
        private readonly IManageAgencyService _manageAgencyService = manageAgencyService;
        private readonly IErrorNotifyService _errorNotifyService = errorNotifyService;
        private readonly INavigationService _navigationService = navigationService;
        private readonly INotyfService _notifyService = notifyService;
        private readonly ICompanyAgencyService _companyAgencyService = companyAgencyService;
        private readonly ICaseNotificationService _caseNotificationService = caseNotificationService;
        private readonly IBackgroundJobClient _backgroundJobClient = backgroundJobClient;
        private readonly ILogger<PendingAgencyController> _logger = logger;
        private readonly string _baseUrl = $"{httpContextAccessor?.HttpContext?.Request.Scheme}://{httpContextAccessor?.HttpContext?.Request.Host.ToUriComponent()}{httpContextAccessor?.HttpContext?.Request.PathBase.ToUriComponent()}";

        public IActionResult Index()
        {
            return RedirectToAction(nameof(Agencies));
        }

        [Breadcrumb("Pending Agencies")]
        public async Task<IActionResult> Agencies()
        {
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Agencies(List<string> vendors, string actionType, string? remarks)
        {
            var userEmail = User.Identity?.Name!;
            remarks = remarks?.Trim(); // Trim the remarks to remove leading/trailing whitespace

            if (!ModelState.IsValid || vendors == null || vendors.Count == 0)
            {
                _notifyService.Error("No agency selected !!!");
                return RedirectToAction(nameof(Agencies));
            }

            if (!string.Equals(actionType, "Approved", StringComparison.OrdinalIgnoreCase) && !string.Equals(actionType, "Rejected", StringComparison.OrdinalIgnoreCase))
            {
                _notifyService.Error("Invalid action selected !!!");
                return RedirectToAction(nameof(Agencies));
            }

            var listOfAgencies = new List<long>();
            foreach (var vendor in vendors)
            {
                long agencyId = _encryptionService.UnprotectId(vendor);
                if (agencyId <= 0)
                {
                    _notifyService.Error("Invalid agency selected !!!");
                    return RedirectToAction(nameof(Agencies));
                }
                listOfAgencies.Add(agencyId);
            }

            var isReject = string.Equals(actionType, "Rejected", StringComparison.OrdinalIgnoreCase);

            var (Success, Message) = await _companyAgencyService.ActionAgenciesAsync(userEmail, listOfAgencies, isReject, remarks);
            _backgroundJobClient.Enqueue(() => _caseNotificationService.NotifyEmpanelmentActioned(userEmail, actionType, _baseUrl));
            if (Success)
            {

                var icon = isReject ? "fas fa-thumbs-down" : "fas fa-handshake";
                var color = isReject ? "red" : "green";
                _notifyService.Custom(Message, 3, color, icon);
            }
            else
            {
                _notifyService.Error(Message);
            }

            return RedirectToAction(nameof(Agencies));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EmpanelAgency(long vendorId, string actionType, string? remarks)
        {
            var userEmail = User.Identity?.Name!;
            remarks = remarks?.Trim() ?? string.Empty;
            // Basic validation stays in controller
            if (!ModelState.IsValid)
            {
                _notifyService.Error("No agency selected !!!");
                return RedirectToAction(nameof(Agencies));
            }
            if (!string.Equals(actionType, "Approved", StringComparison.OrdinalIgnoreCase) && !string.Equals(actionType, "Rejected", StringComparison.OrdinalIgnoreCase))
            {
                _notifyService.Error("Invalid action selected !!!");
                return RedirectToAction(nameof(Agencies));
            }

            var isReject = string.Equals(actionType, "Rejected", StringComparison.OrdinalIgnoreCase);

            var (Success, Message) = await _companyAgencyService.ActionAgencyAsync(userEmail, vendorId, isReject, remarks);
            _backgroundJobClient.Enqueue(() => _caseNotificationService.NotifyEmpanelmentActioned(userEmail, actionType, _baseUrl));
            if (Success)
            {

                var icon = isReject ? "fas fa-thumbs-down" : "fas fa-handshake";
                var color = isReject ? "red" : "green";
                _notifyService.Custom(Message, 3, color, icon);
            }
            else
            {
                _notifyService.Error(Message);
            }

            return RedirectToAction(nameof(Agencies));
        }

        [Breadcrumb("Agency Profile", FromAction = nameof(Agencies))]
        public async Task<IActionResult> Profile([ModelBinder(BinderType = typeof(EncryptedLongModelBinder))] long id)
        {
            var userEmail = HttpContext.User?.Identity?.Name;
            try
            {
                if (id <= 0)
                {
                    _notifyService.Error("Error getting Agency");
                    return RedirectToAction(nameof(Agencies));
                }

                var vendor = await _manageAgencyService.GetVendorDetailAsync(id);
                if (vendor == null)
                {
                    _notifyService.Error("Error getting Agency");
                    return RedirectToAction(nameof(Agencies));
                }

                return View(vendor);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting Agency Id {Id}. UserEmail {UserEmail}", id, userEmail);
                _notifyService.Error("Error getting Agency. Try again.");
                return RedirectToAction(nameof(Agencies));
            }
        }
    }
}