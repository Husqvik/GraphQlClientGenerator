namespace GraphQlClientGenerator.Test;

public class GraphQlHttpUtilitiesTest
{
    [Fact]
    public async Task RetrieveSchemaDoesNotDisposeMessageHandler()
    {
        using var messageHandler = new TestMessageHandler();
        await GraphQlHttpUtilities.RetrieveSchema(HttpMethod.Post, "https://localhost", messageHandler: messageHandler, cancellationToken: TestContext.Current.CancellationToken);
        messageHandler.IsDisposed.ShouldBeFalse();
    }

    private class TestMessageHandler : HttpMessageHandler
    {
        public bool IsDisposed { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage { Content = new StringContent("""{ "data": { "__schema": { "types": [] } } }""") });

        protected override void Dispose(bool disposing) => IsDisposed = true;
    }
}
