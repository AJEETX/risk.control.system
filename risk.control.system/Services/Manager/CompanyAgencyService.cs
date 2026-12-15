using Microsoft.EntityFrameworkCore;
using risk.control.system.Models;

namespace risk.control.system.Services.Manager
{
    public interface ICompanyAgencyService
    {
        Task<(bool Success, string Message)> SubmitEmpanelAgenciesAsync(string userEmail, List<long> vendorIds, string? remarks);
        Task<(bool Success, string Message)> SubmitEmpanelAgencyAsync(string userEmail, long vendorId, string? remarks);
        Task<(bool Success, string Message)> ActionAgenciesAsync(string userEmail, List<long> vendorIds, bool isReject, string? remarks);
        Task<(bool Success, string Message)> ActionAgencyAsync(string userEmail, long vendorId, bool isReject, string? remarks);

        Task<(bool Success, string Message)> DepanelAgenciesAsync(string userEmail, List<long> vendorIds, string? remarks);
        Task<(bool Success, string Message)> DepanelAgencyAsync(string userEmail, long vendorId, string? remarks);
    }

    internal class CompanyAgencyService(ApplicationDbContext context, ILogger<CompanyAgencyService> logger) : ICompanyAgencyService
    {
        private readonly ApplicationDbContext _context = context;
        private readonly ILogger<CompanyAgencyService> _logger = logger;

        public async Task<(bool Success, string Message)> SubmitEmpanelAgenciesAsync(string userEmail, List<long> vendorIds, string? remarks)
        {
            try
            {
                if (vendorIds?.Any() != true)
                    return (false, "No agency selected !!!");

                var companyUser = await _context.ApplicationUser.AsNoTracking().FirstOrDefaultAsync(c => c.Email == userEmail);

                if (companyUser == null)
                    return (false, "User Not Found");

                var company = await _context.ClientCompany.Include(c => c.EmpanelledVendors).FirstOrDefaultAsync(c => c.ClientCompanyId == companyUser.ClientCompanyId);

                if (company == null)
                    return (false, "Company Not Found");

                var vendorsToEmpanel = await _context.Vendor.Where(v => vendorIds.Contains(v.VendorId)).ToListAsync();

                var newVendors = vendorsToEmpanel.Where(v => !company.EmpanelledVendors.Any(existing => existing.VendorId == v.VendorId)).ToList();

                if (newVendors.Any())
                {
                    foreach (var vendor in newVendors)
                    {
                        vendor.ActionRemarks = remarks?.Trim() ?? string.Empty; // Set the remarks for the empanelled agency
                        vendor.IsUpdated = true;
                        vendor.Updated = DateTime.UtcNow;
                        vendor.EmpanelStatus = EmpanelStatus.PENDING; // Set the empanel status to PENDING when empaneling
                    }
                    company.EmpanelledVendors.AddRange(newVendors);
                    company.Updated = DateTime.UtcNow;
                    company.UpdatedBy = userEmail;

                    _context.ClientCompany.Update(company);
                    await _context.SaveChangesAsync();
                }

                return (true, $"<b>{newVendors.Count}</b> Agency(s) submitted for empanelment successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error empanelling agencies for user {UserEmail}", userEmail);
                return (false, "An internal error occurred while empanelling agencies.");
            }
        }
        public async Task<(bool Success, string Message)> SubmitEmpanelAgencyAsync(string userEmail, long vendorId, string? remarks)
        {
            try
            {
                if (vendorId <= 0)
                    return (false, "Invalid agency selected !!!");

                var companyUser = await _context.ApplicationUser.AsNoTracking().FirstOrDefaultAsync(c => c.Email == userEmail);

                if (companyUser == null)
                    return (false, "User Not Found");

                var company = await _context.ClientCompany.Include(c => c.EmpanelledVendors).FirstOrDefaultAsync(c => c.ClientCompanyId == companyUser.ClientCompanyId);

                if (company == null)
                    return (false, "Company Not Found");

                var vendorToEmpanel = await _context.Vendor.FirstOrDefaultAsync(v => v.VendorId == vendorId);

                if (vendorToEmpanel == null)
                    return (false, "Agency Not Found");

                vendorToEmpanel.ActionRemarks = remarks?.Trim() ?? string.Empty; // Set the remarks for the empanelled agency
                vendorToEmpanel!.IsUpdated = true;
                vendorToEmpanel.Updated = DateTime.UtcNow;
                vendorToEmpanel.EmpanelStatus = EmpanelStatus.PENDING; // Set the empanel status to PENDING when empaneling
                company.EmpanelledVendors.Add(vendorToEmpanel);
                company.Updated = DateTime.UtcNow;
                company.UpdatedBy = userEmail;

                _context.ClientCompany.Update(company);
                await _context.SaveChangesAsync();

                return (true, $"<b>{vendorToEmpanel.Email}</b> Agency submitted for empanelment successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error empanelling agency {VendorId} for user {UserEmail}", vendorId, userEmail);
                return (false, "An internal error occurred while empanelling agency.");
            }
        }

