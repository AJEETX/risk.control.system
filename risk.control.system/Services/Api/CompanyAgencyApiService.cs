using Microsoft.EntityFrameworkCore;
using risk.control.system.AppConstant;
using risk.control.system.Helpers;
using risk.control.system.Models;
using risk.control.system.Services.Common;

namespace risk.control.system.Services.Api
{
    public interface ICompanyAgencyApiService
    {
        Task<object[]> GetAllEmpanelledAgenciesAsync(string userEmail);

        Task<object[]> GetEmpanelledAgency(string userEmail, long caseId);
        Task<object[]> GetEmpanelledAgencyNew(string userEmail, long caseId);

        Task<object[]> GetAvailableAgencies(string userEmail);
        Task<object[]> GetPendingAgencies(string userEmail);
    }

    internal class CompanyAgencyApiService(
        IEncryptionService encryptionService,
        IDbContextFactory<ApplicationDbContext> contextFactory,
        IBase64FileService base64FileService) : ICompanyAgencyApiService
    {
        private readonly IEncryptionService _encryptionService = encryptionService;
        private readonly IDbContextFactory<ApplicationDbContext> _contextFactory = contextFactory;
        private readonly IBase64FileService _base64FileService = base64FileService;

        public async Task<object[]> GetAllEmpanelledAgenciesAsync(string userEmail)
        {
            var statuses = GetValidStatuses();
            await using var _context = _contextFactory.CreateDbContext();
            var claimsCases = await _context.Investigations.AsNoTracking().Where(c => c.AssignedToAgency && !c.Deleted && c.VendorId.HasValue && statuses.Contains(c.SubStatus)).ToListAsync(); ;
            var companyUser = await _context.ApplicationUser.AsNoTracking().FirstOrDefaultAsync(c => c.Email == userEmail);
            var company = await _context.ClientCompany
                .Include(c => c.EmpanelledVendors).ThenInclude(v => v.State)
                .Include(c => c.EmpanelledVendors).ThenInclude(v => v.District)
                .Include(c => c.EmpanelledVendors).ThenInclude(v => v.Country)
                .Include(c => c.EmpanelledVendors).ThenInclude(v => v.PinCode)
                .Include(c => c.EmpanelledVendors).ThenInclude(v => v.Ratings)
                .FirstOrDefaultAsync(c => c.ClientCompanyId == companyUser!.ClientCompanyId!.Value);
            if (company == null) return Array.Empty<object>();
            var vendorTasks = company.EmpanelledVendors.Where(v => v.EmpanelStatus == EmpanelStatus.APPROVED && !v.Deleted).OrderByDescending(u => u.Updated).ThenBy(u => u.Name).Select(v => MapVendor(v, companyUser!, claimsCases));
            var result = await Task.WhenAll(vendorTasks);
            ResetVendorUpdateFlags(company.EmpanelledVendors);
            await _context.SaveChangesAsync(null, false);
            return result;
        }

        public async Task<object[]> GetAvailableAgencies(string userEmail)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            var companyUser = await _context.ApplicationUser.AsNoTracking().FirstOrDefaultAsync(c => c.Email == userEmail);
            var company = await _context.ClientCompany.AsNoTracking().Include(c => c.EmpanelledVendors).FirstOrDefaultAsync(c => c.ClientCompanyId == companyUser!.ClientCompanyId);

            var availableVendors = await _context.Vendor
                .Where(v => (v.EmpanelStatus == EmpanelStatus.CREATED || v.EmpanelStatus == EmpanelStatus.REJECTED || v.EmpanelStatus == EmpanelStatus.DEPANELED) &&
                !company!.EmpanelledVendors.Contains(v) && !v.Deleted && v.CountryId == company.CountryId)
                .Include(v => v.ApplicationUser).Include(v => v.Country).Include(v => v.PinCode).Include(v => v.District).Include(v => v.State).Include(v => v.VendorInvestigationServiceTypes)
                .OrderByDescending(u => u.Updated).ThenBy(u => u.Name).ToListAsync();
            var result =
                availableVendors?.Select(async u =>
                {
                    var documentImage = await _base64FileService.GetBase64FileAsync(u.DocumentUrl!, Applicationsettings.NO_IMAGE);
                    return new
                    {
                        Id = _encryptionService.ProtectId(u.VendorId),
                        Document = documentImage,
                        Domain = u.Email,
                        Name = u.Name,
                        Address = u.Addressline,
                        District = u.District!.Name,
                        State = u.State!.Name,
                        PinCode = $"{u.PinCode!.Name} - {u.PinCode.Code}",
                        Country = u.Country!.Code,
                        Flag = "/flags/" + u.Country.Code.ToLower() + ".png",
                        Updated = u.Updated.HasValue ? u.Updated.Value : u.Created,
                        UpdateBy = u.UpdatedBy,
                        Status = u.Status == VendorStatus.ACTIVE,
                        EmpanelStatus = u.EmpanelStatus.GetEnumDisplayName(),
                        ActionRemarks = u.ActionRemarks,
                        CanOnboard = u.VendorInvestigationServiceTypes != null &&
                        u.ApplicationUser != null &&
                        u.ApplicationUser.Count > 0 &&
                        u.VendorInvestigationServiceTypes.Count > 0,
                        VendorName = u.Email,
                        IsUpdated = u.IsUpdated,
                        LastModified = u.Updated,
                        Deletable = u.CreatedUser == userEmail
                    };
                });
            var awaitedResult = await Task.WhenAll(result!);
            availableVendors?.ToList().ForEach(u => u.IsUpdated = false);
            await _context.SaveChangesAsync(null, false);
            return awaitedResult;
        }
        public async Task<object[]> GetPendingAgencies(string userEmail)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            var companyUser = await _context.ApplicationUser.AsNoTracking().FirstOrDefaultAsync(c => c.Email == userEmail);
            var company = await _context.ClientCompany.AsNoTracking().Include(c => c.EmpanelledVendors).FirstOrDefaultAsync(c => c.ClientCompanyId == companyUser!.ClientCompanyId);

