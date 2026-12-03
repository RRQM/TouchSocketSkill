# 内置完整示例

以下代码与工程随本技能分发，不需要框架源码或外部文档。安装 .NET 10 SDK 后，在本技能目录运行下列命令；第一次运行会还原正常的 NuGet 依赖。每个工程在项目配置中固定自己的包基线，不要求已有业务项目升级到此版本。

可通过 `-p:TouchSocketSampleVersion=目标版本` 修改样板包版本；先构建验证 API 差异。实际项目保留原目标框架和中央包管理；需要旧框架时调整不受支持的等待/流 API。

## MCP HTTP 工具闭环

包基线：`5.0.0-beta.310`。

包含工具定义、服务端和客户端，验证 initialize、list tools 与 Add 调用结果。

```powershell
dotnet run --project assets/mcp-loopback/Demo.csproj -c Release
```

成功标记：`MCP_LOOPBACK_PASS`。

完整项目：[Demo.csproj](../assets/mcp-loopback/Demo.csproj)。依赖及编译配置：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TouchSocketSampleVersion Condition="'$(TouchSocketSampleVersion)' == ''">5.0.0-beta.310</TouchSocketSampleVersion>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="TouchSocket.Mcp" Version="$(TouchSocketSampleVersion)" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/mcp-loopback/Program.cs)；可复制到目标消费工程：

```csharp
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
```

## Pro McpServer / McpClient

包基线：`5.0.0-beta.328`。编译与运行需有效 Pro 授权；首次构建生成 TouchSocketPro.props 后在本机填写许可证及要求的应用名，再重新构建。不要分发真实许可证；Debug 编译不等于允许无授权运行。

完整 Streamable HTTP 内存闭环：初始化、列举工具、调用并检查结构化结果、DELETE 关闭会话。

```powershell
dotnet run --project assets/pro-mcp/Demo.csproj -c Release
```

成功标记：`PRO_MCP_PASS`。

完整项目：[Demo.csproj](../assets/pro-mcp/Demo.csproj)。依赖及编译配置：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TouchSocketSampleVersion Condition="'$(TouchSocketSampleVersion)' == ''">5.0.0-beta.328</TouchSocketSampleVersion>
    <LangVersion>14.0</LangVersion>
    <DefineConstants>$(DefineConstants);TSP_MCP</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="TouchSocketPro" Version="$(TouchSocketSampleVersion)" />
    <PackageReference Include="Microsoft.Extensions.AI.Abstractions" Version="10.2.0" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/pro-mcp/Program.cs)；可复制到目标消费工程：

```csharp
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
```

## Pro MCP ASP.NET Core 宿主

包基线：`5.0.0-beta.328`。编译与运行需有效 Pro 授权；首次构建生成 TouchSocketPro.props 后在本机填写许可证及要求的应用名，再重新构建。不要分发真实许可证；Debug 编译不等于允许无授权运行。

完整 Kestrel 随机端口与 TCP 客户端闭环；宿主拥有监听及服务生命周期。

```powershell
dotnet run --project assets/pro-mcp-host/Demo.csproj -c Release
```

成功标记：`PRO_MCP_HOST_PASS`。

完整项目：[Demo.csproj](../assets/pro-mcp-host/Demo.csproj)。依赖及编译配置：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TouchSocketSampleVersion Condition="'$(TouchSocketSampleVersion)' == ''">5.0.0-beta.328</TouchSocketSampleVersion>
    <LangVersion>14.0</LangVersion>
    <DefineConstants>$(DefineConstants);TSP_MCP;TSP_ASPNETCORE</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="TouchSocketPro" Version="$(TouchSocketSampleVersion)" />
    <PackageReference Include="Microsoft.Extensions.AI.Abstractions" Version="10.2.0" />
    <PackageReference Include="Microsoft.Extensions.Hosting.Abstractions" Version="10.0.0" />
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/pro-mcp-host/Program.cs)；可复制到目标消费工程：

```csharp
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
```
