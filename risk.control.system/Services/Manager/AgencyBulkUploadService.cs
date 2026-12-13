using System.Globalization;
using System.IO.Compression;
using System.Net.Mail;
using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using risk.control.system.AppConstant;
using risk.control.system.Helpers;
using risk.control.system.Models;
using risk.control.system.Models.ViewModel;
using risk.control.system.Services.Common;

namespace risk.control.system.Services.Manager
{
    public interface IAgencyBulkUploadService
    {
        Task<AgencyBulkUploadTemplate> GetUploadTemplateUrlAsync(string userEmail, string? errorMessage = null);
        Task<AgencyBulkUploadResult> UploadAsync(IFormFile file, string? actorEmail, CancellationToken cancellationToken = default);
    }

    internal sealed class AgencyBulkUploadService(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IFileStorageService fileStorageService,
        IHttpClientFactory httpClientFactory,
        ILogger<AgencyBulkUploadService> logger) : IAgencyBulkUploadService
    {
        private const string AgencyLogoFileName = "logo.png";
        private const string AgencyAdminPhotoFileName = "admin.jpg";
        private const string AgencyAgentPhotoFileName = "agent.jpg";
        private const string DocumentImageExtension = ".png";
        private const long MaxZipBytes = 25L * 1024 * 1024;
        private const long MaxCsvBytes = 5L * 1024 * 1024;
        private const long MaxSingleImageBytes = 5L * 1024 * 1024;
        private const long MaxTotalImageBytes = 20L * 1024 * 1024;
        private const int MaxRows = 500;
        private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
        private readonly ApplicationDbContext _context = context;
        private readonly UserManager<ApplicationUser> _userManager = userManager;
        private readonly IFileStorageService _fileStorageService = fileStorageService;
        private readonly ILogger<AgencyBulkUploadService> _logger = logger;

        public async Task<AgencyBulkUploadResult> UploadAsync(IFormFile file, string? actorEmail, CancellationToken cancellationToken = default)
        {
            if (file is null || file.Length == 0 || !Path.GetExtension(file.FileName).Equals(".zip", StringComparison.OrdinalIgnoreCase))
            {
                return Fail("Select a non-empty ZIP file containing the agency CSV and images.");
            }

            if (file.Length > MaxZipBytes)
            {
                return Fail("The upload ZIP exceeds the 25 MB limit.");
            }

            List<AgencyBulkUploadRow> rows;
            Dictionary<string, (byte[] Data, string Extension)> imageFiles;

            try
            {
                (rows, imageFiles) = await ReadUploadArchiveAsync(file, cancellationToken);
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

            var validationError = await ValidateArchiveDataAsync(rows, imageFiles, cancellationToken);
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
                var groupError = await ProcessAgencyGroupAsync(group, imageFiles, actorEmail, cancellationToken);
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
        private async Task<string?> ValidateArchiveDataAsync(List<AgencyBulkUploadRow> rows, Dictionary<string, (byte[] Data, string Extension)> imageFiles, CancellationToken cancellationToken)
        {
            if (rows.Count == 0)
            {
                return "The ZIP's CSV has a header but no agency data rows. Add at least one row; use one row per service and repeat the agency details and AgencyGroupKey for each service.";
            }

            if (rows.Count > MaxRows)
            {
                return $"A single upload can contain at most {MaxRows} CSV rows.";
            }

            if (rows.Any(row => string.IsNullOrWhiteSpace(row.AgencyGroupKey)))
            {
                return "Every row must have an AgencyGroupKey.";
            }

            var agencyGroups = rows
                .GroupBy(row => row.AgencyGroupKey.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToList();

            var requestedUserEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var requestedAgencyEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var group in agencyGroups)
            {
                var row = group.First();
                var requiredValues = new[]
                {
                row.AgencyName, row.AgencyEmail, row.AgencyAddress,
                row.AdminFirstName, row.AdminLastName, row.AdminEmail, row.AdminAddress,
                row.AgentFirstName, row.AgentLastName, row.AgentEmail, row.AgentAddress
            };

                if (requiredValues.Any(string.IsNullOrWhiteSpace) ||
                    !IsAgencyDomain(row.AgencyEmail) ||
                    !IsEmail(row.AdminEmail) ||
                    !IsEmail(row.AgentEmail))
                {
                    return $"Agency group '{row.AgencyGroupKey}' is missing required details or has an invalid agency domain, admin email, or agent email.";
                }

                if (FindAgencyImage(imageFiles, row.AgencyEmail, "logo.png") is null ||
                    FindAgencyImage(imageFiles, row.AgencyEmail, "admin.jpg") is null ||
                    FindAgencyImage(imageFiles, row.AgencyEmail, "agent.jpg") is null)
                {
                    return $"The ZIP must contain '{row.AgencyEmail}/logo.png', '{row.AgencyEmail}/admin.jpg', and '{row.AgencyEmail}/agent.jpg'.";
                }

                if (!requestedUserEmails.Add(row.AdminEmail.Trim()) ||
                    !requestedUserEmails.Add(row.AgentEmail.Trim()))
                {
                    return $"Agency group '{row.AgencyGroupKey}' repeats an admin or agent email address.";
                }

                if (!requestedAgencyEmails.Add(row.AgencyEmail.Trim()))
                {
                    return $"Agency email '{row.AgencyEmail}' appears in more than one group.";
                }

                var adminEmail = row.AdminEmail.Trim();
                var agentEmail = row.AgentEmail.Trim();
                var agencyEmail = row.AgencyEmail.Trim();

                var existingUser = await _userManager.Users
                    .AnyAsync(user => user.Email == adminEmail || user.Email == agentEmail, cancellationToken);
                if (existingUser)
                {
                    return $"An admin or agent email in agency group '{row.AgencyGroupKey}' already exists.";
                }

                var existingVendor = await _context.Vendor
                    .AnyAsync(vendor => vendor.Email == agencyEmail && !vendor.Deleted, cancellationToken);
                if (existingVendor)
                {
                    return $"Agency email '{row.AgencyEmail}' already exists.";
                }
            }

            return null;
        }

        private async Task<string?> ProcessAgencyGroupAsync(IGrouping<string, AgencyBulkUploadRow> group, Dictionary<string, (byte[] Data, string Extension)> imageFiles, string? actorEmail, CancellationToken cancellationToken)
        {
            var row = group.First();

            var agencyPinCode = await FindPinCodeAsync(row.AgencyCountryCode, row.AgencyStateName, row.AgencyDistrictName, row.AgencyPostalCode, cancellationToken);
            var adminPinCode = await FindPinCodeAsync(row.AdminCountryCode, row.AdminStateName, row.AdminDistrictName, row.AdminPostalCode, cancellationToken);
            var agentPinCode = await FindPinCodeAsync(row.AgentCountryCode, row.AgentStateName, row.AgentDistrictName, row.AgentPostalCode, cancellationToken);

            if (agencyPinCode is null || adminPinCode is null || agentPinCode is null)
            {
                return $"Agency group '{row.AgencyEmail}' has a country/state/district/postal-code combination not found in the system.";
            }

            var logo = FindAgencyImage(imageFiles, row.AgencyEmail, AgencyLogoFileName)!.Value;
            var adminPhoto = FindAgencyImage(imageFiles, row.AgencyEmail, AgencyAdminPhotoFileName)!.Value;
            var agentPhoto = FindAgencyImage(imageFiles, row.AgencyEmail, AgencyAgentPhotoFileName)!.Value;

            var normalizedBsb = row.AgencyIFSCCode?.Trim().ToLowerInvariant();
            var bankName = await GetBankName(row.AgencyCountryCode, normalizedBsb!);

            if (bankName is null)
            {
                return $"Agency group '{row.AgencyEmail}' has an unrecognized {row.AgencyCountryCode} code.";
            }

            var (_, logoPath) = await _fileStorageService.SaveAsync(logo.Data, logo.Extension, row.AgencyEmail.Trim(), fileName: AgencyLogoFileName);

            var now = DateTime.UtcNow;
            var vendor = new Vendor
            {
                Name = row.AgencyName.Trim(),
                Email = row.AgencyEmail.Trim().ToLowerInvariant(),
                Addressline = row.AgencyAddress.Trim(),
                CountryId = agencyPinCode.CountryId,
                StateId = agencyPinCode.StateId,
                DistrictId = agencyPinCode.DistrictId,
                PinCodeId = agencyPinCode.PinCodeId,
                BankName = bankName,
                BankAccountNumber = row.AgencyBankAccountNumber,
                IFSCCode = row.AgencyIFSCCode,
                DocumentUrl = logoPath,
                DocumentImageExtension = DocumentImageExtension,
                Status = VendorStatus.ACTIVE,
                ActivatedDate = now,
                AgreementDate = now,
                Updated = now,
                UpdatedBy = actorEmail,
                CreatedUser = actorEmail
            };

            _context.Vendor.Add(vendor);
            await _context.SaveChangesAsync(cancellationToken);

            var serviceError = await AddGroupServicesAsync(group, vendor, cancellationToken);
            if (serviceError is not null)
            {
                return serviceError;
            }

            var adminError = await CreateAgencyUserAsync(
                row.AdminFirstName, row.AdminLastName, row.AdminEmail, row.AdminPhoneNumber,
                row.AdminAddress, vendor, adminPinCode, AppRoles.AGENCY_ADMIN, adminPhoto, actorEmail);
            if (adminError is not null)
            {
                return $"Could not create agency admin for '{row.AgencyEmail}': {adminError}";
            }

            var agentError = await CreateAgencyUserAsync(
                row.AgentFirstName, row.AgentLastName, row.AgentEmail, row.AgentPhoneNumber,
                row.AgentAddress, vendor, agentPinCode, AppRoles.AGENT, agentPhoto, actorEmail);
            if (agentError is not null)
            {
                return $"Could not create agency agent for '{row.AgencyEmail}': {agentError}";
            }

            return null;
        }
        private async Task<string> GetBankName(string countryCode, string normalizedBsb)
        {
            if (countryCode.Equals(CONSTANTS.COUNTRY_AU, StringComparison.OrdinalIgnoreCase))
            {
                var bank = await _context.BsbInfo.FirstOrDefaultAsync(b => b.BSB.ToLower().Trim() == normalizedBsb);
                return bank?.Bank ?? string.Empty;
            }
            else
            {
                var httpClient = _httpClientFactory.CreateClient();
                var response = await httpClient.GetAsync($"https://ifsc.razorpay.com/{normalizedBsb}");
                var bankInfo = await response.Content.ReadFromJsonAsync<BankInfo>();
                return bankInfo?.BANK ?? string.Empty;
            }
        }
        private async Task<string?> AddGroupServicesAsync(IGrouping<string, AgencyBulkUploadRow> group, Vendor vendor, CancellationToken cancellationToken)
        {
            var serviceKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var serviceRow in group)
            {
                if (string.IsNullOrWhiteSpace(serviceRow.ServiceCode) ||
                    string.IsNullOrWhiteSpace(serviceRow.ServiceCountryCode) ||
                    string.IsNullOrWhiteSpace(serviceRow.ServiceStateName) ||
                    !decimal.TryParse(serviceRow.ServicePrice, NumberStyles.Number, CultureInfo.InvariantCulture, out var price) ||
                    price < 0)
                {
                    return $"Agency group '{group.Key}' has a missing service code or invalid service price.";
                }

                var code = serviceRow.ServiceCode.Trim().ToLowerInvariant();
                var countryCode = serviceRow.ServiceCountryCode.Trim().ToLowerInvariant();
                var stateName = serviceRow.ServiceStateName.Trim().ToLowerInvariant();

                var serviceType = await _context.InvestigationServiceType
                    .FirstOrDefaultAsync(service => service.Code.ToLower() == code, cancellationToken);
                var serviceCountry = await _context.Country
                    .FirstOrDefaultAsync(country => country.Code.ToLower() == countryCode, cancellationToken);
                var serviceState = serviceCountry is null
                    ? null
                    : await _context.State.FirstOrDefaultAsync(
                        state => state.CountryId == serviceCountry.CountryId && state.Name.ToLower() == stateName,
                        cancellationToken);

                District? serviceDistrict = null;
                if (!string.IsNullOrWhiteSpace(serviceRow.ServiceDistrictName) && serviceState is not null)
                {
                    var districtName = serviceRow.ServiceDistrictName.Trim().ToLowerInvariant();
                    serviceDistrict = await _context.District.FirstOrDefaultAsync(
                        district => district.StateId == serviceState.StateId && district.Name.ToLower() == districtName,
                        cancellationToken);
                }

                if (serviceType is null || serviceCountry is null || serviceState is null ||
                    (!string.IsNullOrWhiteSpace(serviceRow.ServiceDistrictName) && serviceDistrict is null))
                {
                    return $"Agency group '{group.Key}' has an unknown service or service location.";
                }

                var serviceKey = $"{serviceType.InvestigationServiceTypeId}:{serviceState.StateId}:{serviceDistrict?.DistrictId}";
                if (!serviceKeys.Add(serviceKey))
                {
                    return $"Agency group '{group.Key}' contains a duplicate service/location.";
                }

                _context.VendorInvestigationServiceType.Add(new VendorInvestigationServiceType
                {
                    VendorId = vendor.VendorId,
                    InvestigationServiceTypeId = serviceType.InvestigationServiceTypeId,
                    InsuranceType = serviceType.InsuranceType,
                    CountryId = serviceCountry.CountryId,
                    StateId = serviceState.StateId,
                    DistrictId = serviceDistrict?.DistrictId,
                    SelectedDistrictIds = serviceDistrict is null ? new List<long> { -1 } : new List<long> { serviceDistrict.DistrictId },
                    AllDistrictsCheckbox = serviceDistrict is null,
                    Price = price,
                    UpdatedBy = vendor.UpdatedBy,
                    Updated = DateTime.UtcNow
                });
            }

            return null;
        }

        private static async Task<(List<AgencyBulkUploadRow> Rows, Dictionary<string, (byte[] Data, string Extension)> Images)> ReadUploadArchiveAsync(IFormFile upload, CancellationToken cancellationToken)
        {
            await using var archiveStream = upload.OpenReadStream();
            await using var archive = new ZipArchive(archiveStream, ZipArchiveMode.Read);

            var csvEntries = archive.Entries.Where(entry => !string.IsNullOrEmpty(entry.Name) && Path.GetExtension(entry.Name).Equals(".csv", StringComparison.OrdinalIgnoreCase)).ToList();

            if (csvEntries.Count != 1)
            {
                throw new InvalidDataException("The ZIP must contain exactly one CSV file.");
            }

            if (csvEntries[0].Length == 0 || csvEntries[0].Length > MaxCsvBytes)
            {
                throw new InvalidDataException("The CSV inside the ZIP is empty or exceeds 5 MB.");
            }

            List<AgencyBulkUploadRow> uploadedRows;
            await using (var csvStream = csvEntries[0].Open())
            using (var reader = new StreamReader(csvStream))
            using (var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                TrimOptions = TrimOptions.Trim,
                HeaderValidated = null,
                MissingFieldFound = null
            }))
            {
                uploadedRows = csv.GetRecords<AgencyBulkUploadRow>().Take(MaxRows + 1).ToList();
            }

            var csvEntry = csvEntries[0];
            var files = new Dictionary<string, (byte[] Data, string Extension)>(StringComparer.OrdinalIgnoreCase);
            long totalExpandedBytes = 0;

            foreach (var entry in archive.Entries)
            {
                if (string.IsNullOrEmpty(entry.Name) || ReferenceEquals(entry, csvEntry))
                {
                    continue;
                }

                var relativePath = entry.FullName.Replace('\\', '/');
                var pathParts = relativePath.Split('/');
                if (pathParts.Length != 3 || pathParts.Any(part => string.IsNullOrWhiteSpace(part) || part is "." or ".."))
                {
                    throw new InvalidDataException($"Image path '{entry.FullName}' must be '<agency-email>/<email>.<jpg|jpeg|png>'.");
                }

                var name = Path.GetFileName(entry.Name);
                var extension = Path.GetExtension(name).ToLowerInvariant();
                if (extension is not (".jpg" or ".jpeg" or ".png"))
                {
                    throw new InvalidDataException("The ZIP may contain only one CSV and JPG, JPEG, or PNG images.");
                }

                if (entry.Length == 0 || entry.Length > MaxSingleImageBytes)
                {
                    throw new InvalidDataException($"Image '{name}' is empty or exceeds 5 MB.");
                }

                totalExpandedBytes += entry.Length;
                if (totalExpandedBytes > MaxTotalImageBytes)
                {
                    throw new InvalidDataException("The total uncompressed image size exceeds 20 MB.");
                }

                var key = $"{pathParts[1]}/{name}";
                if (files.ContainsKey(key))
                {
                    throw new InvalidDataException($"The ZIP contains duplicate image path '{key}'.");
                }

                await using var entryStream = entry.Open();
                await using var memoryStream = new MemoryStream();
                await entryStream.CopyToAsync(memoryStream, cancellationToken);
                var data = memoryStream.ToArray();

                await using var imageStream = new MemoryStream(data);
                var imageFile = new FormFile(imageStream, 0, data.Length, name, name);
                if (!ImageSignatureValidator.HasValidSignature(imageFile))
                {
                    throw new InvalidDataException($"Image '{name}' has an invalid or corrupted image signature.");
                }

                files.Add(key, (data, extension));
            }

            if (files.Count == 0)
            {
                throw new InvalidDataException("The ZIP contains no supported agency or user image files.");
            }

            return (uploadedRows, files);
        }

