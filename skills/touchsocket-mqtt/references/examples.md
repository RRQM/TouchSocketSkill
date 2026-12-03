# 内置完整示例

以下代码与工程随本技能分发，不需要框架源码或外部文档。安装 .NET 10 SDK 后，在本技能目录运行下列命令；第一次运行会还原正常的 NuGet 依赖。每个工程在项目配置中固定自己的包基线，不要求已有业务项目升级到此版本。

可通过 `-p:TouchSocketSampleVersion=目标版本` 修改样板包版本；先构建验证 API 差异。实际项目保留原目标框架和中央包管理；需要旧框架时调整不受支持的等待/流 API。

## MQTT Broker 与订阅发布

包基线：`5.0.0-beta.310`。

使用独立主题完成订阅和发布，验证 topic 与正文；回调内取得业务拥有的数据。

```powershell
dotnet run --project assets/mqtt-loopback/Demo.csproj -c Release
```

成功标记：`MQTT_LOOPBACK_PASS`。

完整项目：[Demo.csproj](../assets/mqtt-loopback/Demo.csproj)。依赖及编译配置：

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
    <PackageReference Include="TouchSocket.Mqtt" Version="$(TouchSocketSampleVersion)" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/mqtt-loopback/Program.cs)；可复制到目标消费工程：

```csharp
using System.Buffers;
using System.Net;
using System.Text;
using System.Threading.Channels;
using TouchSocket.Core;
using TouchSocket.Mqtt;
using TouchSocket.Sockets;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
using var broker = new MqttTcpService();
await broker.SetupAsync(new TouchSocketConfig().SetListenIPHosts("127.0.0.1:0"));
await broker.StartAsync(deadline.Token);
try
{
    var port = ((IPEndPoint)broker.Monitors.Single().Socket.LocalEndPoint!).Port;
    var topic = $"skill/{Guid.NewGuid():N}/telemetry";
    using var client = new MqttTcpClient();
    var receiver = new TelemetryReceiver();
    await client.SetupAsync(new TouchSocketConfig().SetRemoteIPHost($"127.0.0.1:{port}")
        .SetMqttConnectOptions(options =>
        {
            options.ClientId = Guid.NewGuid().ToString("N");
            options.Version = MqttProtocolVersion.V311;
            options.CleanSession = true;
        })
        .ConfigurePlugins(plugins => plugins.Add(receiver)));
    await client.ConnectAsync(deadline.Token);
    var ack = await client.SubscribeAsync(new MqttSubscribeMessage(new SubscribeRequest(topic, QosLevel.AtMostOnce)));
    if (ack.ReturnCodes.Any(code => (int)code >= 0x80)) throw new InvalidOperationException("Subscription rejected");
    const string payload = "temperature=23.5";
    await client.PublishAsync(new MqttPublishMessage(topic, false, QosLevel.AtMostOnce, Encoding.UTF8.GetBytes(payload)));
    var received = await receiver.Messages.Reader.ReadAsync(deadline.Token);
    if (received != (topic, payload)) throw new InvalidDataException("MQTT message mismatch");
    await client.CloseAsync("Demo completed", deadline.Token);
    Console.WriteLine("MQTT_LOOPBACK_PASS");
}
finally { await broker.StopAsync(); }

internal sealed class TelemetryReceiver : PluginBase, IMqttReceivedPlugin
{
    public Channel<(string Topic, string Payload)> Messages { get; } = Channel.CreateBounded<(string, string)>(1);
    public async Task OnMqttReceived(IMqttSession client, MqttReceivedEventArgs e)
    {
        var payload = e.MqttMessage.Payload;
        var text = payload.IsSingleSegment
            ? Encoding.UTF8.GetString(payload.FirstSpan)
            : Encoding.UTF8.GetString(payload.ToArray());
        if (!Messages.Writer.TryWrite((e.MqttMessage.TopicName, text)))
            throw new InvalidOperationException("Unexpected extra MQTT message");
        await e.InvokeNext();
    }
}
```

## Pro MqttServer / MqttClient

包基线：`5.0.0-beta.328`。编译与运行需有效 Pro 授权；首次构建生成 TouchSocketPro.props 后在本机填写许可证及要求的应用名，再重新构建。不要分发真实许可证；Debug 编译不等于允许无授权运行。

直接属性配置客户端和 Broker，通过 IMqttServer 管理服务；完成真实订阅发布正文核对。

```powershell
dotnet run --project assets/pro-mqtt/Demo.csproj -c Release
```

成功标记：`PRO_MQTT_PASS`。

完整项目：[Demo.csproj](../assets/pro-mqtt/Demo.csproj)。依赖及编译配置：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TouchSocketSampleVersion Condition="'$(TouchSocketSampleVersion)' == ''">5.0.0-beta.328</TouchSocketSampleVersion>
    <LangVersion>14.0</LangVersion>
    <DefineConstants>$(DefineConstants);TSP_MQTT</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="TouchSocketPro" Version="$(TouchSocketSampleVersion)" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/pro-mqtt/Program.cs)；可复制到目标消费工程：

```csharp
using System.Buffers;
using System.Text;
using System.Threading.Channels;
using TouchSocket.Core;
using TouchSocket.Mqtt;
using TouchSocket.Sockets;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
using var listener = new MemoryTransportListener();
await using IMqttServer server = new MqttServer(listener) { ServerName = "SkillProBroker" };
await server.StartAsync(deadline.Token);
try
{
    await using var client = new MqttClient(listener.CreateConnector())
    {
        ConnectOptions = new MqttConnectOptions
        { ClientId = Guid.NewGuid().ToString("N"), CleanSession = true, Version = MqttProtocolVersion.V311 }
    };
    var receiver = new Receiver();
    client.PluginManager.Add(receiver);
    await client.ConnectAsync(deadline.Token);
    var topic = $"skill/{Guid.NewGuid():N}";
    var ack = await client.SubscribeAsync(new MqttSubscribeMessage(new SubscribeRequest(topic, QosLevel.AtMostOnce)), deadline.Token);
    if (ack.ReturnCodes.Any(code => (int)code >= 0x80)) throw new IOException("Subscription rejected");
    await client.PublishAsync(new MqttPublishMessage(topic, false, QosLevel.AtMostOnce, Encoding.UTF8.GetBytes("hello")), deadline.Token);
    if (await receiver.Messages.Reader.ReadAsync(deadline.Token) != (topic, "hello")) throw new InvalidDataException("MQTT mismatch");
    await client.CloseAsync("Demo complete", deadline.Token);
    Console.WriteLine("PRO_MQTT_PASS");
}
finally { await server.StopAsync(); }

internal sealed class Receiver : PluginBase, IMqttReceivedPlugin
{
    public Channel<(string, string)> Messages { get; } = Channel.CreateBounded<(string, string)>(1);
    public async Task OnMqttReceived(IMqttSession client, MqttReceivedEventArgs e)
    {
        var payload = e.MqttMessage.Payload;
        var text = payload.IsSingleSegment ? Encoding.UTF8.GetString(payload.FirstSpan) : Encoding.UTF8.GetString(payload.ToArray());
        if (!Messages.Writer.TryWrite((e.MqttMessage.TopicName, text))) throw new IOException("Unexpected extra message");
        await e.InvokeNext();
    }
}
```
