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
