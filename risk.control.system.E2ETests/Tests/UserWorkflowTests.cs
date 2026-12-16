using risk.control.system.E2ETests.Infrastructure;

namespace risk.control.system.E2ETests.Tests;

[TestFixture]
[NonParallelizable]
public class UserWorkflowTests : E2ETestBase
{
    private static readonly string UserPhoto = Path.Combine(
        AppHost.FindProjectDirectory(), "wwwroot", "seed", "agent.jpeg");

    [SetUp]
    public void RequireDisposableDatabase()
    {
        if (!AppHostSetup.StartedWithFreshDatabase)
        {
            Assert.Ignore("User workflows change data; they run only when the test run starts the app with a fresh database.");
        }

        if (!TestSettings.FakeExternalServices)
        {
            Assert.Ignore("User workflows require E2E_FAKE_EXTERNAL=true to avoid outbound service calls.");
        }
    }

    [Test]
    public async Task CompanyUser_CanBeCreatedAsCreatorAndEditedToAssessor()
    {
        await LoginAsAsync(Role.CompanyAdmin);
        await Page.GotoAsync("/ManageCompanyUser/Create");
        var email = $"{UniqueEmailPrefix()}@insurer.com";
        await Page.Locator("#emailAddress").FillAsync(email[..email.IndexOf('@')]);
        await Page.Locator("#check-email").ClickAsync();
        await Expect(Page.Locator("#details-fields")).ToBeEnabledAsync();

        await Page.Locator("#createImageInput").SetInputFilesAsync(UserPhoto);
        await Page.Locator("#FirstName").FillAsync("E2E Creator");
        await Page.Locator("#LastName").FillAsync("Workflow");
        await Page.Locator("#PhoneNumber").FillAsync("432854196");
        await Page.Locator("#Role").SelectOptionAsync("CREATOR");
        await SelectAustralianPostcodeAsync();
        await Page.Locator("#Addressline").FillAsync("1 E2E Street");

        await Expect(Page.Locator("#create")).ToBeEnabledAsync();
        await Page.Locator("#create").ClickAsync();
        await ConfirmAsync("Add User");
        await Expect(Page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/ManageCompanyUser/Users", System.Text.RegularExpressions.RegexOptions.IgnoreCase));

        var createdUser = await FindRowAsync(email);
        await Expect(createdUser).ToContainTextAsync("CREATOR");
        await (await RowElementAsync(createdUser, "a.btn-warning")).ClickAsync();
        await Expect(Page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/ManageCompanyUser/Edit/", System.Text.RegularExpressions.RegexOptions.IgnoreCase));
        await Page.Locator("#FirstName").FillAsync("E2E Assessor");
        await Page.Locator("#Role").SelectOptionAsync("ASSESSOR");
        await Page.Locator("#edit").ClickAsync();
        await ConfirmAsync("Save User");
        await Expect(Page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/ManageCompanyUser/Users", System.Text.RegularExpressions.RegexOptions.IgnoreCase));

        var editedUser = await FindRowAsync(email);
        await Expect(editedUser).ToContainTextAsync("ASSESSOR");
    }

    [Test]
    public async Task AgencyUser_CanBeCreatedAsSupervisorAndEditedToAgent()
    {
        await LoginAsAsync(Role.AgencyAdmin);
        await Page.GotoAsync("/AgencyUser/Create");
        var email = $"{UniqueEmailPrefix()}@checker.com";
        await Page.Locator("#emailAddress").FillAsync(email[..email.IndexOf('@')]);
        await Page.Locator("#check-email").ClickAsync();
        await Expect(Page.Locator("#details-fields")).ToBeEnabledAsync();

        await Page.Locator("#createImageInput").SetInputFilesAsync(UserPhoto);
        await Page.Locator("#FirstName").FillAsync("E2E Supervisor");
        await Page.Locator("#LastName").FillAsync("Workflow");
        await Page.Locator("#PhoneNumber").FillAsync("432854196");
        await Page.Locator("#Role").SelectOptionAsync("SUPERVISOR");
        await SelectAustralianPostcodeAsync();
        await Page.Locator("#Addressline").FillAsync("1 E2E Street");
        await Page.Locator("#create-form input[name='Active']").EvaluateAsync("element => element.value = 'false'");

        await Expect(Page.Locator("#create")).ToBeEnabledAsync();
        await Page.Locator("#create").ClickAsync();
        await ConfirmAsync("Add User");
        await Expect(Page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/AgencyUser/Users", System.Text.RegularExpressions.RegexOptions.IgnoreCase));

        var createdUser = await FindRowAsync(email);
        await Expect(createdUser).ToContainTextAsync("SUPERVISOR");
        await (await RowElementAsync(createdUser, "a.btn-warning")).ClickAsync();
        await Expect(Page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/AgencyUser/Edit/", System.Text.RegularExpressions.RegexOptions.IgnoreCase));
        await Page.Locator("#FirstName").FillAsync("E2E Agent");
        await Page.Locator("#Role").SelectOptionAsync("AGENT");
        await Page.Locator("#edit").ClickAsync();
        await ConfirmAsync("Save User");
        await Expect(Page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/AgencyUser/Users", System.Text.RegularExpressions.RegexOptions.IgnoreCase));

        var editedUser = await FindRowAsync(email);
        await Expect(editedUser).ToContainTextAsync("AGENT");
    }

    private async Task SelectAustralianPostcodeAsync()
    {
        await Page.Locator("#PinCodeText").FillAsync("3000");
        var suggestion = Page.Locator("ul.ui-autocomplete li").First;
        await Expect(suggestion).ToBeVisibleAsync();
        await suggestion.ClickAsync();
        await Expect(Page.Locator("#SelectedPincodeId")).Not.ToHaveValueAsync("0");
    }

    private static string UniqueEmailPrefix()
    {
        var letters = Guid.NewGuid().ToByteArray().Take(8).Select(value => (char)('a' + value % 26));
        return "eetest" + new string(letters.ToArray());
    }
}
