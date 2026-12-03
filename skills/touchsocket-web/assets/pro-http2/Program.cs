using TouchSocket.Core;
using TouchSocket.Http;
using TouchSocket.Sockets;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
using var listener = new MemoryTransportListener();
await using var server = new HttpServer(listener);
server.PluginManager.AddHttpPlugin(async (_, e) =>
    await e.Context.Response.FromText("Hello HTTP/2").AnswerAsync(deadline.Token));
await server.StartAsync(deadline.Token);
try
{
    await using var client = new HttpTransportClient(listener.CreateConnector()) { Version = TouchSocket.Http.HttpVersion.Http2 };
    await client.ConnectAsync(deadline.Token);
    using (var response = await client.RequestAsync(new HttpRequest().InitHeaders().AsGet().SetUrl("/h2"), deadline.Token))
    {
        if (response.Response.ProtocolVersion != "2" || await response.Response.GetBodyAsync(deadline.Token) != "Hello HTTP/2")
            throw new InvalidDataException("HTTP/2 response mismatch");
    }
    await client.CloseAsync("Demo complete", deadline.Token);
    Console.WriteLine("PRO_HTTP2_PASS");
}
finally { await server.StopAsync(); }
