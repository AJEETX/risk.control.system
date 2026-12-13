using AspNetCoreHero.ToastNotification.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using risk.control.system.AppConstant;
using risk.control.system.Controllers.Common;
using risk.control.system.Helpers;
using risk.control.system.Models.ViewModel;
using risk.control.system.Services.Common;
using SmartBreadcrumbs.Attributes;

namespace risk.control.system.Controllers.CompanyAdmin
{
    [Breadcrumb("Manage Agency")]
    [Authorize(Roles = $"{COMPANY_ADMIN.DISPLAY_NAME}")]
    public class PendingAgencyServiceController(
            IEncryptionService encryptionService,
            INavigationService navigationService,
            INotyfService notifyService) : Controller
    {
        private readonly IEncryptionService _encryptionService = encryptionService;
        private readonly INavigationService _navigationService = navigationService;
        private readonly INotyfService _notifyService = notifyService;

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Service([ModelBinder(BinderType = typeof(EncryptedLongModelBinder))] long id)
        {
            if (id <= 0)
            {
                _notifyService.Error("OOPS !!!..Contact Admin");
                return RedirectToAction(nameof(DashboardController.Index), ControllerName<DashboardController>.Name);
            }
            var model = new ServiceModel { Id = id };
            var encryptedId = _encryptionService.ProtectId(id);
            ViewData["BreadcrumbNode"] = _navigationService.GetAgencyServiceManagerPath(encryptedId, ControllerName<PendingAgencyServiceController>.Name, "Pending Agencies");
            return View(model);
        }
    }
}