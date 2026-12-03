# 内置完整示例

以下代码与工程随本技能分发，不需要框架源码或外部文档。安装 .NET 10 SDK 后，在本技能目录运行下列命令；第一次运行会还原正常的 NuGet 依赖。每个工程在项目配置中固定自己的包基线，不要求已有业务项目升级到此版本。

可通过 `-p:TouchSocketSampleVersion=目标版本` 修改样板包版本；先构建验证 API 差异。实际项目保留原目标框架和中央包管理；需要旧框架时调整不受支持的等待/流 API。

## Modbus TCP 主站与单寄存器模拟器

包基线：`5.0.0-beta.310`。

含完整 FC3/FC6 模拟器，主站写后读回 1234；这是模拟闭环，不是 PLC 设备互通验证。

```powershell
dotnet run --project assets/modbus-loopback/Demo.csproj -c Release
```

成功标记：`MODBUS_LOOPBACK_PASS`。

完整项目：[Demo.csproj](../assets/modbus-loopback/Demo.csproj)。依赖及编译配置：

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
    <PackageReference Include="TouchSocket.Modbus" Version="$(TouchSocketSampleVersion)" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/modbus-loopback/Program.cs)；可复制到目标消费工程：

```csharp
using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using TouchSocket.Core;
using TouchSocket.Modbus;
using TouchSocket.Sockets;

// 内置单寄存器模拟器只支持 FC3/FC6，用来验证主站 API；不代表真实 PLC 互通。
using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
using var listener = new TcpListener(IPAddress.Loopback, 0);
listener.Start();
var port = ((IPEndPoint)listener.LocalEndpoint).Port;
var simulator = SimulateAsync(listener, deadline.Token);
try
{
    using var master = new ModbusTcpMaster();
    await master.SetupAsync(new TouchSocketConfig().SetRemoteIPHost($"127.0.0.1:{port}"));
    await master.ConnectAsync(deadline.Token);
    await master.WriteSingleRegisterAsync(1, 0, (short)1234, 5000, deadline.Token);
    var response = await master.ReadHoldingRegistersAsync(1, 0, 1, 5000, deadline.Token);
    if (TouchSocketBitConverter.BigEndian.To<short>(response.Data.Span) != 1234)
        throw new InvalidDataException("Modbus register mismatch");
    await master.CloseAsync("Demo completed");
    await simulator;
    Console.WriteLine("MODBUS_LOOPBACK_PASS");
}
finally
{
    deadline.Cancel();
    listener.Stop();
    try { await simulator; } catch (OperationCanceledException) when (deadline.IsCancellationRequested) { }
}

static async Task SimulateAsync(TcpListener listener, CancellationToken token)
{
    using var peer = await listener.AcceptTcpClientAsync(token);
    await using var stream = peer.GetStream();
    var request = new byte[12];
    short register = 0;
    // 演示严格处理先写后读两个请求，ReadExactlyAsync 负责半包。
    for (var index = 0; index < 2; index++)
    {
        await stream.ReadExactlyAsync(request, token);
        if (BinaryPrimitives.ReadUInt16BigEndian(request.AsSpan(2)) != 0 ||
            BinaryPrimitives.ReadUInt16BigEndian(request.AsSpan(4)) != 6 || request[6] != 1 ||
            BinaryPrimitives.ReadUInt16BigEndian(request.AsSpan(8)) != 0)
            throw new InvalidDataException("Unexpected simulator request");
        if (request[7] == 6)
        {
            register = BinaryPrimitives.ReadInt16BigEndian(request.AsSpan(10));
            await stream.WriteAsync(request, token);
        }
        else if (request[7] == 3 && BinaryPrimitives.ReadUInt16BigEndian(request.AsSpan(10)) == 1)
        {
            var reply = new byte[11];
            request.AsSpan(0, 8).CopyTo(reply);
            BinaryPrimitives.WriteUInt16BigEndian(reply.AsSpan(4), 5);
            reply[8] = 2;
            BinaryPrimitives.WriteInt16BigEndian(reply.AsSpan(9), register);
            await stream.WriteAsync(reply, token);
        }
        else throw new InvalidDataException("Simulator only supports FC3/FC6 at register 0");
    }
}
```

