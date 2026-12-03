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
