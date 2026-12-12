namespace risk.control.system.Models.ViewModel
{
    public sealed record AgencyBulkUploadResult(
    bool IsSuccess,
    string? ErrorMessage = null,
    int UploadedAgencyCount = 0);

    public sealed record AgencyBulkUploadTemplate(
        string FileSampleUrl,
        string? UploadError);
    public sealed record BankInfo(string BANK, string BRANCH, string ADDRESS);
}
