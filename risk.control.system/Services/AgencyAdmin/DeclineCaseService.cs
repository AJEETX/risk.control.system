using Microsoft.EntityFrameworkCore;
using risk.control.system.AppConstant;
using risk.control.system.Models;
using risk.control.system.Services.Common;

namespace risk.control.system.Services.Agency
{
    public interface IDeclineCaseService
    {
        Task<Vendor> DeclineCaseByAgency(string userEmail, long caseId, string? declineReason);

        Task<Vendor> WithdrawCaseFromAgent(string userEmail, long caseId, string? withdrawReason);
    }

    internal class DeclineCaseService(ApplicationDbContext context, ILogger<DeclineCaseService> logger, ITimelineService timelineService) : IDeclineCaseService
    {
        private readonly ApplicationDbContext _context = context;
        private readonly ILogger<DeclineCaseService> logger = logger;
        private readonly ITimelineService timelineService = timelineService;

        public async Task<Vendor> WithdrawCaseFromAgent(string userEmail, long caseId, string? withdrawReason)
        {
            try
            {
                var currentUser = await _context.ApplicationUser.AsNoTracking().Include(u => u.Vendor).FirstOrDefaultAsync(u => u.Email == userEmail);
                var caseTask = await _context.Investigations.AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Id == caseId);

                caseTask!.WithdrawReason = withdrawReason;
                caseTask!.IsNewAssignedToAgency = true;
                caseTask.CaseOwner = currentUser!.Vendor!.Email;
                caseTask.TaskedAgentEmail = null;
                caseTask.AllocatedToAgencyTime = DateTime.UtcNow;
                caseTask.Updated = DateTime.UtcNow;
                caseTask.UpdatedBy = currentUser.Email;
                caseTask.SubStatus = CONSTANTS.CASE_STATUS.CASE_SUBSTATUS.ALLOCATED_TO_VENDOR;
                _context.Investigations.Update(caseTask);
                var rows = await _context.SaveChangesAsync(null, false);

                await timelineService.UpdateTaskStatus(caseTask.Id, currentUser.Email!);

                return currentUser.Vendor;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error occurred decline case {Id}. {UserEmail}", caseId, userEmail);
                return null!;
            }
        }

        public async Task<Vendor> DeclineCaseByAgency(string userEmail, long caseId, string? declineReason)
        {
            try
            {
                var currentUser = await _context.ApplicationUser.AsNoTracking().Include(u => u.Vendor).FirstOrDefaultAsync(u => u.Email == userEmail);
                var caseTask = await _context.Investigations.AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Id == caseId);
                var company = await _context.ClientCompany.AsNoTracking().FirstOrDefaultAsync(c => c.ClientCompanyId == caseTask!.ClientCompanyId);

                caseTask!.WithdrawReason = declineReason;
                caseTask!.CaseOwner = company!.Email;
                caseTask.IsAutoAllocated = false;
                caseTask.IsNew = true;
                caseTask.IsNewAssignedToAgency = true;
                caseTask.IsNewSubmittedToAgent = true;
                caseTask.Updated = DateTime.UtcNow;
                caseTask.UpdatedBy = currentUser!.Email;
                caseTask.AssignedToAgency = false;
                caseTask.VendorId = null;
                caseTask.Vendor = null;
                caseTask.SubStatus = CONSTANTS.CASE_STATUS.CASE_SUBSTATUS.WITHDRAWN_BY_AGENCY;
                _context.Investigations.Update(caseTask);
                var rows = await _context.SaveChangesAsync(null, false);
                await timelineService.UpdateTaskStatus(caseTask.Id, currentUser.Email!);
                return currentUser.Vendor!;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error occurred withdraw case {Id}. {UserEmail}", caseId, userEmail);
                return null!;
            }
        }
    }
}