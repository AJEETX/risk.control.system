using risk.control.system.AppConstant;
using risk.control.system.Models;

namespace risk.control.system.Helpers
{
    public static class InvestigationExtension
    {
        public static string GetPolicyNum(this InvestigationTask caseTask, string contractNumber = "")
        {
            string title = $"";
            string style = "-none";
            if (caseTask.SubStatus == CONSTANTS.CASE_STATUS.CASE_SUBSTATUS.WITHDRAWN_BY_COMPANY)
            {
                style = "";
                title = $"Company user: ({caseTask.UpdatedBy}) | {CONSTANTS.CASE_STATUS.CASE_SUBSTATUS.WITHDRAWN_BY_COMPANY} : {caseTask.WithdrawReason}";
                return $"{contractNumber} <sup><i class=\"fa fa-asterisk asterik-style{style}\" title=\"{title}\" data-bs-toggle=\"tooltip\" ></i></sup>";
            }
            else if (caseTask.SubStatus == CONSTANTS.CASE_STATUS.CASE_SUBSTATUS.WITHDRAWN_BY_AGENCY)
            {
                style = "";
                title = $"Agency user: ({caseTask.UpdatedBy}) | {CONSTANTS.CASE_STATUS.CASE_SUBSTATUS.WITHDRAWN_BY_AGENCY} : {caseTask.WithdrawReason}";
                return $"{contractNumber}  <sup><i class=\"fa fa-asterisk asterik-style{style}\" title=\"{title}\" data-bs-toggle=\"tooltip\" ></i></sup>";
            }
            else if (caseTask.SubStatus == CONSTANTS.CASE_STATUS.CASE_SUBSTATUS.ALLOCATED_TO_VENDOR && !string.IsNullOrWhiteSpace(caseTask.WithdrawReason))
            {
                style = "";
                title = $"Agency user: ({caseTask.UpdatedBy}) | {CONSTANTS.CASE_STATUS.CASE_SUBSTATUS.WITHDRAWN_BY_COMPANY}: {caseTask.WithdrawReason}";
                return $"{contractNumber}  <sup><i class=\"fa fa-asterisk asterik-style{style}\" title=\"{title}\" data-bs-toggle=\"tooltip\" ></i></sup>";
            }

            else if (caseTask.SubStatus == CONSTANTS.CASE_STATUS.CASE_SUBSTATUS.REPLY_TO_ASSESSOR)
            {
                style = "";
                title = $"Agency user: ({caseTask.UpdatedBy}) | {CONSTANTS.CASE_STATUS.CASE_SUBSTATUS.REPLY_TO_ASSESSOR}";
                return $"{contractNumber} <sup><i class=\"fa fa-asterisk asterik-style{style}\" title=\"{title}\" data-bs-toggle=\"tooltip\" ></i></sup>";
            }
            else if (caseTask.SubStatus == CONSTANTS.CASE_STATUS.CASE_SUBSTATUS.REQUESTED_BY_ASSESSOR)
            {
                style = "";
                title = $"Company user: ({caseTask.UpdatedBy}) | {CONSTANTS.CASE_STATUS.CASE_SUBSTATUS.REQUESTED_BY_ASSESSOR}";
                return $"{contractNumber}  <sup><i class=\"fa fa-asterisk asterik-style{style}\" title=\"{title}\" data-bs-toggle=\"tooltip\" ></i></sup>";
            }
            return contractNumber;
        }

        public static string GetPolicyNumForAgency(this InvestigationTask caseTask, string id)
        {
            var claim = caseTask;
            if (claim is not null)
            {
                var isRequested = caseTask.SubStatus == id;
                if (isRequested)
                {
                    return string.Join("", "<i class=\"fa fa-asterisk asterik-style\" title=\"ENQUIRY\"></i>" + caseTask.PolicyDetail?.ContractNumber);
                }
            }
            return string.Join("", "<i class=\"fa fa-asterisk asterik-style-none\"></i>" + caseTask.PolicyDetail?.ContractNumber);
        }

        public static string GetAgentTimePending(this InvestigationTask caseTask, bool open = false)
        {
            // 1. Determine base time and calculate duration once
            DateTime baseTime = open ? caseTask.SubmittedToSupervisorTime!.Value : caseTask.TaskToAgentTime!.Value;
            TimeSpan elapsed = DateTime.UtcNow.Subtract(baseTime);

            // 2. Handle the "SLA/Warning" logic (The logic-heavy part)
            if (elapsed.Days >= caseTask.AgentSla)
            {
                return BuildSlaBadge(elapsed.Days, caseTask.AgentSla, open);
            }

            // 3. Handle the "Standard Time Display" logic
            return BuildStandardTimeBadge(elapsed);
        }

        private static string BuildSlaBadge(int elapsedDays, int sla, bool open)
        {
            string title = elapsedDays >= sla
                    ? $"Hurry up, {elapsedDays} days since allocated!"
                    : $"Caution : {elapsedDays} day since allocated.";

            string badge = $"<span data-toggle='tooltip'   title=\"{title}\">{elapsedDays} day</span>";

            // If it's "open", we just return the badge. 
            // Otherwise, append the specific warning icon.
            if (!open)
            {
                return $"{badge}<i class=\"fa fa-asterisk asterik-style\"></i>";
            }

            return badge;
        }

        private static string BuildStandardTimeBadge(TimeSpan elapsed)
        {
            string value;
            if (elapsed.Days >= 1) value = $"{elapsed.Days} day";
            else if (elapsed.Hours > 0) value = $"{elapsed.Hours} hr";
            else if (elapsed.Minutes > 0) value = $"{elapsed.Minutes} min";
            else if (elapsed.Seconds > 0) value = $"{elapsed.Seconds} sec";
            else value = "now";

            return $"<span  data-toggle='tooltip' title=\"{value}\">{value}</span>";
        }
    }
}