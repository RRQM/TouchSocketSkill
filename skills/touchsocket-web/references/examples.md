# 内置完整示例

以下代码与工程随本技能分发，不需要框架源码或外部文档。安装 .NET 10 SDK 后，在本技能目录运行下列命令；第一次运行会还原正常的 NuGet 依赖。每个工程在项目配置中固定自己的包基线，不要求已有业务项目升级到此版本。

可通过 `-p:TouchSocketSampleVersion=目标版本` 修改样板包版本；先构建验证 API 差异。实际项目保留原目标框架和中央包管理；需要旧框架时调整不受支持的等待/流 API。

## HTTP 插件与客户端

包基线：`5.0.0-beta.310`。

验证 /hello 返回正文及 /missing 返回 404；不依赖浏览器或外部服务。

```powershell
dotnet run --project assets/http-loopback/Demo.csproj -c Release
```

成功标记：`HTTP_LOOPBACK_PASS`。

完整项目：[Demo.csproj](../assets/http-loopback/Demo.csproj)。依赖及编译配置：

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
    <PackageReference Include="TouchSocket.Http" Version="$(TouchSocketSampleVersion)" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/http-loopback/Program.cs)；可复制到目标消费工程：

```csharp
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
```

## Pro HttpServer / HttpTransportClient

包基线：`5.0.0-beta.328`。编译与运行需有效 Pro 授权；首次构建生成 TouchSocketPro.props 后在本机填写许可证及要求的应用名，再重新构建。不要分发真实许可证；Debug 编译不等于允许无授权运行。

完整内存传输 HTTP 双端，连续两次请求验证响应读取与释放。

```powershell
dotnet run --project assets/pro-http/Demo.csproj -c Release
```

成功标记：`PRO_HTTP_PASS`。

完整项目：[Demo.csproj](../assets/pro-http/Demo.csproj)。依赖及编译配置：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TouchSocketSampleVersion Condition="'$(TouchSocketSampleVersion)' == ''">5.0.0-beta.328</TouchSocketSampleVersion>
    <LangVersion>14.0</LangVersion>
    <DefineConstants>$(DefineConstants);TSP_HTTP</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="TouchSocketPro" Version="$(TouchSocketSampleVersion)" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/pro-http/Program.cs)；可复制到目标消费工程：

```csharp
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
```

## Pro HTTP/2 双端

包基线：`5.0.0-beta.328`。编译与运行需有效 Pro 授权；首次构建生成 TouchSocketPro.props 后在本机填写许可证及要求的应用名，再重新构建。不要分发真实许可证；Debug 编译不等于允许无授权运行。

显式 HTTP/2 前言模式，验证响应协议版本和正文。

```powershell
dotnet run --project assets/pro-http2/Demo.csproj -c Release
```

成功标记：`PRO_HTTP2_PASS`。

完整项目：[Demo.csproj](../assets/pro-http2/Demo.csproj)。依赖及编译配置：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TouchSocketSampleVersion Condition="'$(TouchSocketSampleVersion)' == ''">5.0.0-beta.328</TouchSocketSampleVersion>
    <LangVersion>14.0</LangVersion>
    <DefineConstants>$(DefineConstants);TSP_HTTP</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="TouchSocketPro" Version="$(TouchSocketSampleVersion)" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/pro-http2/Program.cs)；可复制到目标消费工程：

```csharp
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
```

## Pro HTTP 升级 WebSocket

包基线：`5.0.0-beta.328`。编译与运行需有效 Pro 授权；首次构建生成 TouchSocketPro.props 后在本机填写许可证及要求的应用名，再重新构建。不要分发真实许可证；Debug 编译不等于允许无授权运行。

服务端升级、客户端校验、文本回显与关闭完整闭环。

```powershell
dotnet run --project assets/pro-websocket/Demo.csproj -c Release
```

成功标记：`PRO_WEBSOCKET_PASS`。

完整项目：[Demo.csproj](../assets/pro-websocket/Demo.csproj)。依赖及编译配置：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TouchSocketSampleVersion Condition="'$(TouchSocketSampleVersion)' == ''">5.0.0-beta.328</TouchSocketSampleVersion>
    <LangVersion>14.0</LangVersion>
    <DefineConstants>$(DefineConstants);TSP_HTTP</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="TouchSocketPro" Version="$(TouchSocketSampleVersion)" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/pro-websocket/Program.cs)；可复制到目标消费工程：

