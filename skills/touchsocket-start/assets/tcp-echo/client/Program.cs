using System.Text;
using System.Threading.Channels;
using TouchSocket.Core;
using TouchSocket.Sockets;

try
{
    var port = args.Length > 0 ? int.Parse(args[0]) : 7789;
    const string message = "你好，TouchSocket";
    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
    using var client = new TcpClient();
    var received = Channel.CreateBounded<string>(1);
    client.Received = (_, e) =>
    {
        if (!received.Writer.TryWrite(Encoding.UTF8.GetString(e.Memory.Span)))
            throw new InvalidDataException("Unexpected extra response");
        return Task.CompletedTask;
    };
    await client.SetupAsync(new TouchSocketConfig()
        .SetRemoteIPHost($"tcp://127.0.0.1:{port}")
        .SetSingleStreamDataHandlingAdapter(() => new TerminatorPackageAdapter("\n")));
    await client.ConnectAsync(deadline.Token);
    await client.SendAsync(Encoding.UTF8.GetBytes(message), deadline.Token);
    var reply = await received.Reader.ReadAsync(deadline.Token);
    if (reply != message) throw new InvalidDataException($"回显不一致：{reply}");
    Console.WriteLine($"ECHO {reply}");
    await client.CloseAsync("示例完成");
    Console.WriteLine("TCP_PASS");
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"TCP_CLIENT_ERROR {ex.Message}");
    return 1;
}