## Pro 通用 Modbus 主从站

包基线：`5.0.0-beta.328`。编译与运行需有效 Pro 授权；首次构建生成 TouchSocketPro.props 后在本机填写许可证及要求的应用名，再重新构建。不要分发真实许可证；Debug 编译不等于允许无授权运行。

完整主从站和内存寄存器，双方显式选择 Mbap 帧格式；RTU 承载需双方选择 Rtu，不能只改端口。

```powershell
dotnet run --project assets/pro-modbus/Demo.csproj -c Release
```

成功标记：`PRO_MODBUS_PASS`。

完整项目：[Demo.csproj](../assets/pro-modbus/Demo.csproj)。依赖及编译配置：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TouchSocketSampleVersion Condition="'$(TouchSocketSampleVersion)' == ''">5.0.0-beta.328</TouchSocketSampleVersion>
    <LangVersion>14.0</LangVersion>
    <DefineConstants>$(DefineConstants);TSP_MODBUS</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="TouchSocketPro" Version="$(TouchSocketSampleVersion)" />
    <PackageReference Include="System.IO.Ports" Version="8.0.0" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/pro-modbus/Program.cs)；可复制到目标消费工程：

```csharp
using TouchSocket.Core;
using TouchSocket.Modbus;
using TouchSocket.Sockets;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
using var listener = new MemoryTransportListener();
await listener.StartAsync(deadline.Token);
try
{
    await using var master = new ModbusMaster(await listener.CreateConnector().ConnectAsync(deadline.Token), ModbusFrameType.Mbap);
    await using var slave = new ModbusSlave(await listener.AcceptAsync(deadline.Token), ModbusFrameType.Mbap);
    slave.AddSlavePoint(new ModbusSlavePoint { SlaveId = 1, DataLocater = new ModbusDataLocater(100, 100, 100, 100) });
    await slave.StartAsync(deadline.Token);
    await master.StartAsync(deadline.Token);
    await master.WriteSingleRegisterAsync(1, 0, (short)1234, 5000, deadline.Token);
    var response = await master.ReadHoldingRegistersAsync(1, 0, 1, 5000, deadline.Token);
    if (TouchSocketBitConverter.BigEndian.To<short>(response.Data.Span) != 1234)
        throw new InvalidDataException("Modbus register mismatch");
    await master.CloseAsync(cancellationToken: deadline.Token);
    await slave.Completion.WaitAsync(deadline.Token);
    Console.WriteLine("PRO_MODBUS_PASS");
}
finally { await listener.StopAsync(); }
```

## Pro S7 服务端与客户端

包基线：`5.0.0-beta.328`。编译与运行需有效 Pro 授权；首次构建生成 TouchSocketPro.props 后在本机填写许可证及要求的应用名，再重新构建。不要分发真实许可证；Debug 编译不等于允许无授权运行。

模拟数据块服务端，读、写、读回核对；不代表真实西门子 CPU 互通。

```powershell
dotnet run --project assets/pro-s7/Demo.csproj -c Release
```

成功标记：`PRO_S7_PASS`。

完整项目：[Demo.csproj](../assets/pro-s7/Demo.csproj)。依赖及编译配置：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TouchSocketSampleVersion Condition="'$(TouchSocketSampleVersion)' == ''">5.0.0-beta.328</TouchSocketSampleVersion>
    <LangVersion>14.0</LangVersion>
    <DefineConstants>$(DefineConstants);TSP_S7</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="TouchSocketPro" Version="$(TouchSocketSampleVersion)" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/pro-s7/Program.cs)；可复制到目标消费工程：

