using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.DependencyInjection;
using TouchSocket.Mcp;
using TouchSocket.Rpc;
using TouchSocket.Sockets;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
using var listener = new MemoryTransportListener();
await using var server = new McpServer(listener)
{
    Path = "/tools",
    ServerInfo = new McpImplementationInfo { Name = "SkillProMcp", Version = "1.0" },
    MaximumRequestBytes = 1024 * 1024
};
// 此反射解析器用于未裁剪控制台；AOT 应提供业务 DTO 的 JSON 源生成元数据。
server.JsonSerializerOptions.TypeInfoResolverChain.Add(new DefaultJsonTypeInfoResolver());
server.Services.AddRpcStore(store => store.RegisterServer<Tools>());
await server.StartAsync(deadline.Token);
try
{
    await using var client = new McpClient(listener.CreateConnector())
    {
        Path = "/tools",
        RequestTimeout = TimeSpan.FromSeconds(5),
        MaximumResponseBytes = 1024 * 1024,
        ClientInfo = new McpImplementationInfo { Name = "SkillProClient", Version = "1.0" }
    };
    await client.ConnectAsync(deadline.Token);
    await client.InitializeAsync(deadline.Token);
    var tools = await client.ListAllToolsAsync(deadline.Token);
    if (!tools.Tools.Any(tool => tool.Name == "Add")) throw new InvalidDataException("Tool missing");
    var result = await client.CallToolAsync("Add", new Dictionary<string, object> { ["left"] = 19, ["right"] = 23 }, deadline.Token);
    if (result.IsError == true || result.StructuredContent?.GetProperty("result").GetInt32() != 42)
        throw new InvalidDataException("MCP result mismatch");
    if (!(await client.CloseAsync(deadline.Token)).IsSuccess) throw new IOException("MCP close failed");
    Console.WriteLine("PRO_MCP_PASS");
}
finally { await server.StopAsync(); }

public sealed class Tools : SingletonRpcServer
{
    [McpTool]
    public int Add(int left, int right) => left + right;
}
