using System.Globalization;
using System.Net;

using Microsoft.EntityFrameworkCore;
using Microsoft.FeatureManagement;
using risk.control.system.AppConstant;
using risk.control.system.Helpers;
using risk.control.system.Models;
using risk.control.system.Services.Common;

namespace risk.control.system.Services.Company
{
    public interface ICompanyService
    {
        Task<object[]> GetCompanies();

        Task<(bool Success, Dictionary<string, string> Errors)> EditAsync(string userEmail, ClientCompany model, string portal_base_url);
    }

    internal class CompanyService(
            ISmsService smsService,
            IEncryptionService encryptionService,
            ApplicationDbContext context,
            IValidateImageService validateImageService,
            IPhoneService phoneService,
            IFeatureManager featureManager,
            IFileStorageService fileStorageService,
            IBase64FileService base64FileService) : ICompanyService
    {
        private readonly IEncryptionService _encryptionService = encryptionService;
        private readonly ISmsService _smsService = smsService;
        private readonly ApplicationDbContext _context = context;
        private readonly IValidateImageService _validateImageService = validateImageService;
        private readonly IPhoneService _phoneService = phoneService;
        private readonly IFeatureManager _featureManager = featureManager;
        private readonly IFileStorageService _fileStorageService = fileStorageService;
        private readonly IBase64FileService _base64FileService = base64FileService;

        public async Task<object[]> GetCompanies()
        {
            var companies = await _context.ClientCompany
                 .Where(v => !v.Deleted)
                 .Include(v => v.Country)
                 .Include(v => v.PinCode)
                 .Include(v => v.District)
                 .Include(v => v.State)
                 .OrderBy(o => o.Name)
                 .ToListAsync();

            var resultTasks = companies.Select(async u =>
            {
                var document = await _base64FileService.GetBase64FileAsync(u.DocumentUrl!, Applicationsettings.NO_IMAGE);
                return new
                {
                    Id = _encryptionService.ProtectId(u.ClientCompanyId),
                    Document = document,
                    Domain = u.Email,
                    Name = u.Name,
                    //Code = u.Code,
                    AgenticBaseUrl = u.AgenticBaseUrl,
                    Address = u.Addressline,
                    District = u.District!.Name,
                    State = u.State!.Code,
                    CountryCode = u.Country!.Code,
                    Country = u.Country.Name,
                    PinCode = $"{u.PinCode!.Name} - {u.PinCode.Code}",
                    Flag = "/flags/" + u.Country.Code.ToLower() + ".png",
                    Updated = u.Updated ?? u.Created,
                    Active = u.Status!.GetEnumDisplayName(),
                    UpdatedBy = u.UpdatedBy,
                    IsUpdated = u.IsUpdated,
                    LastModified = u.Updated
                };
            });

            var result = await Task.WhenAll(resultTasks);
            companies.ForEach(u => u.IsUpdated = false);
            await _context.SaveChangesAsync(null, false);
            return result;
        }

        public async Task<(bool Success, Dictionary<string, string> Errors)> EditAsync(string userEmail, ClientCompany model, string portal_base_url)
        {
            var errors = new Dictionary<string, string>();
            if (model.Document != null)
            {
                _validateImageService.ValidateImage(model.Document, errors);
                if (errors.Any())
                    return (false, errors);
            }

            var companyUser = await _context.ApplicationUser.FirstOrDefaultAsync(c => c.Email == userEmail);

            if (companyUser == null)
            {
                errors[nameof(ApplicationUser.Email)] = "User not found.";
                return (false, errors);
            }
            var company = await _context.ClientCompany.Include(c => c.Country).FirstOrDefaultAsync(c => c.ClientCompanyId == companyUser.ClientCompanyId);

            if (company == null)
            {
                errors[nameof(ClientCompany.Email)] = "Company not found.";
                return (false, errors);
            }
            if (model.Document != null)
            {
                await UpdateDocumentAsync(company, model);
            }
            ApplyCompanyChanges(company, model, userEmail);

            _context.ClientCompany.Update(company);
            await _context.SaveChangesAsync(null, false);

            return (true, null!);
        }

        private async Task UpdateDocumentAsync(ClientCompany company, ClientCompany model)
        {
            var (fileName, relativePath) = await _fileStorageService.SaveAsync(model.Document!, model.Email, "user");

            company.DocumentUrl = relativePath;
            company.DocumentImageExtension = Path.GetExtension(fileName);
        }

        private static void ApplyCompanyChanges(ClientCompany company, ClientCompany model, string email)
        {
            company.CountryId = model.SelectedCountryId;
            company.StateId = model.SelectedStateId;
            company.DistrictId = model.SelectedDistrictId;
            company.PinCodeId = model.SelectedPincodeId;
            company.AgenticBaseUrl = model.AgenticBaseUrl.Trim();

            var textInfo = CultureInfo.CurrentCulture.TextInfo;
            company.Name = WebUtility.HtmlEncode(textInfo.ToTitleCase(model.Name.ToLower()));

            company.Branch = WebUtility.HtmlEncode(model.Branch);
            company.BankName = WebUtility.HtmlEncode(model.BankName);
            company.BankAccountNumber = WebUtility.HtmlEncode(model.BankAccountNumber);
            company.IFSCCode = WebUtility.HtmlEncode(model.IFSCCode!.ToUpper());
            company.Addressline = WebUtility.HtmlEncode(model.Addressline);

            company.Updated = DateTime.UtcNow;
            company.UpdatedBy = email;
        }
    }
}