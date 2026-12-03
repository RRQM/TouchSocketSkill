# 内置完整示例

以下代码与工程随本技能分发，不需要框架源码或外部文档。安装 .NET 10 SDK 后，在本技能目录运行下列命令；第一次运行会还原正常的 NuGet 依赖。每个工程在项目配置中固定自己的包基线，不要求已有业务项目升级到此版本。

可通过 `-p:TouchSocketSampleVersion=目标版本` 修改样板包版本；先构建验证 API 差异。实际项目保留原目标框架和中央包管理；需要旧框架时调整不受支持的等待/流 API。

## TCP 服务端

包基线：`5.0.0-beta.310`。

在本专项根目录启动服务端，另一终端运行客户端；默认端口 7789，服务端按 Enter 停止。

```powershell
dotnet run --project assets/tcp-echo/server/Demo.csproj -c Release
```

成功标记：`TCP_READY`。

完整项目：[Demo.csproj](../assets/tcp-echo/server/Demo.csproj)。依赖及编译配置：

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
    <PackageReference Include="TouchSocket" Version="$(TouchSocketSampleVersion)" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/tcp-echo/server/Program.cs)；可复制到目标消费工程：

```csharp
using System.Net;
using System.Text;
using TouchSocket.Core;
using TouchSocket.Sockets;

try
{
    var port = args.Length > 0 ? int.Parse(args[0]) : 7789;
    using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(5));
    using var service = new TcpService();
    service.Received = async (session, e) =>
    {
        Console.WriteLine($"RECEIVED {Encoding.UTF8.GetString(e.Memory.Span)}");
        await session.SendAsync(e.Memory, deadline.Token);
    };
    await service.SetupAsync(new TouchSocketConfig()
        .SetListenIPHosts($"127.0.0.1:{port}")
        .SetSingleStreamDataHandlingAdapter(() => new TerminatorPackageAdapter("\n")));
    await service.StartAsync(deadline.Token);
    var actualPort = ((IPEndPoint)service.Monitors.Single().Socket.LocalEndPoint!).Port;
    Console.WriteLine($"TCP_READY {actualPort}");
    try { await Console.In.ReadLineAsync(deadline.Token); }
    catch (OperationCanceledException) when (deadline.IsCancellationRequested) { }
    finally
    {
        await service.StopAsync();
        Console.WriteLine("TCP_STOPPED");
    }
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"TCP_SERVER_ERROR {ex.Message}");
    return 1;
}
```

## TCP 客户端

包基线：`5.0.0-beta.310`。

先运行同包服务端，再运行客户端；自动核对 UTF-8 回显并退出。

```powershell
dotnet run --project assets/tcp-echo/client/Demo.csproj -c Release
```

成功标记：`TCP_PASS`。

完整项目：[Demo.csproj](../assets/tcp-echo/client/Demo.csproj)。依赖及编译配置：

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
    <PackageReference Include="TouchSocket" Version="$(TouchSocketSampleVersion)" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/tcp-echo/client/Program.cs)；可复制到目标消费工程：

```csharp
using System.Text;
using System.Threading.Channels;
using TouchSocket.Core;
using TouchSocket.Sockets;

try
{
    var port = args.Length > 0 ? int.Parse(args[0]) : 7789;
    const string message = "你好，TouchSocket";
    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
    using var client = new TcpClient();
    var received = Channel.CreateBounded<string>(1);
    client.Received = (_, e) =>
    {
        if (!received.Writer.TryWrite(Encoding.UTF8.GetString(e.Memory.Span)))
            throw new InvalidDataException("Unexpected extra response");
        return Task.CompletedTask;
    };
    await client.SetupAsync(new TouchSocketConfig()
        .SetRemoteIPHost($"tcp://127.0.0.1:{port}")
        .SetSingleStreamDataHandlingAdapter(() => new TerminatorPackageAdapter("\n")));
    await client.ConnectAsync(deadline.Token);
    await client.SendAsync(Encoding.UTF8.GetBytes(message), deadline.Token);
    var reply = await received.Reader.ReadAsync(deadline.Token);
    if (reply != message) throw new InvalidDataException($"回显不一致：{reply}");
    Console.WriteLine($"ECHO {reply}");
    await client.CloseAsync("示例完成");
    Console.WriteLine("TCP_PASS");
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"TCP_CLIENT_ERROR {ex.Message}");
    return 1;
}
```
