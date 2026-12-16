using risk.control.system.Services.Common;

namespace risk.control.system.Services.Fakes;

internal sealed class FakeSmsService : ISmsService
{
    public Task<string> DoSendSmsAsync(string countryCode, string mobile, string message, bool onboard = false) =>
        Task.FromResult(string.Empty);

    public Task<string> SendSmsAsync(string countryCode, string mobile = "+61432854196", string message = "Testing fom Azy") =>
        Task.FromResult(string.Empty);
}
