using Microsoft.EntityFrameworkCore;
using risk.control.system.AppConstant;
using risk.control.system.Helpers;
using risk.control.system.Models;
using risk.control.system.Models.ViewModel;
using risk.control.system.Services.Agent;
using risk.control.system.Services.Common;

namespace risk.control.system.Services.Agency
{
    public interface IAgencyInvestigationDetailService
    {
        Task<CaseAgencyAgentModel> GetClaimDetails(string currentUserEmail, long caseId);

        Task<CaseAgencyAgentModel> SelectVendorAgent(string userEmail, long selectedcase);

        Task<InvestigationTask> AssignToVendorAgent(string vendorAgentEmail, string currentUser, long vendorId, long caseId);

        Task<CaseTransactionModel> GetClaimDetailsReport(string currentUserEmail, long caseId);
    }

    internal class AgencyInvestigationDetailService(
        ILogger<AgencyInvestigationDetailService> logger,
        IAgentMeetingSetupService agentMeetingSetupService,
        ApplicationDbContext context,
        ICustomApiClient customApiCLient,
        ITimelineService timelineService) : IAgencyInvestigationDetailService
    {
        private readonly ILogger<AgencyInvestigationDetailService> logger = logger;
        private readonly ApplicationDbContext context = context;
        private readonly ICustomApiClient customApiCLient = customApiCLient;
        private readonly ITimelineService timelineService = timelineService;
        private readonly IAgentMeetingSetupService _agentMeetingSetupService = agentMeetingSetupService;

        public async Task<CaseAgencyAgentModel> GetClaimDetails(string currentUserEmail, long caseId)
        {
            var caseTask = await GetCaseDetail(caseId);

            var lastHistory = caseTask!.InvestigationTimeline.OrderByDescending(h => h.StatusChangedAt).FirstOrDefault();

            var maskedCustomerContact = new string('*', caseTask.CustomerDetail!.PhoneNumber.ToString().Length - 4) + caseTask.CustomerDetail.PhoneNumber.ToString().Substring(caseTask.CustomerDetail.PhoneNumber.ToString().Length - 4);
            caseTask.CustomerDetail.PhoneNumber = maskedCustomerContact;
            var maskedBeneficiaryContact = new string('*', caseTask.BeneficiaryDetail!.PhoneNumber.ToString().Length - 4) + caseTask.BeneficiaryDetail.PhoneNumber.ToString().Substring(caseTask.BeneficiaryDetail.PhoneNumber.ToString().Length - 4);
            caseTask.BeneficiaryDetail.PhoneNumber = maskedBeneficiaryContact;

            var timeTaken = DateTime.UtcNow - lastHistory!.StatusChangedAt;
            var withDrawable = caseTask.SubStatus == CONSTANTS.CASE_STATUS.CASE_SUBSTATUS.ASSIGNED_TO_AGENT;
            var model = new CaseAgencyAgentModel
            {
                ClaimsInvestigation = caseTask,
                Beneficiary = caseTask.BeneficiaryDetail,
                Currency = CustomExtensions.GetCultureByCountry(caseTask.ClientCompany!.Country!.Code.ToUpper()).NumberFormat.CurrencySymbol,
                Culture = CustomExtensions.GetCultureByCountry(caseTask.ClientCompany!.Country!.Code.ToUpper()),
                Withdrawable = withDrawable,
            };

            return model;
        }
        private async Task<InvestigationTask?> GetCaseDetail(long caseId)
        {
            return await context.Investigations.AsNoTracking()
                .Include(c => c.CaseMessages)
                .Include(c => c.CaseNotes)
                .Include(c => c.PolicyDetail)
                .Include(c => c.InvestigationTimeline)
                .Include(c => c.PolicyDetail)
                .ThenInclude(c => c!.CaseEnabler)
                 .Include(c => c.PolicyDetail)
                .ThenInclude(c => c!.InvestigationServiceType)
                 .Include(c => c.PolicyDetail)
                .ThenInclude(c => c!.CostCentre)
                .Include(c => c.ClientCompany)
                .ThenInclude(c => c!.Country)
                .Include(c => c.Vendor)
                .Include(c => c.BeneficiaryDetail)
                .ThenInclude(c => c!.PinCode)
                .Include(c => c.BeneficiaryDetail)
                .ThenInclude(c => c!.District)
                .Include(c => c.BeneficiaryDetail)
                .ThenInclude(c => c!.State)
                .Include(c => c.BeneficiaryDetail)
                .ThenInclude(c => c!.Country)
                .Include(c => c.BeneficiaryDetail)
                .ThenInclude(c => c!.BeneficiaryRelation)
                .Include(c => c.CustomerDetail)
                .ThenInclude(c => c!.Country)
                .Include(c => c.CustomerDetail)
                .ThenInclude(c => c!.State)
                .Include(c => c.CustomerDetail)
                .ThenInclude(c => c!.District)
                .Include(c => c.CustomerDetail)
                .ThenInclude(c => c!.PinCode)
                .FirstOrDefaultAsync(m => m.Id == caseId);
        }
        public async Task<CaseAgencyAgentModel> SelectVendorAgent(string userEmail, long selectedcase)
        {
            var caseAllocate2Agent = await GetCases().Include(c => c.CaseNotes).Include(c => c.CaseMessages).FirstOrDefaultAsync(v => v.Id == selectedcase);

            var beneficiaryDetail = await context.BeneficiaryDetail.AsNoTracking()
                .Include(c => c.PinCode)
                .Include(c => c.BeneficiaryRelation)
                .Include(c => c.District)
                .Include(c => c.State)
                .Include(c => c.Country)
                .FirstOrDefaultAsync(c => c.BeneficiaryDetailId == caseAllocate2Agent!.BeneficiaryDetail!.BeneficiaryDetailId);

            var maskedCustomerContact = new string('*', caseAllocate2Agent!.CustomerDetail!.PhoneNumber.ToString().Length - 4) + caseAllocate2Agent.CustomerDetail.PhoneNumber.ToString().Substring(caseAllocate2Agent.CustomerDetail.PhoneNumber.ToString().Length - 4);
            caseAllocate2Agent.CustomerDetail.PhoneNumber = maskedCustomerContact;
            var maskedBeneficiaryContact = new string('*', beneficiaryDetail!.PhoneNumber.ToString().Length - 4) + beneficiaryDetail.PhoneNumber.ToString().Substring(beneficiaryDetail.PhoneNumber.ToString().Length - 4);
            caseAllocate2Agent.BeneficiaryDetail!.PhoneNumber = maskedBeneficiaryContact;
            beneficiaryDetail.PhoneNumber = maskedBeneficiaryContact;

            var model = new CaseAgencyAgentModel
            {
                Beneficiary = beneficiaryDetail,
                ClaimsInvestigation = caseAllocate2Agent,
                Currency = CustomExtensions.GetCultureByCountry(caseAllocate2Agent.ClientCompany!.Country!.Code.ToUpper()).NumberFormat.CurrencySymbol,
                Culture = CustomExtensions.GetCultureByCountry(caseAllocate2Agent.ClientCompany!.Country!.Code.ToUpper())
            };
            return model;
        }

        public async Task<InvestigationTask> AssignToVendorAgent(string vendorAgentEmail, string currentUser, long vendorId, long caseId)
        {
            try
            {
                var caseTask = await context.Investigations.Include(c => c.InvestigationReport).Include(c => c.PolicyDetail).Include(c => c.CustomerDetail).Include(c => c.BeneficiaryDetail).FirstOrDefaultAsync(c => c.Id == caseId);
                var agentUser = await context.ApplicationUser.AsNoTracking().Include(u => u.Vendor).FirstOrDefaultAsync(u => u.Email == vendorAgentEmail);
                string drivingDistance, drivingDuration, drivingMap;
                float distanceInMeters;
                int durationInSeconds;
                string LocationLatitude = string.Empty;
                string LocationLongitude = string.Empty;
                if (caseTask!.PolicyDetail?.InsuranceType == InsuranceType.UNDERWRITING)
                {
                    LocationLatitude = caseTask.CustomerDetail?.Latitude!;
                    LocationLongitude = caseTask.CustomerDetail?.Longitude!;
                }
                else
                {
                    LocationLatitude = caseTask.BeneficiaryDetail?.Latitude!;
                    LocationLongitude = caseTask.BeneficiaryDetail?.Longitude!;
                }
                (drivingDistance, distanceInMeters, drivingDuration, durationInSeconds, drivingMap) = await customApiCLient.GetMap(double.Parse(agentUser!.AddressLatitude!), double.Parse(agentUser.AddressLongitude!), double.Parse(LocationLatitude), double.Parse(LocationLongitude));
                caseTask.AllocatingSupervisordEmail = currentUser;
                caseTask.CaseOwner = vendorAgentEmail;
                caseTask.TaskedAgentEmail = vendorAgentEmail;
                caseTask.IsNewAssignedToAgency = true;
                caseTask.Updated = DateTime.UtcNow;
                caseTask.UpdatedBy = currentUser;
                caseTask.SubStatus = CONSTANTS.CASE_STATUS.CASE_SUBSTATUS.ASSIGNED_TO_AGENT;
                caseTask.SelectedAgentDrivingDistance = drivingDistance;
                caseTask.SelectedAgentDrivingDuration = drivingDuration;
                caseTask.SelectedAgentDrivingDistanceInMetres = distanceInMeters;
                caseTask.SelectedAgentDrivingDurationInSeconds = durationInSeconds;
                caseTask.SelectedAgentDrivingMap = string.Format(drivingMap, "400", "400");
                caseTask.TaskToAgentTime = DateTime.UtcNow;

                caseTask.WithdrawReason = null;

                context.Investigations.Update(caseTask);
                var rows = await context.SaveChangesAsync(null, false);
                await timelineService.UpdateTaskStatus(caseTask.Id, currentUser);
                return caseTask;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error occurred.");
                throw;
            }
        }

        public async Task<CaseTransactionModel> GetClaimDetailsReport(string currentUserEmail, long caseId)
        {
            var caseTask = await GetCaseDetailReport(caseId);
            var companyUser = await context.ApplicationUser.AsNoTracking().FirstOrDefaultAsync(u => u.Email == currentUserEmail);
            var lastHistory = caseTask!.InvestigationTimeline.OrderByDescending(h => h.StatusChangedAt).FirstOrDefault();
            var endTIme = caseTask.Status == CONSTANTS.CASE_STATUS.FINISHED ? caseTask.ProcessedByAssessorTime.GetValueOrDefault() : DateTime.UtcNow;
            var timeTaken = endTIme - caseTask.Created;
            var totalTimeTaken = timeTaken != TimeSpan.Zero
                ? $"{(timeTaken.Days > 0 ? $"{timeTaken.Days}d " : "")}" +
              $"{(timeTaken.Hours > 0 ? $"{timeTaken.Hours}h " : "")}" +
              $"{(timeTaken.Minutes > 0 ? $"{timeTaken.Minutes}m " : "")}" +
              $"{(timeTaken.Seconds > 0 ? $"{timeTaken.Seconds}s" : "less than a sec")}"
            : "-";
            var invoice = await context.VendorInvoice.AsNoTracking().FirstOrDefaultAsync(i => i.InvestigationReportId == caseTask.InvestigationReportId);
            caseTask.InvestigationReport!.ReportTemplate = await GetReportTemplate(caseTask.ReportTemplateId);
            var tracker = await context.PdfDownloadTracker.AsNoTracking().FirstOrDefaultAsync(t => t.ReportId == caseId && t.UserEmail == currentUserEmail);
            bool canDownload = true;
            if (tracker != null)
            {
                canDownload = tracker.DownloadCount <= 3;
            }
            var maskedCustomerContact = new string('*', caseTask.CustomerDetail!.PhoneNumber.ToString().Length - 4) + caseTask.CustomerDetail.PhoneNumber.ToString().Substring(caseTask.CustomerDetail.PhoneNumber.ToString().Length - 4);
            caseTask.CustomerDetail.PhoneNumber = maskedCustomerContact;
            var maskedBeneficiaryContact = new string('*', caseTask.BeneficiaryDetail!.PhoneNumber.ToString().Length - 4) + caseTask.BeneficiaryDetail.PhoneNumber.ToString().Substring(caseTask.BeneficiaryDetail.PhoneNumber.ToString().Length - 4);
            caseTask.BeneficiaryDetail.PhoneNumber = maskedBeneficiaryContact;
            ScheduleResponse? schedulerResponse = null;
            if (caseTask.ScheduleMeeting != null)
            {
                schedulerResponse = await _agentMeetingSetupService.GetScheduleResponseForReport(caseTask.Id);
            }
            return new CaseTransactionModel
            {
                ClaimsInvestigation = caseTask,
                CaseIsValidToAssign = caseTask.IsValidCaseData(),
                Beneficiary = caseTask.BeneficiaryDetail,
                Assigned = caseTask.Status == CONSTANTS.CASE_STATUS.CASE_SUBSTATUS.ASSIGNED_TO_ASSIGNER,
                TimeTaken = totalTimeTaken,
                VendorInvoice = invoice,
                CanDownload = canDownload,
                ScheduleResponse = schedulerResponse,
                Withdrawable = (caseTask.SubStatus == CONSTANTS.CASE_STATUS.CASE_SUBSTATUS.ALLOCATED_TO_VENDOR),
                Currency = CustomExtensions.GetCultureByCountry(caseTask.ClientCompany!.Country!.Code.ToUpper()).NumberFormat.CurrencySymbol,
                Culture = CustomExtensions.GetCultureByCountry(caseTask.ClientCompany!.Country!.Code.ToUpper())
            };
        }
        private async Task<ReportTemplate?> GetReportTemplate(long? templateId)
        {
            return await context.ReportTemplates.AsNoTracking()
               .Include(r => r.LocationReport)
                  .ThenInclude(l => l.AgentIdReport!)
                   .ThenInclude(l => l.FaceResult)
                .ThenInclude(l => l!.Faces)
              .Include(r => r.LocationReport)
               .ThenInclude(l => l.MediaReports)
              .Include(r => r.LocationReport)
                  .ThenInclude(l => l.FaceIds!)
                   .ThenInclude(l => l.FaceResult)
                .ThenInclude(l => l!.Faces)
              .Include(r => r.LocationReport)
                  .ThenInclude(l => l.DocumentIds)!
                  .ThenInclude(l => l.DocumentFiles!)
              .Include(r => r.LocationReport)
                  .ThenInclude(l => l.Questions)
              .FirstOrDefaultAsync(q => q.Id == templateId);
        }
        private async Task<InvestigationTask?> GetCaseDetailReport(long caseId)
        {
            return await context.Investigations.AsNoTracking()
                .Include(c => c.AgentCallInfo)
                .Include(c => c.ScheduleMeeting)
                .Include(c => c.CaseMessages)
                .Include(c => c.CaseNotes)
                .Include(c => c.InvestigationReport)
                .Include(c => c.InvestigationTimeline)
                 .Include(c => c.InvestigationReport!.EnquiryRequest)
                .Include(c => c.InvestigationReport!.EnquiryRequests)
                .Include(c => c.PolicyDetail)
                .ThenInclude(c => c!.CaseEnabler)
                 .Include(c => c.PolicyDetail)
                .ThenInclude(c => c!.InvestigationServiceType)
                 .Include(c => c.PolicyDetail)
                .ThenInclude(c => c!.CostCentre)
                .Include(c => c.ClientCompany)
                .ThenInclude(c => c!.Country)
                .Include(c => c.Vendor)
                .Include(c => c.BeneficiaryDetail)
                .ThenInclude(c => c!.PinCode)
                .Include(c => c.BeneficiaryDetail)
                .ThenInclude(c => c!.District)
                .Include(c => c.BeneficiaryDetail)
                .ThenInclude(c => c!.State)
                .Include(c => c.BeneficiaryDetail)
                .ThenInclude(c => c!.Country)
                .Include(c => c.BeneficiaryDetail)
                .ThenInclude(c => c!.BeneficiaryRelation)
                .Include(c => c.CustomerDetail)
                .ThenInclude(c => c!.Country)
                .Include(c => c.CustomerDetail)
                .ThenInclude(c => c!.State)
                .Include(c => c.CustomerDetail)
                .ThenInclude(c => c!.District)
                .Include(c => c.CustomerDetail)
                .ThenInclude(c => c!.PinCode)
                .FirstOrDefaultAsync(m => m.Id == caseId);
        }
        private IQueryable<InvestigationTask> GetCases()
        {
            var caseTasks = context.Investigations.AsNoTracking()
                .Include(c => c.PolicyDetail)
                .Include(c => c.InvestigationTimeline)
                .Include(c => c.PolicyDetail)
                .ThenInclude(c => c!.CaseEnabler)
                 .Include(c => c.PolicyDetail)
                .ThenInclude(c => c!.InvestigationServiceType)
                 .Include(c => c.PolicyDetail)
                .ThenInclude(c => c!.CostCentre)
                .Include(c => c.ClientCompany)
                .ThenInclude(c => c!.Country)
                .Include(c => c.Vendor)
                .Include(c => c.BeneficiaryDetail)
                .ThenInclude(c => c!.PinCode)
                .Include(c => c.BeneficiaryDetail)
                .ThenInclude(c => c!.District)
                .Include(c => c.BeneficiaryDetail)
                .ThenInclude(c => c!.State)
                .Include(c => c.BeneficiaryDetail)
                .ThenInclude(c => c!.Country)
                .Include(c => c.BeneficiaryDetail)
                .ThenInclude(c => c!.BeneficiaryRelation)
                .Include(c => c.CustomerDetail)
                .ThenInclude(c => c!.Country)
                .Include(c => c.CustomerDetail)
                .ThenInclude(c => c!.State)
                .Include(c => c.CustomerDetail)
                .ThenInclude(c => c!.District)
                .Include(c => c.CustomerDetail)
                .ThenInclude(c => c!.PinCode);
            return caseTasks;
        }
    }
}