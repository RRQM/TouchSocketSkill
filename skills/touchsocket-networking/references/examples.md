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

包基线：`5.0.0-beta.349`。编译与运行需有效 Pro 授权；首次构建生成 TouchSocketPro.props 后在本机填写许可证及要求的应用名，再重新构建。不要分发真实许可证；Debug 编译不等于允许无授权运行。

完整内存管道双端，通过 PipeOptions 属性配置背压，首次启动采集；按实际读取长度 AdvanceTo。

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
    <TouchSocketSampleVersion Condition="'$(TouchSocketSampleVersion)' == ''">5.0.0-beta.349</TouchSocketSampleVersion>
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
using var listener = new MemoryTransportListener
{
    PipeOptions = new System.IO.Pipelines.PipeOptions(pauseWriterThreshold: 65536, resumeWriterThreshold: 32768)
};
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

## Pro KCP 可靠字节流回显

包基线：`5.0.0-beta.349`。编译与运行需有效 Pro 授权；首次构建生成 TouchSocketPro.props 后在本机填写许可证及要求的应用名，再重新构建。不要分发真实许可证；Debug 编译不等于允许无授权运行。

直接设置 Conv、Mtu、窗口与资源属性；回环传输 128 KiB，客户端先发首包，按长度验证可靠字节流；KCP 关闭不产生远端 EOF。

```powershell
dotnet run --project assets/pro-kcp/Demo.csproj -c Release
```

成功标记：`PRO_KCP_PASS`。

完整项目：[Demo.csproj](../assets/pro-kcp/Demo.csproj)。依赖及编译配置：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TouchSocketSampleVersion Condition="'$(TouchSocketSampleVersion)' == ''">5.0.0-beta.349</TouchSocketSampleVersion>
    <LangVersion>14.0</LangVersion>
    <DefineConstants>$(DefineConstants);</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="TouchSocketPro" Version="$(TouchSocketSampleVersion)" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/pro-kcp/Program.cs)；可复制到目标消费工程：

```csharp
using System.Buffers;
using System.Net;
using TouchSocket.Sockets;

using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
var listener = new KcpTransportListener(new IPEndPoint(IPAddress.Loopback, 0))
{
    Conv = 42,
    Mtu = 1200,
    Interval = 10,
    SendWindow = 128,
    ReceiveWindow = 128,
    MaxPendingSegments = 64,
    ReceiveQueueCapacity = 256,
    MaxConnections = 128,
    IdleTimeout = TimeSpan.FromSeconds(30)
};
await using var server = new PipelineEventServer(listener)
{
    Received = async (session, buffer, token) =>
    {
        foreach (var segment in buffer) session.Output.Write(segment.Span);
        await session.Output.FlushAsync(token);
    }
};
await server.StartAsync(timeout.Token);
var port = ((IPEndPoint)listener.LocalEndPoint).Port;
var connector = new KcpTransportConnector(new IPHost(IPAddress.Loopback, port))
{
    Conv = 42,
    Mtu = 1200,
    MaxPendingSegments = 64,
    BindIPHost = new IPHost(IPAddress.Loopback, 0)
};
await using var client = new PipelineClient(connector);
await client.ConnectAsync(timeout.Token);
try
{
    // 本地就绪后主动发送首包，服务端才能发现会话。数据长度跨越多个 KCP 分片。
    var expected = new byte[128 * 1024];
    for (var i = 0; i < expected.Length; i++) expected[i] = (byte)(i * 31);
    var sending = client.Output.WriteAsync(expected, timeout.Token).AsTask();
    var received = 0;
    while (received < expected.Length)
    {
        var read = await client.Input.ReadAsync(timeout.Token);
        var count = (int)Math.Min(read.Buffer.Length, expected.Length - received);
        var data = read.Buffer.Slice(0, count);
        try
        {
            if (read.IsCanceled) throw new OperationCanceledException(timeout.Token);
            foreach (var segment in data)
            {
                if (!segment.Span.SequenceEqual(expected.AsSpan(received, segment.Length)))
                    throw new InvalidDataException("KCP 回显内容或顺序不一致");
                received += segment.Length;
            }
            if (read.IsCompleted && received < expected.Length) throw new EndOfStreamException();
        }
        finally { client.Input.AdvanceTo(data.End); }
    }
    await sending;
    Console.WriteLine($"PRO_KCP_PASS bytes={received}");
}
finally
{
    await client.CloseAsync(cancellationToken: timeout.Token);
    await client.Input.CompleteAsync();
    await client.Output.CompleteAsync();
    await server.StopAsync(timeout.Token);
}
```

