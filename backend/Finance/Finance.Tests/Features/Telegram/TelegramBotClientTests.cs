using System.Net;
using System.Text;
using Finance.Features.Telegram;
using Microsoft.Extensions.Options;

namespace Finance.Tests.Features.Telegram;

public class TelegramBotClientTests
{
    private sealed class RecordingHandler : HttpMessageHandler
    {
        public Uri? LastUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            LastUri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"ok\":true,\"result\":[]}", Encoding.UTF8, "application/json")
            });
        }
    }

    [Fact]
    public async Task Calls_UseTheRealTokenFormatWithAColon()
    {
        var handler = new RecordingHandler();
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.telegram.org/") };
        var client = new TelegramBotClient(http, Options.Create(new TelegramOptions { BotToken = "123456:ABC-def_ghi" }));

        await client.GetUpdatesAsync(0, 0, CancellationToken.None);

        Assert.Equal("https://api.telegram.org/bot123456:ABC-def_ghi/getUpdates", handler.LastUri?.ToString());
    }
}
