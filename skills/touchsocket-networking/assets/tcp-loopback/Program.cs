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