## Pro UDP 数据报与空报文

包基线：`5.0.0-beta.349`。编译与运行需有效 Pro 授权；首次构建生成 TouchSocketPro.props 后在本机填写许可证及要求的应用名，再重新构建。不要分发真实许可证；Debug 编译不等于允许无授权运行。

直接设置队列容量、连接上限及空闲超时；监听器启动后读取端口，逐段刷新并验证空数据报；本地回显不代表公网可靠送达。

```powershell
dotnet run --project assets/pro-udp/Demo.csproj -c Release
```

成功标记：`PRO_UDP_PASS`。

完整项目：[Demo.csproj](../assets/pro-udp/Demo.csproj)。依赖及编译配置：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TouchSocketSampleVersion Condition="'$(TouchSocketSampleVersion)' == ''">5.0.0-beta.349</TouchSocketSampleVersion>
    <LangVersion>14.0</LangVersion>
    <DefineConstants>$(DefineConstants);</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="TouchSocketPro" Version="$(TouchSocketSampleVersion)" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/pro-udp/Program.cs)；可复制到目标消费工程：

```csharp
using System.Buffers;
using System.Net;
using System.Text;
using TouchSocket.Sockets;

using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
var listener = new UdpTransportListener("127.0.0.1:0")
{
    ReceiveQueueCapacity = 32,
    MaxConnections = 128,
    IdleTimeout = TimeSpan.FromSeconds(30)
};
await using var server = new PipelineEventServer(listener)
{
    Received = async (session, buffer, token) =>
    {
        // 每段是一份数据报；逐段刷新，保留空数据报和原来的边界。
        foreach (var packet in buffer)
        {
            session.Output.Write(packet.Span);
            await session.Output.FlushAsync(token);
        }
    }
};
await server.StartAsync(timeout.Token);
var port = ((IPEndPoint)listener.LocalEndPoint).Port;
await using var client = new PipelineClient(new UdpTransportConnector($"127.0.0.1:{port}"));
await client.ConnectAsync(timeout.Token);
try
{
    foreach (var payload in new[] { Array.Empty<byte>(), Encoding.UTF8.GetBytes("UDP"), Array.Empty<byte>() })
    {
        client.Output.Write(payload);
        await client.Output.FlushAsync(timeout.Token);
        var read = await client.Input.ReadAsync(timeout.Token);
        try
        {
            if (read.IsCanceled) throw new OperationCanceledException(timeout.Token);
            var position = read.Buffer.Start;
            if (!read.Buffer.TryGet(ref position, out var packet)
                || !packet.Span.SequenceEqual(payload) || read.Buffer.TryGet(ref position, out _))
            {
                throw new InvalidDataException("UDP 数据报内容或边界不一致");
            }
            Console.WriteLine($"UDP 回显 {packet.Length} 字节");
        }
        finally { client.Input.AdvanceTo(read.Buffer.End); }
    }
}
finally
{
    await client.Input.CompleteAsync();
    await client.Output.CompleteAsync();
}
await client.CloseAsync(cancellationToken: timeout.Token);
await server.StopAsync(timeout.Token);
Console.WriteLine("PRO_UDP_PASS");
```
