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
