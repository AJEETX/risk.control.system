using AspNetCoreHero.ToastNotification.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using risk.control.system.AppConstant;
using risk.control.system.Helpers;
using risk.control.system.Models.ViewModel;
using risk.control.system.Services.Common;
using SmartBreadcrumbs.Attributes;

namespace risk.control.system.Controllers.CompanyAdmin
{
    [Breadcrumb("Manage Agency")]
    [Authorize(Roles = $"{COMPANY_ADMIN.DISPLAY_NAME}")]
    public class PendingAgencyUserController(
            IEncryptionService encryptionService,
            INotyfService notifyService,
            INavigationService navigationService) : Controller
    {
        private readonly IEncryptionService _encryptionService = encryptionService;
        private readonly INotyfService _notifyService = notifyService;
        private readonly INavigationService _navigationService = navigationService;

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Users([ModelBinder(BinderType = typeof(EncryptedLongModelBinder))] long id)
        {
            var model = new ServiceModel
            {
                Id = id
            };
            var encryptedId = _encryptionService.ProtectId(id);

            ViewData["BreadcrumbNode"] = _navigationService.GetAgencyUserManagerPath(encryptedId, ControllerName<PendingAgencyController>.Name, "Pending Agencies");

            return View(model);
        }
    }
}