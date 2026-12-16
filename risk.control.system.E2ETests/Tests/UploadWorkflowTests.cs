using risk.control.system.E2ETests.Infrastructure;

namespace risk.control.system.E2ETests.Tests;

[TestFixture]
[NonParallelizable]
public class UploadWorkflowTests : E2ETestBase
{
    private static readonly string CaseUploadArchive = Path.Combine(
        AppHost.FindProjectDirectory(), "wwwroot", "headers", "au.zip");

    [SetUp]
    public void RequireDisposableDatabase()
    {
        if (!AppHostSetup.StartedWithFreshDatabase)
        {
            Assert.Ignore("Upload workflows change data; they run only when the test run starts the app with a fresh database.");
        }
    }

    [Test]
    public async Task Creator_CanUploadDownloadAndDeleteCaseArchive()
    {
        await LoginAsAsync(Role.Creator);
        await Page.GotoAsync("/CaseUpload/Uploads");

        await Page.Locator("#postedFile").SetInputFilesAsync(CaseUploadArchive);
        await Page.Locator("#UploadFileButton").ClickAsync();
        var uploadResponse = Page.WaitForResponseAsync(response =>
            response.Request.Method == "POST"
            && new Uri(response.Url).AbsolutePath.Equals("/UploadZipFile/New", StringComparison.OrdinalIgnoreCase));
        await ConfirmAsync("Upload");
        Assert.That((await uploadResponse).Status, Is.LessThan(400));

        // The page removes the uploadId query parameter after initializing its polling table.
        var row = await FindRowAsync("au.zip");
        await Expect(row.Locator(".upload-success")).ToBeVisibleAsync(new() { Timeout = 60_000 });

        var download = await Page.RunAndWaitForDownloadAsync(
            async () => await (await RowElementAsync(row, ".upload-download")).ClickAsync());
        Assert.That(Path.GetExtension(download.SuggestedFilename), Is.EqualTo(".zip"));
        await using (var stream = await download.CreateReadStreamAsync())
        {
            Assert.That(stream, Is.Not.Null);
            using var contents = new MemoryStream();
            await stream!.CopyToAsync(contents);
            Assert.That(contents.Length, Is.GreaterThan(0));
        }

        var deleteResponse = Page.WaitForResponseAsync(response =>
            response.Request.Method == "POST"
            && new Uri(response.Url).AbsolutePath.Contains("/CaseUpload/DeleteLog/", StringComparison.OrdinalIgnoreCase));
        await (await RowElementAsync(row, ".upload-delete")).ClickAsync();
        await ConfirmAsync("Yes, Delete it!");
        Assert.That((await deleteResponse).Status, Is.LessThan(400));
        await ConfirmAsync("OK");
        await Expect(row).ToHaveCountAsync(0);
    }
}