```csharp
using System.Net;
using TouchSocket.Core;
using TouchSocket.S7;
using TouchSocket.Sockets;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
using var server = new S7Server();
var block = server.AddDataBlock(1, 32);
block.Memory.Span[0] = 0x12;
block.Memory.Span[1] = 0x34;
await server.SetupAsync(new TouchSocketConfig().SetListenIPHosts("127.0.0.1:0"));
await server.StartAsync(deadline.Token);
try
{
    var port = ((IPEndPoint)server.Monitors.Single().Socket.LocalEndPoint!).Port;
    using var client = new S7Client();
    await client.SetupAsync(new TouchSocketConfig().SetRemoteIPHost($"127.0.0.1:{port}")
        .SetS7ClientOption(options => { options.Rack = 0; options.Slot = 2; }));
    await client.ConnectAsync(deadline.Token);
    var initial = new byte[2];
    if (!(await client.ReadBytesAsync(1, 0, initial)).IsSuccess || !initial.AsSpan().SequenceEqual(new byte[] { 0x12, 0x34 }))
        throw new InvalidDataException("S7 initial read failed");
    if (!(await client.WriteBytesAsync(1, 2, new byte[] { 0xAB, 0xCD })).IsSuccess) throw new IOException("S7 write failed");
    var actual = new byte[4];
    if (!(await client.ReadBytesAsync(1, 0, actual)).IsSuccess || !actual.AsSpan().SequenceEqual(new byte[] { 0x12, 0x34, 0xAB, 0xCD }))
        throw new InvalidDataException("S7 read-back mismatch");
    await client.CloseAsync("Demo complete", CancellationToken.None);
    Console.WriteLine("PRO_S7_PASS");
}
finally { await server.StopAsync(); }
```

## Pro PLC Bridge 驱动与点位

包基线：`5.0.0-beta.328`。编译与运行需有效 Pro 授权；首次构建生成 TouchSocketPro.props 后在本机填写许可证及要求的应用名，再重新构建。不要分发真实许可证；Debug 编译不等于允许无授权运行。

内存驱动和类型化操作器读写闭环；真实设备改用对应驱动，验证地址映射及采集质量。

```powershell
dotnet run --project assets/pro-plcbridge/Demo.csproj -c Release
```

成功标记：`PRO_PLCBRIDGE_PASS`。

完整项目：[Demo.csproj](../assets/pro-plcbridge/Demo.csproj)。依赖及编译配置：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TouchSocketSampleVersion Condition="'$(TouchSocketSampleVersion)' == ''">5.0.0-beta.328</TouchSocketSampleVersion>
    <LangVersion>14.0</LangVersion>
    <DefineConstants>$(DefineConstants);TSP_PLCBRIDGES</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="TouchSocketPro" Version="$(TouchSocketSampleVersion)" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/pro-plcbridge/Program.cs)；可复制到目标消费工程：

```csharp
using TouchSocket.Core;
using TouchSocket.PlcBridges;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
using var bridge = new PlcBridgeService();
await bridge.SetupAsync(new TouchSocketConfig());
var drive = new MemoryPlcDrive<short>(new PlcDriveOption { Start = 0, Count = 10 });
var added = await bridge.AddDriveAsync(drive, deadline.Token);
if (!added.IsSuccess) throw new IOException(added.Message);
await bridge.StartAsync();
try
{
    var plc = bridge.CreateOperator<short>();
    short[] expected = [1234, 5678];
    var write = await plc.WriteAsync(new WritableValueCollection<short>(new WritableValue<short>(0, expected)), cancellationToken: deadline.Token);
    if (!write.IsSuccess) throw new IOException(write.Message);
    var values = new ReadableValueCollection<short>(new ReadableValue<short>(0, expected.Length));
    var read = await plc.ReadAsync(values, cancellationToken: deadline.Token);
    if (!read.IsSuccess || !values[0].Values.Span.SequenceEqual(expected)) throw new InvalidDataException("PLC bridge mismatch");
    Console.WriteLine("PRO_PLCBRIDGE_PASS");
}
finally { await bridge.StopAsync(); }
```
