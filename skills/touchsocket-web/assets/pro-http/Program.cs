using TouchSocket.Core;
using TouchSocket.Http;
using TouchSocket.Sockets;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
using var listener = new MemoryTransportListener();
await using IHttpServer server = new HttpServer(listener);
server.PluginManager.AddHttpPlugin(async (_, e) =>
    await e.Context.Response.FromText("Hello Pro HTTP").AnswerAsync(deadline.Token));
await server.StartAsync(deadline.Token);
try
{
    await using var client = new HttpTransportClient(listener.CreateConnector()) { Host = "localhost" };
    await client.ConnectAsync(deadline.Token);
    for (var i = 0; i < 2; i++)
    {
        // 每次响应必须读取/释放后，才进行下一次请求。
        using var response = await client.RequestAsync(new HttpRequest().InitHeaders().AsGet().SetUrl("/hello"), deadline.Token);
        if (await response.Response.GetBodyAsync(deadline.Token) != "Hello Pro HTTP")
            throw new InvalidDataException("HTTP response mismatch");
    }
    await client.CloseAsync("Demo complete", deadline.Token);
    Console.WriteLine("PRO_HTTP_PASS");
}
finally { await server.StopAsync(); }
