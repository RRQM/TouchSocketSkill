using System.ComponentModel;
using System.Net;
using Microsoft.Extensions.DependencyInjection;
using TouchSocket.Core;
using TouchSocket.Http;
using TouchSocket.Mcp;
using TouchSocket.Rpc;
using TouchSocket.Sockets;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
using var service = new HttpService();
await service.SetupAsync(new TouchSocketConfig().SetListenIPHosts("127.0.0.1:0")
    .ConfigureContainer(services => services.AddRpcStore(store => store.RegisterServer<DemoTools>()))
    .ConfigurePlugins(plugins => plugins.UseMcpHttpPlugin(options =>
    {
        options.Path = "/mcp";
        options.ServerOptions.ServerInfo = new McpImplementationInfo { Name = "SkillDemo", Version = "1.0" };
    })));
await service.StartAsync(deadline.Token);
try
{
    var port = ((IPEndPoint)service.Monitors.Single().Socket.LocalEndPoint!).Port;
    using var client = new McpHttpClient();
    await client.SetupAsync(new TouchSocketConfig().SetRemoteIPHost($"http://127.0.0.1:{port}/mcp"));
    await client.ConnectAsync(deadline.Token);
    await client.InitializeAsync(deadline.Token);
    var tools = await client.ListToolsAsync(deadline.Token);
    var add = tools.Tools.Single(tool => tool.Name == nameof(DemoTools.Add));
    var result = await client.CallToolAsync(add.Name, new Dictionary<string, object> { ["a"] = 10, ["b"] = 20 }, deadline.Token);
    if (result.IsError == true || !result.Content.OfType<McpTextContent>().Any(content => content.Text == "30"))
        throw new InvalidDataException("MCP tool result mismatch");
    await client.CloseAsync(deadline.Token);
    Console.WriteLine("MCP_LOOPBACK_PASS");
}
finally { await service.StopAsync(); }

public sealed class DemoTools : SingletonRpcServer
{
    [McpTool]
    [Description("Add two integers")]
    public int Add(int a, int b) => a + b;
}
