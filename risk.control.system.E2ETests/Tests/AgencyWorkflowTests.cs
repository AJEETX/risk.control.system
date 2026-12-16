using System.Text.RegularExpressions;
using risk.control.system.E2ETests.Infrastructure;

namespace risk.control.system.E2ETests.Tests;

[TestFixture]
[NonParallelizable]
public class AgencyWorkflowTests : E2ETestBase
{
    private static readonly string AgencyUploadArchive = Path.Combine(
        AppHost.FindProjectDirectory(), "wwwroot", "headers", "agencies_au.zip");

    [SetUp]
    public void RequireDisposableDatabase()
    {
        if (!AppHostSetup.StartedWithFreshDatabase)
        {
            Assert.Ignore("Agency workflows change data; they run only when the test run starts the app with a fresh database.");
        }

        if (!TestSettings.FakeExternalServices)
        {
            Assert.Ignore("Agency upload workflows require E2E_FAKE_EXTERNAL=true to avoid outbound service calls.");
        }
    }

    [Test]
    public async Task Agencies_CanBeUploadedEditedEmpanelledRejectedAndDepanelled()
    {
        await LoginAsManagerAsync();
        await Page.GotoAsync("/AvailableAgency/Agencies");
        await Page.Locator("#postedFile").SetInputFilesAsync(AgencyUploadArchive);
        await Page.Locator("#agency-upload-button").ClickAsync();
        var uploadResponse = Page.WaitForResponseAsync(response =>
            response.Request.Method == "POST"
            && new Uri(response.Url).AbsolutePath.Equals("/AvailableAgency/Upload", StringComparison.OrdinalIgnoreCase));
        await ConfirmAsync("Upload");
        Assert.That((await uploadResponse).Status, Is.LessThan(400));

        await Page.GotoAsync("/AvailableAgency/Agencies");
        var agencyToApprove = await FindRowAsync("example.com");
        await (await RowElementAsync(agencyToApprove, "a.btn-warning")).ClickAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/AvailableAgency/Profile/", RegexOptions.IgnoreCase));
        await Page.Locator("#edit-profile").ClickAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/AvailableAgency/Edit/", RegexOptions.IgnoreCase));
        await Page.Locator("#Name").FillAsync("E2E Edited Agency");
        await Expect(Page.Locator("#edit")).ToBeEnabledAsync(new() { Timeout = 15_000 });
        await Page.Locator("#edit").ClickAsync();
        await ConfirmAsync("Save Agency");
        await Expect(Page).Not.ToHaveURLAsync(new Regex("/AvailableAgency/Edit/", RegexOptions.IgnoreCase), new() { Timeout = 15_000 });

        await Page.GotoAsync("/AvailableAgency/Agencies");
        agencyToApprove = await FindRowAsync("example.com");
        await agencyToApprove.Locator("input.vendors").CheckAsync();
        var agencyToReject = await FindRowAsync("testing.com");
        await agencyToReject.Locator("input.vendors").CheckAsync();
        var requestResponse = Page.WaitForResponseAsync(response =>
            response.Request.Method == "POST"
            && new Uri(response.Url).AbsolutePath.Equals("/AvailableAgency/Agencies", StringComparison.OrdinalIgnoreCase));
        await Page.Locator("#empanel-vendors").ClickAsync();
        await ConfirmAsync("Submit");
        Assert.That((await requestResponse).Status, Is.LessThan(400));
        await LogoutAsync();

        await LoginAsAsync(Role.CompanyAdmin);
        await Page.GotoAsync("/PendingAgency/Agencies");
        var pendingForApproval = await FindRowAsync("example.com");
        await pendingForApproval.Locator("input.vendors").CheckAsync();
        var approveResponse = Page.WaitForResponseAsync(response =>
            response.Request.Method == "POST"
            && new Uri(response.Url).AbsolutePath.Equals("/PendingAgency/Agencies", StringComparison.OrdinalIgnoreCase));
        await Page.Locator("#empanel-vendors").ClickAsync();
        await ConfirmAsync("Submit");
        Assert.That((await approveResponse).Status, Is.LessThan(400));

        var pendingForRejection = await FindRowAsync("testing.com");
        await pendingForRejection.Locator("input.vendors").CheckAsync();
        var rejectResponse = Page.WaitForResponseAsync(response =>
            response.Request.Method == "POST"
            && new Uri(response.Url).AbsolutePath.Equals("/PendingAgency/Agencies", StringComparison.OrdinalIgnoreCase));
        await Page.Locator("#reject-vendors").ClickAsync();
        await Page.Locator("#popupComment").FillAsync("E2E rejection reason");
        await ConfirmAsync("Submit");
        Assert.That((await rejectResponse).Status, Is.LessThan(400));
        await LogoutAsync();

        await LoginAsManagerAsync();
        await Page.GotoAsync("/ActiveAgency/Agencies");
        var activeAgency = await FindRowAsync("example.com");
        await activeAgency.Locator("input.vendors").CheckAsync();
        var depanelResponse = Page.WaitForResponseAsync(response =>
            response.Request.Method == "POST"
            && new Uri(response.Url).AbsolutePath.Equals("/ActiveAgency/Agencies", StringComparison.OrdinalIgnoreCase));
        await Page.Locator("#empanel-vendors").ClickAsync();
        await Page.Locator("#depanelRemarks").FillAsync("E2E depanel reason");
        await ConfirmAsync("Depanel");
        Assert.That((await depanelResponse).Status, Is.LessThan(400));
        await Expect(Page).ToHaveURLAsync(new Regex("/ActiveAgency/Agencies", RegexOptions.IgnoreCase));
    }
}
