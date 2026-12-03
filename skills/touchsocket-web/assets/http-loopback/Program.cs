using System.Net;
using TouchSocket.Core;
using TouchSocket.Http;
using TouchSocket.Sockets;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
using var service = new HttpService();
await service.SetupAsync(new TouchSocketConfig().SetListenIPHosts("127.0.0.1:0")
    .ConfigurePlugins(plugins =>
    {
        plugins.Add<HelloPlugin>();
        plugins.UseDefaultHttpServicePlugin();
    }));
await service.StartAsync(deadline.Token);
try
{
    var port = ((IPEndPoint)service.Monitors.Single().Socket.LocalEndPoint!).Port;
    using var client = new System.Net.Http.HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}") };
    using var response = await client.GetAsync("/hello", deadline.Token);
    response.EnsureSuccessStatusCode();
    if (await response.Content.ReadAsStringAsync(deadline.Token) != "Hello TouchSocket")
        throw new InvalidDataException("Wrong HTTP body");
    using var missing = await client.GetAsync("/missing", deadline.Token);
    if (missing.StatusCode != System.Net.HttpStatusCode.NotFound) throw new InvalidDataException("Expected 404");
    Console.WriteLine("HTTP_LOOPBACK_PASS");
}
finally { await service.StopAsync(); }

internal sealed class HelloPlugin : PluginBase, IHttpPlugin
{
    public async Task OnHttpRequest(IHttpSessionClient client, HttpContextEventArgs e)
    {
        if (e.Context.Request.IsGet() && e.Context.Request.UrlEquals("/hello"))
        {
            await e.Context.Response.SetStatusWithSuccess().FromText("Hello TouchSocket").AnswerAsync();
            return;
        }
        await e.InvokeNext();
    }
}
