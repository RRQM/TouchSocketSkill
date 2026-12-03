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
