using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using TouchSocket.Mcp;
using TouchSocket.Rpc;
using TouchSocket.Sockets;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Services.AddRpcStore(store => store.RegisterServer<Tools>());
builder.Services.AddMcpServer(server =>
{
    server.Path = "/mcp";
    server.ServerInfo = new McpImplementationInfo { Name = "SkillHostedMcp", Version = "1.0" };
    server.JsonSerializerOptions.TypeInfoResolverChain.Add(new DefaultJsonTypeInfoResolver());
});
await using var app = builder.Build();
app.UseMcp();
await app.StartAsync(deadline.Token);
try
{
    await using var client = new McpClient(new TcpTransportConnector(new IPHost(app.Urls.Single())))
    { Path = "/mcp", RequestTimeout = TimeSpan.FromSeconds(5) };
    await client.ConnectAsync(deadline.Token);
    await client.InitializeAsync(deadline.Token);
    var result = await client.CallToolAsync("Add", new Dictionary<string, object> { ["left"] = 19, ["right"] = 23 }, deadline.Token);
    if (result.IsError == true || result.StructuredContent?.GetProperty("result").GetInt32() != 42)
        throw new InvalidDataException("Hosted MCP result mismatch");
    await client.CloseAsync(deadline.Token);
    Console.WriteLine("PRO_MCP_HOST_PASS");
}
finally { await app.StopAsync(); }

public sealed class Tools : SingletonRpcServer
{
    [McpTool]
    public int Add(int left, int right) => left + right;
}