        private static (byte[] Data, string Extension)? FindAgencyImage(Dictionary<string, (byte[] Data, string Extension)> files, string agencyEmail, string fileName)
        {
            var imagePath = $"{agencyEmail.Trim()}/{fileName}";
            return files.TryGetValue(imagePath, out var image) ? image : null;
        }

        private async Task<PinCode?> FindPinCodeAsync(string countryCode, string stateName, string districtName, string postalCode, CancellationToken cancellationToken)
        {
            if (!int.TryParse(postalCode, NumberStyles.None, CultureInfo.InvariantCulture, out var code))
            {
                return null;
            }

            var normalizedCountry = countryCode.Trim().ToLowerInvariant();
            var normalizedState = stateName.Trim().ToLowerInvariant();
            var normalizedDistrict = districtName.Trim().ToLowerInvariant();

            return await _context.PinCode
                .Include(pinCode => pinCode.Country)
                .FirstOrDefaultAsync(pinCode =>
                    pinCode.Code == code &&
                    pinCode.Country != null && pinCode.Country.Code != null && pinCode.Country.Code.ToLower() == normalizedCountry &&
                    pinCode.State != null && pinCode.State.Name.ToLower() == normalizedState &&
                    pinCode.District != null && pinCode.District.Name.ToLower() == normalizedDistrict,
                    cancellationToken);
        }

