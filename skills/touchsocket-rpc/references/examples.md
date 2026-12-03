# 内置完整示例

以下代码与工程随本技能分发，不需要框架源码或外部文档。安装 .NET 10 SDK 后，在本技能目录运行下列命令；第一次运行会还原正常的 NuGet 依赖。每个工程在项目配置中固定自己的包基线，不要求已有业务项目升级到此版本。

可通过 `-p:TouchSocketSampleVersion=目标版本` 修改样板包版本；先构建验证 API 差异。实际项目保留原目标框架和中央包管理；需要旧框架时调整不受支持的等待/流 API。

## DMTP RPC 往返

包基线：`5.0.0-beta.310`。

包含服务定义、RpcStore 注册、协议插件和真实 Add 远程调用。

```powershell
dotnet run --project assets/dmtp-loopback/Demo.csproj -c Release
```

成功标记：`DMTP_LOOPBACK_PASS`。

完整项目：[Demo.csproj](../assets/dmtp-loopback/Demo.csproj)。依赖及编译配置：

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
    <PackageReference Include="TouchSocket.Dmtp" Version="$(TouchSocketSampleVersion)" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/dmtp-loopback/Program.cs)；可复制到目标消费工程：

```csharp
using System.Net;
using Microsoft.Extensions.DependencyInjection;
using TouchSocket.Core;
using TouchSocket.Dmtp;
using TouchSocket.Dmtp.Rpc;
using TouchSocket.Rpc;
using TouchSocket.Sockets;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
using var service = new TcpDmtpService();
await service.SetupAsync(new TouchSocketConfig().SetListenIPHosts("127.0.0.1:0")
    .ConfigureContainer(services => services.AddRpcStore(store => store.RegisterServer<Calculator>()))
    .ConfigurePlugins(plugins => plugins.UseDmtpRpc()));
await service.StartAsync(deadline.Token);
try
{
    var port = ((IPEndPoint)service.Monitors.Single().Socket.LocalEndPoint!).Port;
    using var client = new TcpDmtpClient();
    await client.SetupAsync(new TouchSocketConfig().SetRemoteIPHost($"127.0.0.1:{port}")
        .ConfigurePlugins(plugins => plugins.UseDmtpRpc()));
    await client.ConnectAsync(deadline.Token);
    var result = await client.GetDmtpRpcActor().InvokeTAsync<int>("Add", InvokeOption.WaitInvoke, 10, 20);
    if (result != 30) throw new InvalidDataException($"Unexpected RPC result: {result}");
    await client.CloseAsync("Demo completed");
    Console.WriteLine("DMTP_LOOPBACK_PASS");
}
finally { await service.StopAsync(); }

public sealed class Calculator : SingletonRpcServer
{
    [DmtpRpc(InvokeKey = "Add")]
    public int Add(int left, int right) => left + right;
}
```

## Pro DMTP 通用宿主与双向 RPC

包基线：`5.0.0-beta.328`。编译与运行需有效 Pro 授权；首次构建生成 TouchSocketPro.props 后在本机填写许可证及要求的应用名，再重新构建。不要分发真实许可证；Debug 编译不等于允许无授权运行。

包含验证令牌、双端 RpcStore、协议插件、正向及反向远程调用。

```powershell
dotnet run --project assets/pro-dmtp/Demo.csproj -c Release
```

成功标记：`PRO_DMTP_PASS`。

完整项目：[Demo.csproj](../assets/pro-dmtp/Demo.csproj)。依赖及编译配置：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TouchSocketSampleVersion Condition="'$(TouchSocketSampleVersion)' == ''">5.0.0-beta.328</TouchSocketSampleVersion>
    <LangVersion>14.0</LangVersion>
    <DefineConstants>$(DefineConstants);TSP_DMTP</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="TouchSocketPro" Version="$(TouchSocketSampleVersion)" />
  </ItemGroup>
</Project>
```

### ExtensionRecipes.cs

[内置文件](../assets/pro-dmtp/ExtensionRecipes.cs)；可复制到目标消费工程：

```csharp
using TouchSocket.Core;
using TouchSocket.Dmtp;
using TouchSocket.Dmtp.FileTransfer;
using TouchSocket.Dmtp.RemoteAccess;
using TouchSocket.Dmtp.RemoteStream;
using TouchSocket.Dmtp.RouterPackages;

// 可按业务移植的扩展片段；示例 Main 不自动暴露远程文件或路径访问。
internal static class ExtensionRecipes
{
    public static void RegisterFeatures(IPluginManager plugins)
    {
        plugins.UseDmtpFileTransfer();
        plugins.UseDmtpRemoteStream();
        plugins.UseDmtpRemoteAccess();
        plugins.UseDmtpRouterPackage();
    }

    public static async Task PullAsync(DmtpClient client, string remotePath, string localPath, CancellationToken token)
    {
        var result = await client.GetDmtpFileTransferActor().PullFileAsync(new FileOperator
        { ResourcePath = remotePath, SavePath = localPath, Token = token, TryCount = 0 });
        if (!result.IsSuccess) throw new IOException(result.Message);
    }

    public static async Task<int> ReadRemoteAsync(DmtpClient client, Memory<byte> destination, CancellationToken token)
    {
        using var stream = await client.GetDmtpRemoteStreamActor().LoadRemoteStreamAsync(new Metadata(), token);
        return await stream.ReadAsync(destination, token);
    }
}
```

### Program.cs

[内置文件](../assets/pro-dmtp/Program.cs)；可复制到目标消费工程：

```csharp
using Microsoft.Extensions.DependencyInjection;
using TouchSocket.Core;
using TouchSocket.Dmtp;
using TouchSocket.Dmtp.Rpc;
using TouchSocket.Rpc;
using TouchSocket.Sockets;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
using var listener = new MemoryTransportListener();
var token = Guid.NewGuid().ToString("N");
await using var server = new DmtpServer(listener) { VerifyToken = token };
server.Services.AddRpcStore(store => store.RegisterServer<Calculator>());
server.PluginManager.UseDmtpRpc();
await using var client = new DmtpClient(listener.CreateConnector()) { VerifyToken = token };
client.Services.AddRpcStore(store => store.RegisterServer<Calculator>());
client.PluginManager.UseDmtpRpc();
await server.StartAsync(deadline.Token);
try
{
    await client.ConnectAsync(deadline.Token);
    DmtpSessionClient session;
    while (!server.TryGetClient(client.Id, out session)) await Task.Delay(10, deadline.Token);
    var option = new InvokeOption { Token = deadline.Token };
    var forward = await client.GetDmtpRpcActor().InvokeAsync("Add", typeof(int), option, 40, 2);
    var reverse = await session.GetDmtpRpcActor().InvokeAsync("Add", typeof(int), option, 10, 20);
    if (!Equals(forward, 42) || !Equals(reverse, 30)) throw new InvalidDataException("Bidirectional RPC mismatch");
    await client.CloseAsync("Demo complete", deadline.Token);
    Console.WriteLine("PRO_DMTP_PASS");
}
finally { await server.StopAsync(); }

public sealed class Calculator : SingletonRpcServer
{
    [DmtpRpc(MethodInvoke = true)]
    public int Add(int left, int right) => left + right;
}
```
