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