        private async Task<string?> CreateAgencyUserAsync(string firstName, string lastName, string email, string phoneNumber, string address, Vendor agency, PinCode pinCode, AppRoles role, (byte[] Data, string Extension) photo, string? actorEmail)
        {
            var emailAddress = email.Trim().ToLowerInvariant();
            var photoFileName = role == AppRoles.AGENCY_ADMIN ? AgencyAdminPhotoFileName : AgencyAgentPhotoFileName;
            var (_, photoPath) = await _fileStorageService.SaveAsync(
                photo.Data, photo.Extension, agency.Email, fileName: photoFileName);

            var user = new ApplicationUser
            {
                UserName = emailAddress,
                Email = emailAddress,
                FirstName = firstName.Trim(),
                LastName = lastName.Trim(),
                PhoneNumber = phoneNumber.Trim(),
                Addressline = address.Trim(),
                VendorId = agency.VendorId,
                CountryId = pinCode.CountryId,
                StateId = pinCode.StateId,
                DistrictId = pinCode.DistrictId,
                PinCodeId = pinCode.PinCodeId,
                Role = role,
                IsVendorAdmin = role == AppRoles.AGENCY_ADMIN,
                ProfilePictureUrl = photoPath,
                ProfilePictureExtension = Path.GetExtension(photoFileName),
                EmailConfirmed = true,
                Active = true,
                Updated = DateTime.UtcNow,
                UpdatedBy = actorEmail
            };

            var createResult = await _userManager.CreateAsync(user, Applicationsettings.TestingData);
            if (!createResult.Succeeded)
            {
                return string.Join(" ", createResult.Errors.Select(error => error.Description));
            }

            var roleResult = await _userManager.AddToRoleAsync(user, role.ToString());
            return roleResult.Succeeded
                ? null
                : string.Join(" ", roleResult.Errors.Select(error => error.Description));
        }

        private static bool IsEmail(string email)
        {
            try
            {
                return new MailAddress(email.Trim()).Address.Equals(email.Trim(), StringComparison.OrdinalIgnoreCase);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        private static bool IsAgencyDomain(string domain) =>
            !domain.Contains('@') && Uri.CheckHostName(domain.Trim()) == UriHostNameType.Dns;

        private static AgencyBulkUploadResult Fail(string message) =>
            new(IsSuccess: false, ErrorMessage: message);
    }
}
