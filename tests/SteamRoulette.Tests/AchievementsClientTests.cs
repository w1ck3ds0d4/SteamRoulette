using System.Net;
using SteamRoulette.Core.Steam;

namespace SteamRoulette.Tests;

public class AchievementsClientTests
{
    private const string SchemaJson = """
    { "game": { "availableGameStats": { "achievements": [ { "name": "ACH_A" } ] } } }
    """;

    // Serves the schema, and answers the player-progress request with the given status.
    private sealed class StubHandler(HttpStatusCode playerStatus, string playerJson) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            bool isSchema = request.RequestUri!.AbsolutePath.Contains("GetSchemaForGame");
            return Task.FromResult(new HttpResponseMessage(isSchema ? HttpStatusCode.OK : playerStatus)
            {
                Content = new StringContent(isSchema ? SchemaJson : playerJson),
            });
        }
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Failed_Progress_Request_Is_Unknown_Not_Zero_Unlocked(HttpStatusCode status)
    {
        var client = new AchievementsClient(new HttpClient(new StubHandler(status, "")));

        Assert.Null(await client.GetAsync(620, "key", "76561198000000000"));
    }

    [Fact]
    public async Task Successful_Progress_Request_Is_Merged()
    {
        const string playerJson = """
        { "playerstats": { "achievements": [ { "apiname": "ACH_A", "achieved": 1 } ] } }
        """;
        var client = new AchievementsClient(new HttpClient(new StubHandler(HttpStatusCode.OK, playerJson)));

        var result = await client.GetAsync(620, "key", "76561198000000000");

        Assert.Equal(1, result?.UnlockedCount);
    }
}
