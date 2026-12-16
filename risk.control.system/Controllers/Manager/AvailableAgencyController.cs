using AspNetCoreHero.ToastNotification.Abstractions;
using Hangfire;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using risk.control.system.AppConstant;
using risk.control.system.Helpers;
using risk.control.system.Models;
using risk.control.system.Services.AgencyAdmin;
using risk.control.system.Services.Common;
using risk.control.system.Services.Manager;
using SmartBreadcrumbs.Attributes;

namespace risk.control.system.Controllers.Manager
{
    [Breadcrumb("Manage Agency")]
    [Authorize(Roles = $"{MANAGER.DISPLAY_NAME}")]
    public class AvailableAgencyController(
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
            ILogger<AvailableAgencyController> logger) : Controller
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
        private readonly ILogger<AvailableAgencyController> _logger = logger;
        private readonly string _baseUrl = $"{httpContextAccessor?.HttpContext?.Request.Scheme}://{httpContextAccessor?.HttpContext?.Request.Host.ToUriComponent()}{httpContextAccessor?.HttpContext?.Request.PathBase.ToUriComponent()}";

        public IActionResult Index()
        {
            return RedirectToAction(nameof(Agencies));
        }

        [Breadcrumb("Available Agencies")]
        public async Task<IActionResult> Agencies()
        {
            var userEmail = User.Identity?.Name!;
            var model = await _agencyBulkUploadService.GetUploadTemplateUrlAsync(userEmail);
            return View(model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(25 * 1024 * 1024)]
        public async Task<IActionResult> Upload(IFormFile postedFile, CancellationToken cancellationToken)
        {
            var result = await _agencyBulkUploadService.UploadAsync(postedFile, User.Identity?.Name, cancellationToken);
            if (!result.IsSuccess)
            {
                var userEmail = User.Identity?.Name!;
                var model = await _agencyBulkUploadService.GetUploadTemplateUrlAsync(userEmail, result.ErrorMessage);
                return View(nameof(AvailableAgencyController.Agencies), model);
            }

            _notifyService.Success($"Successfully uploaded {result.UploadedAgencyCount} agencies.");
            return RedirectToAction(nameof(AvailableAgencyController.Agencies), ControllerName<AvailableAgencyController>.Name);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Agencies(List<string> vendors, string? remarks)
        {
            var userEmail = User.Identity?.Name!;

            // Basic validation stays in controller
            if (!ModelState.IsValid || vendors == null || vendors.Count == 0)
            {
                _notifyService.Error("No agency selected !!!");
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
            var (Success, Message) = await _companyAgencyService.SubmitEmpanelAgenciesAsync(userEmail, listOfAgencies, remarks);

            if (Success)
            {
                _backgroundJobClient.Enqueue(() => _caseNotificationService.NotifyEmpanelmentRequest(userEmail, _baseUrl));
                _notifyService.Custom(Message, 3, "green", "fas fa fa-bookmark");
            }
            else
            {
                _notifyService.Error(Message);
            }

            return RedirectToAction(nameof(Agencies));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EmpanelAgency(long vendorId, string? remarks)
        {
            var userEmail = User.Identity?.Name!;
            remarks = remarks?.Trim() ?? string.Empty;
            // Basic validation stays in controller
            if (!ModelState.IsValid)
            {
                _notifyService.Error("No agency selected !!!");
                return RedirectToAction(nameof(Agencies));
            }
            var (Success, Message) = await _companyAgencyService.SubmitEmpanelAgencyAsync(userEmail, vendorId, remarks);

            if (Success)
            {
                _backgroundJobClient.Enqueue(() => _caseNotificationService.NotifyEmpanelmentRequest(userEmail, _baseUrl));
                _notifyService.Custom(Message, 3, "green", "fas fa fa-bookmark");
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
        public async Task<IActionResult> Edit([ModelBinder(BinderType = typeof(EncryptedLongModelBinder))] long id)
        {
            var userEmail = HttpContext.User?.Identity?.Name!;
            try
            {
                if (!ModelState.IsValid)
                {
                    _errorNotifyService.ShowErrorNotification(ModelState);
                    return RedirectToAction(nameof(Agencies));
                }

                var vendor = await _manageAgencyService.GetVendorAsync(userEmail, id);
                if (vendor == null)
                {
                    _notifyService.Error("Error getting Agency. Try again.");
                    return RedirectToAction(nameof(Agencies));
                }
                var encryptedId = _encryptionService.ProtectId(id);

                ViewData["BreadcrumbNode"] = _navigationService.GetAgencyActionPath(encryptedId, ControllerName<AvailableAgencyController>.Name, "Available Agencies", "Edit Agency", nameof(Edit));

                return View(vendor);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting Agency Id {Id}. UserEmail {UserEmail}", id, userEmail);
                _notifyService.Error("Error getting Agency. Try again.");
                return RedirectToAction(nameof(Agencies));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long vendorId, Vendor model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    _notifyService.Error("Please correct the errors");
                    await _manageAgencyService.LoadModel(model);
                    return View(model);
                }

                var userEmail = HttpContext.User?.Identity?.Name!;

                var result = await _manageAgencyService.EditAsync(userEmail, model, _baseUrl);
                if (!result.Success)
                {
                    foreach (var error in result.Errors)
                        ModelState.AddModelError(error.Key, error.Value);

                    _errorNotifyService.ShowErrorNotification(ModelState);
                    await _manageAgencyService.LoadModel(model);
                    return View(model);
                }
                _notifyService.Custom($"Agency <b>{model.Email}</b> profile edited successfully.", 3, "orange", "fas fa-building");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error editing Agency Id {AgencyId}. UserEmail {UserEmail}", vendorId, User?.Identity?.Name);
                _notifyService.Error("Error editing Agency. Try again.");
            }
            var encryptedId = _encryptionService.ProtectId(vendorId);
            return RedirectToAction(nameof(Profile), ControllerName<AvailableAgencyController>.Name, new { id = encryptedId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete([ModelBinder(BinderType = typeof(EncryptedLongModelBinder))] long id)
        {
            if (id < 1)
                return BadRequest(new { message = "Invalid Agency Id." });

            var userEmail = User.Identity?.Name!;
            var (success, message) = await _manageAgencyService.SoftDeleteAgencyAsync(id, userEmail);

            if (!success)
            {
                // Check if it was a "Not Found" error vs a "Server Error"
                if (message.Contains("not found"))
                    return NotFound(new { message });

                return StatusCode(500, new { success = false, message });
            }

            return Ok(new { success = true, message });
        }
    }
}