        public async Task<(bool Success, string Message)> ActionAgenciesAsync(string userEmail, List<long> vendorIds, bool isReject, string? remarks)
        {
            try
            {
                if (vendorIds?.Any() != true)
                    return (false, "No agency selected !!!");

                var companyUser = await _context.ApplicationUser.AsNoTracking().FirstOrDefaultAsync(c => c.Email == userEmail);

                if (companyUser == null)
                    return (false, "User Not Found");

                var company = await _context.ClientCompany.Include(c => c.EmpanelledVendors).FirstOrDefaultAsync(c => c.ClientCompanyId == companyUser.ClientCompanyId);

                if (company == null)
                    return (false, "Company Not Found");

                var vendorsToAction = await _context.Vendor.Where(v => vendorIds.Contains(v.VendorId) && v.EmpanelStatus == EmpanelStatus.PENDING).ToListAsync();

                if (vendorsToAction.Any())
                {
                    if (isReject)
                    {
                        foreach (var vendor in vendorsToAction)
                        {
                            vendor.IsUpdated = true;
                            vendor.Updated = DateTime.UtcNow;
                            vendor.EmpanelStatus = EmpanelStatus.REJECTED; // Set the empanel status to REJECTED when rejecting
                            vendor.ActionRemarks = remarks; // Set the remarks for the rejected agency
                            company.EmpanelledVendors.Remove(vendor);
                        }
                    }
                    else
                    {
                        foreach (var vendor in vendorsToAction)
                        {
                            vendor.IsUpdated = true;
                            vendor.Updated = DateTime.UtcNow;
                            vendor.EmpanelStatus = EmpanelStatus.APPROVED; // Set the empanel status based on the action
                            vendor.ActionRemarks = remarks; // Set the remarks for the approved agency
                        }
                    }

                    company.Updated = DateTime.UtcNow;
                    company.UpdatedBy = userEmail;

                    _context.ClientCompany.Update(company);
                    await _context.SaveChangesAsync();
                }

                return (true, $"<b>{vendorsToAction.Count}</b> Agency(s) {(isReject ? "rejected" : "empanelled")} successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error {Action} agencies for user {UserEmail}", isReject ? "rejecting" : "empanelling", userEmail);
                return (false, "An internal error occurred while {Action} agencies.".Replace("{Action}", isReject ? "rejecting" : "empanelling"));
            }
        }
        public async Task<(bool Success, string Message)> ActionAgencyAsync(string userEmail, long vendorId, bool isReject, string? remarks)
        {
            try
            {
                if (vendorId < 1)
                    return (false, "Invalid agency selected !!!");

                var companyUser = await _context.ApplicationUser.AsNoTracking().FirstOrDefaultAsync(c => c.Email == userEmail);

                if (companyUser == null)
                    return (false, "User Not Found");

                var company = await _context.ClientCompany.Include(c => c.EmpanelledVendors).FirstOrDefaultAsync(c => c.ClientCompanyId == companyUser.ClientCompanyId);

                if (company == null)
                    return (false, "Company Not Found");

                var agencyToAction = await _context.Vendor.FirstOrDefaultAsync(v => v.VendorId == vendorId && v.EmpanelStatus == EmpanelStatus.PENDING);
                if (agencyToAction == null)
                {
                    return (false, "Invalid agency selected !!!");
                }
                if (isReject)
                {
                    agencyToAction.EmpanelStatus = EmpanelStatus.REJECTED; // Set the empanel status to REJECTED when rejecting
                    company.EmpanelledVendors.Remove(agencyToAction);
                }
                else
                {
                    agencyToAction.EmpanelStatus = EmpanelStatus.APPROVED; // Set the empanel status based on the action
                }
                agencyToAction.ActionRemarks = remarks; // Set the remarks for the approved agency
                agencyToAction.IsUpdated = true;
                agencyToAction.Updated = DateTime.UtcNow;
                agencyToAction.ActionRemarks = remarks; // Set the remarks for the rejected agency

                company.Updated = DateTime.UtcNow;
                company.UpdatedBy = userEmail;

                _context.ClientCompany.Update(company);
                await _context.SaveChangesAsync();

                return (true, $"<b>{agencyToAction.Name}</b> Agency {(isReject ? "rejected" : "empanelled")} successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error {Action} agencies for user {UserEmail}", isReject ? "rejecting" : "empanelling", userEmail);
                return (false, "An internal error occurred while {Action} agencies.".Replace("{Action}", isReject ? "rejecting" : "empanelling"));
            }
        }

