using CsvHelper;
using Microsoft.EntityFrameworkCore;
using risk.control.system.Models;
using risk.control.system.Models.ViewModel;

namespace risk.control.system.Services.Manager
{
    public interface IAgencyBulkUploadService
    {
        Task<AgencyBulkUploadTemplate> GetUploadTemplateUrlAsync(string userEmail, string? errorMessage = null);
        Task<AgencyBulkUploadResult> UploadAsync(IFormFile file, string? actorEmail, CancellationToken cancellationToken = default);
    }

    internal sealed class AgencyBulkUploadService(
        IAgencyManageUploadService agencyManageUploadService,
        ApplicationDbContext context,
        ILogger<AgencyBulkUploadService> logger) : IAgencyBulkUploadService
    {
        private const long MaxZipBytes = 25L * 1024 * 1024;
        private readonly IAgencyManageUploadService _agencyManageUploadService = agencyManageUploadService;
        private readonly ApplicationDbContext _context = context;
        private readonly ILogger<AgencyBulkUploadService> _logger = logger;

        public async Task<AgencyBulkUploadResult> UploadAsync(IFormFile postedFile, string? actorEmail, CancellationToken cancellationToken = default)
        {
            if (postedFile is null || postedFile.Length == 0 || !Path.GetExtension(postedFile.FileName).Equals(".zip", StringComparison.OrdinalIgnoreCase))
            {
                return Fail("Select a non-empty ZIP file containing the agency CSV and images.");
            }

            if (postedFile.Length > MaxZipBytes)
            {
                return Fail("The upload ZIP exceeds the 25 MB limit.");
            }

            List<AgencyBulkUploadRow> rows;
            Dictionary<string, (byte[] Data, string Extension)> imageFiles;

            try
            {
                (rows, imageFiles) = await _agencyManageUploadService.ReadUploadArchiveAsync(postedFile, cancellationToken);
            }
            catch (CsvHelperException ex)
            {
                _logger.LogWarning(ex, "Invalid agency bulk-upload CSV from {UserEmail}", actorEmail);
                return Fail("The CSV could not be read. Check the template headers and row formatting.");
            }
            catch (InvalidDataException ex)
            {
                _logger.LogWarning(ex, "Invalid agency bulk-upload archive from {UserEmail}", actorEmail);
                return Fail(ex.Message);
            }
            catch (IOException ex)
            {
                _logger.LogWarning(ex, "Could not read agency bulk-upload archive from {UserEmail}", actorEmail);
                return Fail("The ZIP file could not be read.");
            }

            var validationError = await _agencyManageUploadService.ValidateArchiveDataAsync(rows, imageFiles, cancellationToken);
            if (validationError is not null)
            {
                return Fail(validationError);
            }

            var agencyGroups = rows
                .GroupBy(row => row.AgencyGroupKey.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToList();

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            foreach (var group in agencyGroups)
            {
                var groupError = await _agencyManageUploadService.ProcessAgencyGroupAsync(group, imageFiles, actorEmail, cancellationToken);
                if (groupError is not null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return Fail(groupError);
                }
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new AgencyBulkUploadResult(IsSuccess: true, UploadedAgencyCount: agencyGroups.Count);
        }
        public async Task<AgencyBulkUploadTemplate> GetUploadTemplateUrlAsync(string userEmail, string? errorMessage = null)
        {
            var companyUser = await _context.ApplicationUser.AsNoTracking()
                .Include(u => u.ClientCompany)
                .Include(u => u.Country)
                .FirstOrDefaultAsync(u => u.Email == userEmail);
            if (companyUser == null) return null!;
            var agencyTemplate = $"~/headers/agencies_{companyUser.Country?.Code?.ToLower()}.zip";
            return new AgencyBulkUploadTemplate(FileSampleUrl: agencyTemplate, UploadError: errorMessage);
        }

        private static AgencyBulkUploadResult Fail(string message) =>
            new(IsSuccess: false, ErrorMessage: message);
    }
}
