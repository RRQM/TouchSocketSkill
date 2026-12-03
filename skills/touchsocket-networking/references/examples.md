# 内置完整示例

以下代码与工程随本技能分发，不需要框架源码或外部文档。安装 .NET 10 SDK 后，在本技能目录运行下列命令；第一次运行会还原正常的 NuGet 依赖。每个工程在项目配置中固定自己的包基线，不要求已有业务项目升级到此版本。

可通过 `-p:TouchSocketSampleVersion=目标版本` 修改样板包版本；先构建验证 API 差异。实际项目保留原目标框架和中央包管理；需要旧框架时调整不受支持的等待/流 API。

## TCP 自动回显

包基线：`5.0.0-beta.310`。

同进程启动真实双端，终止符适配器分帧，核对正文并释放连接。

```powershell
dotnet run --project assets/tcp-loopback/Demo.csproj -c Release
```

成功标记：`TCP_LOOPBACK_PASS`。

完整项目：[Demo.csproj](../assets/tcp-loopback/Demo.csproj)。依赖及编译配置：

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

[内置文件](../assets/tcp-loopback/Program.cs)；可复制到目标消费工程：

```csharp
using System.Net;
using System.Text;
using System.Threading.Channels;
using TouchSocket.Core;
using TouchSocket.Sockets;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
using var service = new TcpService();
service.Received = async (session, e) => await session.SendAsync(e.Memory, deadline.Token);
await service.SetupAsync(new TouchSocketConfig()
    .SetListenIPHosts("127.0.0.1:0")
    .SetSingleStreamDataHandlingAdapter(() => new TerminatorPackageAdapter("\n")));
await service.StartAsync(deadline.Token);
try
{
    var port = ((IPEndPoint)service.Monitors.Single().Socket.LocalEndPoint!).Port;
    using var client = new TouchSocket.Sockets.TcpClient();
    var replies = Channel.CreateBounded<string>(1);
    client.Received = (_, e) =>
    {
        // 回调结束前转成由业务持有的数据；不要保存 e.Memory。
        if (!replies.Writer.TryWrite(Encoding.UTF8.GetString(e.Memory.Span)))
            throw new InvalidOperationException("Unexpected extra response");
        return Task.CompletedTask;
    };
    await client.SetupAsync(new TouchSocketConfig()
        .SetRemoteIPHost($"127.0.0.1:{port}")
        .SetSingleStreamDataHandlingAdapter(() => new TerminatorPackageAdapter("\n")));
    await client.ConnectAsync(deadline.Token);
    const string message = "你好，TouchSocket";
    await client.SendAsync(Encoding.UTF8.GetBytes(message), deadline.Token);
    var reply = await replies.Reader.ReadAsync(deadline.Token);
    if (reply != message) throw new InvalidDataException("Echo mismatch");
    await client.CloseAsync("Demo completed");
    Console.WriteLine("TCP_LOOPBACK_PASS");
}
finally { await service.StopAsync(); }
```

## Pro Pipeline 内存回显

包基线：`5.0.0-beta.328`。编译与运行需有效 Pro 授权；首次构建生成 TouchSocketPro.props 后在本机填写许可证及要求的应用名，再重新构建。不要分发真实许可证；Debug 编译不等于允许无授权运行。

完整管道双端，按实际读取长度 AdvanceTo；可替换成 TCP、NamedPipe 等匹配的连接器/监听器。

```powershell
dotnet run --project assets/pro-pipeline/Demo.csproj -c Release
```

成功标记：`PRO_PIPELINE_PASS`。

完整项目：[Demo.csproj](../assets/pro-pipeline/Demo.csproj)。依赖及编译配置：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TouchSocketSampleVersion Condition="'$(TouchSocketSampleVersion)' == ''">5.0.0-beta.328</TouchSocketSampleVersion>
    <LangVersion>14.0</LangVersion>
    <DefineConstants>$(DefineConstants);</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="TouchSocketPro" Version="$(TouchSocketSampleVersion)" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/pro-pipeline/Program.cs)；可复制到目标消费工程：