            var pendingVendors = await _context.Vendor
                .Where(v => (v.EmpanelStatus == EmpanelStatus.PENDING) && company!.EmpanelledVendors.Contains(v) && !v.Deleted && v.CountryId == company.CountryId)
                .Include(v => v.ApplicationUser).Include(v => v.Country).Include(v => v.PinCode).Include(v => v.District).Include(v => v.State).Include(v => v.VendorInvestigationServiceTypes)
                .OrderByDescending(u => u.Updated).ThenBy(u => u.Name).ToListAsync();
            var result =
                pendingVendors?.Select(async u =>
                {
                    var documentImage = await _base64FileService.GetBase64FileAsync(u.DocumentUrl!, Applicationsettings.NO_IMAGE);
                    return new
                    {
                        Id = _encryptionService.ProtectId(u.VendorId),
                        Document = documentImage,
                        Domain = u.Email,
                        Name = u.Name,
                        Address = u.Addressline,
                        District = u.District!.Name,
                        State = u.State!.Name,
                        PinCode = $"{u.PinCode!.Name} - {u.PinCode.Code}",
                        Country = u.Country!.Code,
                        Flag = "/flags/" + u.Country.Code.ToLower() + ".png",
                        Updated = u.Updated.HasValue ? u.Updated.Value : u.Created,
                        UpdateBy = u.UpdatedBy,
                        Status = u.Status == VendorStatus.ACTIVE,
                        EmpanelStatus = u.EmpanelStatus,
                        CanOnboard = u.VendorInvestigationServiceTypes != null &&
                        u.ApplicationUser != null &&
                        u.ApplicationUser.Count > 0 &&
                        u.VendorInvestigationServiceTypes.Count > 0,
                        VendorName = u.Email,
                        IsUpdated = u.IsUpdated,
                        LastModified = u.Updated,
                        Deletable = u.CreatedUser == userEmail
                    };
                });
            var awaitedResult = await Task.WhenAll(result!);
            pendingVendors?.ToList().ForEach(u => u.IsUpdated = false);
            await _context.SaveChangesAsync(null, false);
            return awaitedResult;
        }
        public async Task<object[]> GetEmpanelledAgency(string userEmail, long caseId)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            var claimsCases = await _context.Investigations.AsNoTracking().Where(c => c.AssignedToAgency && !c.Deleted && c.VendorId.HasValue && GetValidStatuses().Contains(c.SubStatus)).ToListAsync();
            var companyUser = await _context.ApplicationUser.AsNoTracking().FirstOrDefaultAsync(c => c.Email == userEmail);
            var company = await _context.ClientCompany.AsNoTracking().Include(c => c.EmpanelledVendors).ThenInclude(v => v.State)
                .Include(c => c.EmpanelledVendors).ThenInclude(v => v.District).Include(c => c.EmpanelledVendors).ThenInclude(v => v.Country)
                .Include(c => c.EmpanelledVendors).ThenInclude(v => v.PinCode).Include(c => c.EmpanelledVendors).ThenInclude(v => v.Ratings)
                .FirstOrDefaultAsync(c => c.ClientCompanyId == companyUser!.ClientCompanyId);
            if (company == null)
            {
                return null!;
            }
            var result = company.EmpanelledVendors?.Where(v => !v.Deleted && v.Status == VendorStatus.ACTIVE && v.EmpanelStatus == EmpanelStatus.APPROVED)
                .OrderByDescending(u => u.Updated)
                .ThenBy(u => u.Name)
                .Select(async u =>
                {
                    var hasService = GetPinCodeAndServiceForTheCase(caseId, u.VendorId);
                    var document = _base64FileService.GetBase64FileAsync(u.DocumentUrl!, Applicationsettings.NO_IMAGE);
                    await Task.WhenAll(document, hasService);
                    return new
                    {
                        Id = _encryptionService.ProtectId(u.VendorId),
                        Document = await document,
                        Domain = u.Email,
                        Name = u.Name,
                        Address = $"{u.Addressline}",
                        District = u.District!.Name,
                        State = u.State!.Code,
                        Country = u.Country!.Name,
                        CountryCode = u.Country.Code,
                        PinCode = $"{u.PinCode!.Name} - {u.PinCode.Code}",
                        Flag = $"/flags/{u.Country.Code.ToLower()}.png",
                        Updated = u.Updated.HasValue ? u.Updated.Value : u.Created,
                        UpdateBy = u.UpdatedBy,
                        CaseCount = claimsCases.Count(c => c.VendorId == u.VendorId),
                        RateCount = u.RateCount,
                        RateTotal = u.RateTotal,
                        RawAddress = $"{u.Addressline}, {u.District.Name}, {u.State.Code}, {u.Country.Code}",
                        IsUpdated = u.IsUpdated,
                        LastModified = u.Updated,
                        HasService = await hasService
                    };
                });
            var awaitedResults = await Task.WhenAll(result!);
            company.EmpanelledVendors?.ToList().ForEach(u => u.IsUpdated = false);
            await _context.SaveChangesAsync(null, false);
            return awaitedResults;
        }

        public async Task<object[]> GetEmpanelledAgencyNew(string userEmail, long caseId)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            var claimsCases = await _context.SubmittedForms.AsNoTracking().Where(c => c.AssignedToAgency && !c.Deleted && c.VendorId.HasValue && GetValidStatuses().Contains(c.Status)).ToListAsync();
            var companyUser = await _context.ApplicationUser.AsNoTracking().FirstOrDefaultAsync(c => c.Email == userEmail);
            var company = await _context.ClientCompany.AsNoTracking().Include(c => c.EmpanelledVendors).ThenInclude(v => v.State)
                .Include(c => c.EmpanelledVendors).ThenInclude(v => v.District).Include(c => c.EmpanelledVendors).ThenInclude(v => v.Country)
                .Include(c => c.EmpanelledVendors).ThenInclude(v => v.PinCode).Include(c => c.EmpanelledVendors).ThenInclude(v => v.Ratings)
                .FirstOrDefaultAsync(c => c.ClientCompanyId == companyUser!.ClientCompanyId);
            if (company == null)
            {
                return null!;
            }
            var result = company.EmpanelledVendors?.Where(v => !v.Deleted && v.Status == VendorStatus.ACTIVE)
                .OrderByDescending(u => u.Updated)
                .ThenBy(u => u.Name)
                .Select(async u =>
                {
                    var hasService = GetPinCodeAndAgencyServiceForTheCase(caseId, u.VendorId);
                    var document = _base64FileService.GetBase64FileAsync(u.DocumentUrl!, Applicationsettings.NO_IMAGE);
                    await Task.WhenAll(document, hasService);
                    return new
                    {
                        Id = u.VendorId,
                        Document = await document,
                        Domain = u.Email,
                        Name = u.Name,
                        Address = $"{u.Addressline}",
                        District = u.District!.Name,
                        State = u.State!.Code,
                        Country = u.Country!.Name,
                        CountryCode = u.Country.Code,
                        PinCode = $"{u.PinCode!.Name} - {u.PinCode.Code}",
                        Flag = $"/flags/{u.Country.Code.ToLower()}.png",
                        Updated = u.Updated.HasValue ? u.Updated.Value : u.Created,
                        UpdateBy = u.UpdatedBy,
                        CaseCount = claimsCases.Count(c => c.VendorId == u.VendorId),
                        RateCount = u.RateCount,
                        RateTotal = u.RateTotal,
                        RawAddress = $"{u.Addressline}, {u.District.Name}, {u.State.Code}, {u.Country.Code}",
                        IsUpdated = u.IsUpdated,
                        LastModified = u.Updated,
                        HasService = await hasService
                    };
                });
            var awaitedResults = await Task.WhenAll(result!);
            company.EmpanelledVendors?.ToList().ForEach(u => u.IsUpdated = false);
            await _context.SaveChangesAsync(null, false);
            return awaitedResults;
        }

        private static string[] GetValidStatuses() => new[]
            {
            CONSTANTS.CASE_STATUS.CASE_SUBSTATUS.ALLOCATED_TO_VENDOR,
            CONSTANTS.CASE_STATUS.CASE_SUBSTATUS.ASSIGNED_TO_AGENT,
            CONSTANTS.CASE_STATUS.CASE_SUBSTATUS.SUBMITTED_TO_SUPERVISOR,
            CONSTANTS.CASE_STATUS.CASE_SUBSTATUS.REQUESTED_BY_ASSESSOR
            };

        private async Task<bool> GetPinCodeAndAgencyServiceForTheCase(long caseId, long vendorId)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            var selectedCase = await _context.SubmittedForms.AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == caseId);

            //long? countryId;
            //long? stateId;
            //long? districtId;

            //countryId = selectedCase.BeneficiaryDetail!.CountryId;
            //stateId = selectedCase.BeneficiaryDetail.StateId;
            //districtId = selectedCase.BeneficiaryDetail.DistrictId;

            //var vendor = await _context.Vendor.AsNoTracking()
            //    .Include(v => v.VendorInvestigationServiceTypes)
            //    .FirstOrDefaultAsync(v => v.VendorId == vendorId);

            //var hasService = vendor!.VendorInvestigationServiceTypes!
            //    .Any(v => v.InsuranceType == selectedCase!.InsuranceType &&
            //                (
            //                v.DistrictId == 0 ||
            //                v.DistrictId == null ||
            //                v.DistrictId == districtId
            //                ) &&
            //                v.StateId == stateId &&
            //                v.CountryId == countryId
            //                );
            //return hasService;
            return true;
        }
        private async Task<bool> GetPinCodeAndServiceForTheCase(long caseId, long vendorId)
        {
            await using var _context = await _contextFactory.CreateDbContextAsync();
            var selectedCase = await _context.Investigations.AsNoTracking()
                .Include(p => p.PolicyDetail)
                .Include(p => p.CustomerDetail)
                .Include(p => p.BeneficiaryDetail)
                .FirstOrDefaultAsync(c => c.Id == caseId);

            var serviceType = selectedCase!.PolicyDetail!.InvestigationServiceTypeId;

            long? countryId;
            long? stateId;
            long? districtId;

            if (selectedCase.PolicyDetail.InsuranceType == InsuranceType.UNDERWRITING)
            {
                countryId = selectedCase.CustomerDetail!.CountryId;
                stateId = selectedCase.CustomerDetail.StateId;
                districtId = selectedCase.CustomerDetail.DistrictId;
            }
            else
            {
                countryId = selectedCase.BeneficiaryDetail!.CountryId;
                stateId = selectedCase.BeneficiaryDetail.StateId;
                districtId = selectedCase.BeneficiaryDetail.DistrictId;
            }

            var vendor = await _context.Vendor.AsNoTracking()
                .Include(v => v.VendorInvestigationServiceTypes)
                .FirstOrDefaultAsync(v => v.VendorId == vendorId);

            var hasService = vendor!.VendorInvestigationServiceTypes!
                .Any(v => v.InvestigationServiceTypeId == serviceType &&
                    v.InsuranceType == selectedCase.PolicyDetail.InsuranceType &&
                            (
                            v.DistrictId == 0 ||
                            v.DistrictId == null ||
                            v.DistrictId == districtId
                            ) &&
                            v.StateId == stateId &&
                            v.CountryId == countryId
                            );
            return hasService;
        }

        private async Task<object> MapVendor(Vendor u, ApplicationUser companyUser, List<InvestigationTask> caseTasks)
        {
            var document = await _base64FileService.GetBase64FileAsync(u.DocumentUrl!, Applicationsettings.NO_IMAGE);
            return new
            {
                Id = _encryptionService.ProtectId(u.VendorId),
                Document = document,
                Domain = GetDomain(u, companyUser),
                Name = u.Name,
                Address = u.Addressline,
                District = u.District!.Name,
                StateCode = u.State!.Code,
                State = u.State!.Name,
                Active = u.Status!.Value,
                EmpanelStatus = u.EmpanelStatus,
                CountryCode = u.Country!.Code,
                PinCode = $"{u.PinCode!.Name} - {u.PinCode.Code}",
                Country = u.Country.Name,
                Flag = $"/flags/{u.Country.Code.ToLower()}.png",
                Updated = (u.Updated ?? u.Created),
                UpdateBy = u.UpdatedBy,
                CaseCount = caseTasks.Count(c => c.VendorId == u.VendorId),
                RateCount = u.RateCount,
                RateTotal = u.RateTotal,
                RawAddress = $"{u.Addressline}, {u.District.Name}, {u.State.Code}, {u.Country.Code}",
                IsUpdated = u.IsUpdated,
                LastModified = u.Updated
            };
        }

        private static string GetDomain(Vendor u, ApplicationUser user) =>
            user.Role == AppRoles.COMPANY_ADMIN
                ? $"<a href='/Company/AgencyDetail/{u.VendorId}'>{u.Email}</a>"
                : u.Email;

        private static void ResetVendorUpdateFlags(IEnumerable<Vendor> vendors)
        {
            foreach (var vendor in vendors)
                vendor.IsUpdated = false;
        }
    }
}