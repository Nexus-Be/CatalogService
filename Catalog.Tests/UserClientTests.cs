namespace Catalog.Tests;

using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Catalog.Infrastructure.Services.User;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public sealed class UserClientTests
{
    [Fact]
    public async Task AdjustReputationAsync_IncludesPartnerUserIdInPayload()
    {
        var handler = new CapturingHandler("""{"appliedDelta":1}""");
        var client = new UserClient(new HttpClient(handler) { BaseAddress = new Uri("http://user.test/") }, NullLogger<UserClient>.Instance);
        var sellerId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var buyerId = Guid.NewGuid();

        var ok = await client.AdjustReputationAsync(sellerId, 5, orderId, default, partnerUserId: buyerId);

        Assert.True(ok);
        Assert.Equal("/api/v1/internal/users/reputation-adjust", handler.LastPath);
        using var doc = JsonDocument.Parse(handler.LastBody!);
        Assert.Equal(sellerId, doc.RootElement.GetProperty("userId").GetGuid());
        Assert.Equal(buyerId, doc.RootElement.GetProperty("partnerUserId").GetGuid());
        Assert.Equal("PositiveReview", doc.RootElement.GetProperty("reason").GetString());
    }

    private sealed class CapturingHandler(string responseBody) : HttpMessageHandler
    {
        public string? LastPath { get; private set; }
        public string? LastBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastPath = request.RequestUri!.AbsolutePath;
            LastBody = request.Content is not null ? await request.Content.ReadAsStringAsync(cancellationToken) : null;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseBody, Encoding.UTF8, "application/json")
            };
        }
    }
}