```csharp
using System.Net.WebSockets;
using System.Text;
using TouchSocket.Core;
using TouchSocket.Http;
using TouchSocket.Http.WebSockets;
using TouchSocket.Sockets;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
using var listener = new MemoryTransportListener();
await using var server = new HttpServer(listener);
server.PluginManager.AddHttpPlugin(async (peer, _) =>
{
    var result = await peer.SwitchProtocolToWebSocketAsync(true);
    if (!result.IsSuccess) throw new IOException(result.ToString());
});
server.PluginManager.AddWebSocketReceivedPlugin(async (socket, e) =>
    await socket.SendAsync(e.DataFrame, true, deadline.Token));
await server.StartAsync(deadline.Token);
try
{
    await using var client = new HttpTransportClient(listener.CreateConnector());
    await client.ConnectAsync(deadline.Token);
    var socket = await client.UpgradeToWebSocketAsync("/ws", deadline.Token);
    using var payload = new ByteBlock(128);
    payload.Write("Hello WebSocket"u8);
    await socket.SendAsync(new WSDataFrame(payload.Memory) { Opcode = WSDataType.Text, FIN = true }, true, deadline.Token);
    using (var response = await socket.ReadAsync(deadline.Token))
    {
        if (Encoding.UTF8.GetString(response.DataFrame.PayloadData.Span) != "Hello WebSocket")
            throw new InvalidDataException("WebSocket echo mismatch");
    }
    await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Demo complete", deadline.Token);
    await client.Completion.WaitAsync(deadline.Token);
    Console.WriteLine("PRO_WEBSOCKET_PASS");
}
finally { await server.StopAsync(); }
```

## Pro Socket.IO 服务端与客户端

包基线：`5.0.0-beta.328`。编译与运行需有效 Pro 授权；首次构建生成 TouchSocketPro.props 后在本机填写许可证及要求的应用名，再重新构建。不要分发真实许可证；Debug 编译不等于允许无授权运行。

Socket.IO V4 polling 事件收发；服务端包含按需 Ack 处理，不代表第三方互通已验证。

```powershell
dotnet run --project assets/pro-socketio/Demo.csproj -c Release
```

成功标记：`PRO_SOCKETIO_PASS`。

完整项目：[Demo.csproj](../assets/pro-socketio/Demo.csproj)。依赖及编译配置：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TouchSocketSampleVersion Condition="'$(TouchSocketSampleVersion)' == ''">5.0.0-beta.328</TouchSocketSampleVersion>
    <LangVersion>14.0</LangVersion>
    <DefineConstants>$(DefineConstants);TSP_SOCKETIO</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="TouchSocketPro" Version="$(TouchSocketSampleVersion)" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/pro-socketio/Program.cs)；可复制到目标消费工程：

```csharp
using System.Net;
using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using TouchSocket.Core;
using TouchSocket.Http;
using TouchSocket.SocketIo;
using TouchSocket.Sockets;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
var messages = Channel.CreateBounded<string>(1);
using var service = new HttpService();
await service.SetupAsync(new TouchSocketConfig().SetListenIPHosts("127.0.0.1:0")
    .ConfigureContainer(services => services.AddSocketIoService())
    .ConfigurePlugins(plugins =>
    {
        plugins.UseSocketIoServer(options => options.SetUrl("/socket.io/"));
        plugins.AddSocketIoReceivedPlugin(async (_, e) =>
        {
            if (e.Event == "hello")
            {
                if (!messages.Writer.TryWrite(e.GetValue<string>(0))) throw new IOException("Extra event");
                if (e.CanAck) await e.AckAsync(["ack-ok"], deadline.Token);
            }
            await e.InvokeNext();
        });
    }));
await service.StartAsync(deadline.Token);
try
{
    var port = ((IPEndPoint)service.Monitors.Single().Socket.LocalEndPoint!).Port;
    using var client = new SocketIoClient();
    await client.SetupAsync(new TouchSocketConfig().SetRemoteIPHost($"http://127.0.0.1:{port}/socket.io/")
        .SetSocketIoOption(options =>
        {
            options.EIO = EngineIoVersion.V4;
            options.Transport = EngineIoTransportType.Polling;
            options.AutoUpgrade = false;
        }));
    await client.ConnectAsync(deadline.Token);
    await client.EmitAsync("hello", ["TouchSocket"], deadline.Token);
    if (await messages.Reader.ReadAsync(deadline.Token) != "TouchSocket") throw new InvalidDataException("Socket.IO event mismatch");
    await client.CloseAsync("Demo complete", deadline.Token);
    Console.WriteLine("PRO_SOCKETIO_PASS");
}
finally { await service.StopAsync(); }
```