        public async Task<(bool Success, string Message)> DepanelAgenciesAsync(string userEmail, List<long> vendorIds, string? remarks)
        {
            try
            {
                if (vendorIds?.Any() != true)
                    return (false, "No agency selected !!!");
                var companyUser = await _context.ApplicationUser.AsNoTracking().FirstOrDefaultAsync(c => c.Email == userEmail);
                if (companyUser == null)
                    return (false, "User Not Found.");
                var company = await _context.ClientCompany.Include(c => c.EmpanelledVendors).FirstOrDefaultAsync(c => c.ClientCompanyId == companyUser.ClientCompanyId);
                if (company == null)
                    return (false, "Company Not Found.");
                var agenciesToDepanel = company.EmpanelledVendors.Where(v => v.EmpanelStatus == EmpanelStatus.APPROVED && vendorIds.Contains(v.VendorId)).ToList();
                if (agenciesToDepanel.Count == 0)
                    return (false, "None of the selected agencies are currently empanelled.");
                foreach (var agency in agenciesToDepanel)
                {
                    company.EmpanelledVendors.Remove(agency);
                    agency.IsUpdated = true;
                    agency.UpdatedBy = userEmail;
                    agency.Updated = DateTime.UtcNow;
                    agency.EmpanelStatus = EmpanelStatus.DEPANELED; // Set the empanel status to DEPANELED when depaneling
                    agency.ActionRemarks = remarks; // Set the remarks for the depanelled agency
                }
                company.Updated = DateTime.UtcNow;
                company.UpdatedBy = userEmail;
                _context.ClientCompany.Update(company);
                await _context.SaveChangesAsync();

                return (true, $"<b>{agenciesToDepanel.Count}</b> Agency(s) De-panelled successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred depanelling Agencies for {UserEmail}", userEmail);
                return (false, "Error occurred while removing agencies. Try again.");
            }
        }
        public async Task<(bool Success, string Message)> DepanelAgencyAsync(string userEmail, long vendorId, string? remarks)
        {
            try
            {
                if (vendorId < 1)
                    return (false, "No agency selected !!!");
                var companyUser = await _context.ApplicationUser.AsNoTracking().FirstOrDefaultAsync(c => c.Email == userEmail);
                if (companyUser == null)
                    return (false, "User Not Found.");
                var company = await _context.ClientCompany.Include(c => c.EmpanelledVendors).FirstOrDefaultAsync(c => c.ClientCompanyId == companyUser.ClientCompanyId);
                if (company == null)
                    return (false, "Company Not Found.");
                var agencyToDepanel = company.EmpanelledVendors.FirstOrDefault(v => v.EmpanelStatus == EmpanelStatus.APPROVED && v.VendorId == vendorId);
                if (agencyToDepanel == null)
                    return (false, "None of the selected agencies are currently empanelled.");
                company.EmpanelledVendors.Remove(agencyToDepanel);
                agencyToDepanel.IsUpdated = true;
                agencyToDepanel.UpdatedBy = userEmail;
                agencyToDepanel.Updated = DateTime.UtcNow;
                agencyToDepanel.EmpanelStatus = EmpanelStatus.DEPANELED; // Set the empanel status to DEPANELED when depaneling
                agencyToDepanel.ActionRemarks = remarks; // Set the remarks for the depanelled agency
                company.Updated = DateTime.UtcNow;
                company.UpdatedBy = userEmail;
                _context.ClientCompany.Update(company);
                await _context.SaveChangesAsync();

                return (true, $"<b>{agencyToDepanel.Name}</b> Agency De-panelled successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred depanelling Agencies for {UserEmail}", userEmail);
                return (false, "Error occurred while removing agencies. Try again.");
            }
        }
    }
}