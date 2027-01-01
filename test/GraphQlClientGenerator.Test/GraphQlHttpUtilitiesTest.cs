namespace GraphQlClientGenerator.Test;

public class GraphQlHttpUtilitiesTest
{
    [Fact]
    public async Task RetrieveSchemaDoesNotDisposeMessageHandler()
    {
        using var messageHandler = new TestMessageHandler("""{ "data": { "__schema": { "types": [] } } }""");
        await GraphQlHttpUtilities.RetrieveSchema(HttpMethod.Post, "https://localhost", messageHandler: messageHandler, cancellationToken: TestContext.Current.CancellationToken);
        messageHandler.IsDisposed.ShouldBeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("<html></html>")]
    public async Task RetrieveSchemaFromUnexpectedResponse(string content)
    {
        using var messageHandler = new TestMessageHandler(content);
        var exception = await Should.ThrowAsync<ArgumentException>(GraphQlHttpUtilities.RetrieveSchema(HttpMethod.Post, "https://localhost", messageHandler: messageHandler, cancellationToken: TestContext.Current.CancellationToken));
        exception.Message.ShouldBe($"not a GraphQL schema:{Environment.NewLine}{content}");
    }

    private class TestMessageHandler(string content) : HttpMessageHandler
    {
        public bool IsDisposed { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage { Content = new StringContent(content) });

        protected override void Dispose(bool disposing) => IsDisposed = true;
    }
}
