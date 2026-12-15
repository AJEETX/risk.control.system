using System.Text.RegularExpressions;
using risk.control.system.E2ETests.Infrastructure;

namespace risk.control.system.E2ETests.Tests;

[TestFixture]
public class LoginTests : E2ETestBase
{
    [Test]
    public async Task LoginPage_Renders()
    {
        await Page.GotoAsync("/Account/Login");

        await Expect(Page.Locator("#login-form")).ToBeVisibleAsync();
        await Expect(Page.Locator("#email")).ToBeVisibleAsync();
        await Expect(Page.Locator("#Password")).ToBeVisibleAsync();
        await Expect(Page.GetByTestId("logintest")).ToBeEnabledAsync();
    }

    [Test]
    public async Task Login_WithWrongPassword_ShowsError()
    {
        await LoginAsync(TestSettings.ManagerEmail, "wrong-password-123!");

        await Expect(Page).ToHaveURLAsync(new Regex("/Account/Login", RegexOptions.IgnoreCase));
        await Expect(Page.Locator(".error-message .error")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Login_AsManager_LandsOnDashboard()
    {
        await LoginAsManagerAsync();

        await Expect(Page).Not.ToHaveURLAsync(new Regex("/Account/Login", RegexOptions.IgnoreCase));
    }

    [Test]
    public async Task ProtectedPage_WhenAnonymous_RedirectsToLogin()
    {
        await Page.GotoAsync("/ActiveAgency/Agencies");

        await Expect(Page).ToHaveURLAsync(new Regex("/Account/Login", RegexOptions.IgnoreCase));
    }

    [Test]
    public async Task Logout_ReturnsToLogin_AndBlocksProtectedPages()
    {
        await LoginAsManagerAsync();

        await Page.GotoAsync("/Account/Logout");
        await Expect(Page).ToHaveURLAsync(new Regex("/Account/Login", RegexOptions.IgnoreCase));

        await Page.GotoAsync("/ActiveAgency/Agencies");
        await Expect(Page).ToHaveURLAsync(new Regex("/Account/Login", RegexOptions.IgnoreCase));
    }

    [Test]
    public async Task Agent_Login_CannotOpenCompanyAdminPage()
    {
        await LoginAsync(Users.EmailFor(Role.Agent), TestSettings.Password, agentPortal: false);
        await Expect(Page).Not.ToHaveURLAsync(new Regex("/Account/Login", RegexOptions.IgnoreCase), new() { Timeout = 15_000 });

        await Page.GotoAsync("/ManageCompanyUser/Users");

        await Expect(Page).ToHaveURLAsync(new Regex("/Account/Login", RegexOptions.IgnoreCase));
    }

    [Test]
    public async Task Agent_LoginWithPortalFlag_LandsOnDashboard()
    {
        await LoginAsync(Users.EmailFor(Role.Agent), TestSettings.Password, agentPortal: true);

        await Expect(Page).Not.ToHaveURLAsync(new Regex("/Account/Login", RegexOptions.IgnoreCase), new() { Timeout = 15_000 });
        await Expect(Page.Locator(".main-sidebar")).ToBeVisibleAsync();
    }

    [Test]
    public async Task ChangePassword_MismatchedConfirmation_IsRejected()
    {
        await LoginAsAsync(Role.CompanyAdmin);
        await Page.GotoAsync("/CompanyUserProfile/ChangePassword");

        await Page.Locator("#CurrentPassword").FillAsync(TestSettings.Password);
        await Page.Locator("input[name=NewPassword]").FillAsync("NewR1$kcontrol!");
        await Page.Locator("#ConfirmPassword").FillAsync("DifferentR1$kcontrol!");
        await Page.Locator("#create-form button[type=submit]").ClickAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("/CompanyUserProfile/ChangePassword", RegexOptions.IgnoreCase));
        await Expect(Page.GetByText("The new password and confirmation password do not match.")).ToBeVisibleAsync();
    }

    [Test]
    public async Task ChangePassword_WrongCurrentPassword_ShowsError()
    {
        await LoginAsAsync(Role.CompanyAdmin);
        await Page.GotoAsync("/CompanyUserProfile/ChangePassword");

        await Page.Locator("#CurrentPassword").FillAsync("wrong-current-password");
        await Page.Locator("input[name=NewPassword]").FillAsync("NewR1$kcontrol!");
        await Page.Locator("#ConfirmPassword").FillAsync("NewR1$kcontrol!");
        await Page.Locator("#create-form button[type=submit]").ClickAsync();
        await ConfirmAsync("UPDATE");

        await Expect(Page).ToHaveURLAsync(new Regex("/CompanyUserProfile/ChangePassword", RegexOptions.IgnoreCase), new() { Timeout = 15_000 });
        await ExpectToastAsync("Error occurred");
    }

    [Test]
    public async Task AuthenticatedSessionKeepAlive_ReturnsSuccess()
    {
        await LoginAsManagerAsync();

        var status = await Page.EvaluateAsync<int>(@"async () => {
            const token = document.querySelector('input[name=__RequestVerificationToken]')?.value || '';
            const response = await fetch('/Session/KeepSessionAlive', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'X-CSRF-TOKEN': token
                },
                credentials: 'include',
                body: JSON.stringify({ currentPage: window.location.href })
            });
            return response.status;
        }");

        Assert.That(status, Is.EqualTo(200));
    }
}
