using System.Text.RegularExpressions;
using risk.control.system.E2ETests.Infrastructure;

namespace risk.control.system.E2ETests.Tests;

/// <summary>
/// Scenario-level coverage for every application role. The existing smoke suite checks all seeded pages;
/// these tests verify authentication, logout, primary-role navigation, and data loading for each user type.
/// </summary>
[TestFixture]
public class RoleScenarioTests : E2ETestBase
{
    public record RoleScenario(Role Role, string PrimaryPath, string Selector, string DataEndpoint, string ProtectedPath)
    {
        public override string ToString() => Role.ToString();
    }

    private static readonly RoleScenario[] Scenarios =
    {
        new(Role.PortalAdmin, "/ClientCompany/Companies", "#dataTable", "/api/PortalCompany/AllCompanies", "/AddAssign/New"),
        new(Role.CompanyAdmin, "/ManageCompanyUser/Users", "#dataTable", "/api/Company/Users", "/AddAssign/New"),
        new(Role.Manager, "/Manager/Active", "#dataTable", "/api/Manager/GetActiveCases", "/ManageCompanyUser/Users"),
        new(Role.Creator, "/AddAssign/New", "#dataTable", "/api/Investigation/GetAuto", "/Manager/Active"),
        new(Role.Assessor, "/Assessor/Assess", "#dataTable", "/api/Assessor/GetInvestigationReports", "/AddAssign/New"),
        new(Role.AgencyAdmin, "/VendorInvestigation/Allocate", "#dataTable", "/api/agency/VendorInvestigation/GetNewCases", "/Manager/Active"),
        new(Role.Agent, "/Agent/Agent", "#dataTable", "/api/agency/agent/GetNewCases", "/AgencyUser/Users"),
    };

    [TestCaseSource(nameof(Scenarios))]
    public async Task EveryRole_CanLoginOpenPrimaryPageAndLogout(RoleScenario scenario)
    {
        await LoginAsAsync(scenario.Role);

        var dataResponse = Page.WaitForResponseAsync(
            r => r.Url.Contains(scenario.DataEndpoint, StringComparison.OrdinalIgnoreCase),
            new() { Timeout = 20_000 });

        var response = await Page.GotoAsync(scenario.PrimaryPath);
        Assert.That(response?.Status, Is.LessThan(400));
        await Expect(Page.Locator(scenario.Selector).First).ToBeVisibleAsync();

        var data = await dataResponse;
        Assert.That(data.Status, Is.EqualTo(200), $"{scenario.Role} primary data endpoint");

        await AssertHealthyPageAsync(scenario.PrimaryPath);
        await LogoutAsync();

        await Page.GotoAsync(scenario.PrimaryPath);
        await Expect(Page).ToHaveURLAsync(LoginUrl);
    }

    [TestCaseSource(nameof(Scenarios))]
    public async Task EveryRole_WrongPasswordIsRejected(RoleScenario scenario)
    {
        await LoginAsync(
            Users.EmailFor(scenario.Role),
            "wrong-password-123!",
            agentPortal: scenario.Role == Role.Agent);

        await Expect(Page).ToHaveURLAsync(new Regex("/Account/Login", RegexOptions.IgnoreCase));
        await Expect(Page.Locator(".error-message .error")).ToBeVisibleAsync();
    }

    [TestCaseSource(nameof(Scenarios))]
    public async Task EveryRole_DashboardIsHealthy(RoleScenario scenario)
    {
        await LoginAsAsync(scenario.Role);

        var response = await Page.GotoAsync("/Dashboard/Index");
        Assert.That(response?.Status, Is.LessThan(400));
        await Expect(Page.Locator(".small-box").First).ToBeVisibleAsync();
        await AssertHealthyPageAsync("/Dashboard/Index");
    }

    [TestCaseSource(nameof(Scenarios))]
    public async Task EveryRole_CannotOpenAnotherRolesProtectedPage(RoleScenario scenario)
    {
        await LoginAsAsync(scenario.Role);

        await Page.GotoAsync(scenario.ProtectedPath);

        await Expect(Page).ToHaveURLAsync(LoginUrl);
        await Expect(Page.Locator(".error-message .error")).ToHaveCountAsync(0);
    }
}