```csharp
using System.Buffers;
using System.Text;
using TouchSocket.Sockets;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
using var listener = new MemoryTransportListener();
await using var server = new PipelineEventServer(listener)
{
    Received = async (session, buffer, token) =>
    {
        foreach (var segment in buffer) session.Output.Write(segment.Span);
        await session.Output.FlushAsync(token);
    }
};
await server.StartAsync(deadline.Token);
try
{
    await using var client = new PipelineClient(listener.CreateConnector());
    await client.ConnectAsync(deadline.Token);
    var expected = Encoding.UTF8.GetBytes("Pipeline 回显");
    await client.Output.WriteAsync(expected, deadline.Token);
    var actual = new byte[expected.Length];
    var received = 0;
    while (received < actual.Length)
    {
        var read = await client.Input.ReadAsync(deadline.Token);
        var count = (int)Math.Min(read.Buffer.Length, actual.Length - received);
        read.Buffer.Slice(0, count).CopyTo(actual.AsSpan(received));
        var consumed = read.Buffer.GetPosition(count);
        client.Input.AdvanceTo(consumed, consumed);
        received += count;
        if (read.IsCanceled || (read.IsCompleted && received < actual.Length)) throw new EndOfStreamException();
    }
    if (!actual.AsSpan().SequenceEqual(expected)) throw new InvalidDataException("Pipeline echo mismatch");
    await client.CloseAsync(cancellationToken: deadline.Token);
    Console.WriteLine("PRO_PIPELINE_PASS");
}
finally { await server.StopAsync(); }
```

## Pro Unix Domain Socket 回显

包基线：`5.0.0-beta.328`。编译与运行需有效 Pro 授权；首次构建生成 TouchSocketPro.props 后在本机填写许可证及要求的应用名，再重新构建。不要分发真实许可证；Debug 编译不等于允许无授权运行。

需要系统及运行时支持 Unix Domain Socket；使用唯一套接字路径，不覆盖已有文件，停止后检查路径释放。

```powershell
dotnet run --project assets/pro-unixsocket/Demo.csproj -c Release
```

成功标记：`PRO_UNIXSOCKET_PASS`。

完整项目：[Demo.csproj](../assets/pro-unixsocket/Demo.csproj)。依赖及编译配置：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TouchSocketSampleVersion Condition="'$(TouchSocketSampleVersion)' == ''">5.0.0-beta.328</TouchSocketSampleVersion>
    <LangVersion>14.0</LangVersion>
    <DefineConstants>$(DefineConstants);</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="TouchSocketPro" Version="$(TouchSocketSampleVersion)" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/pro-unixsocket/Program.cs)；可复制到目标消费工程：

```csharp
using System.Buffers;
using System.Net.Sockets;
using System.Text;
using TouchSocket.Sockets;

if (!Socket.OSSupportsUnixDomainSockets) throw new PlatformNotSupportedException("Unix Domain Socket unavailable");
using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
// 唯一新路径，不删除或覆盖已有套接字；父目录已存在。
var path = Path.Combine(Path.GetTempPath(), $"tsp-{Guid.NewGuid():N}.sock");
using var listener = new UnixSocketTransportListener(new UnixDomainSocketEndPoint(path));
await using var server = new PipelineEventServer(listener)
{
    Received = async (session, buffer, token) =>
    {
        foreach (var segment in buffer) session.Output.Write(segment.Span);
        await session.Output.FlushAsync(token);
    }
};
await server.StartAsync(deadline.Token);
try
{
    await using var client = new PipelineClient(new UnixSocketTransportConnector(path));
    await client.ConnectAsync(deadline.Token);
    var expected = Encoding.UTF8.GetBytes("UnixSocket 回显");
    await client.Output.WriteAsync(expected, deadline.Token);
    var actual = new byte[expected.Length];
    var received = 0;
    while (received < actual.Length)
    {
        var read = await client.Input.ReadAsync(deadline.Token);
        var count = (int)Math.Min(read.Buffer.Length, actual.Length - received);
        read.Buffer.Slice(0, count).CopyTo(actual.AsSpan(received));
        var consumed = read.Buffer.GetPosition(count);
        client.Input.AdvanceTo(consumed, consumed);
        received += count;
        if (read.IsCanceled || (read.IsCompleted && received < actual.Length)) throw new EndOfStreamException();
    }
    if (!actual.AsSpan().SequenceEqual(expected)) throw new InvalidDataException("UnixSocket echo mismatch");
    await client.CloseAsync(cancellationToken: deadline.Token);
}
finally { await server.StopAsync(); }
if (File.Exists(path)) throw new IOException("Socket path not released");
Console.WriteLine("PRO_UNIXSOCKET_PASS");
```
