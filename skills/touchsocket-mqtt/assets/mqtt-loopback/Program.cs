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
