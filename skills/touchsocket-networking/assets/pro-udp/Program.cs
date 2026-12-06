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
