using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using TouchSocket.Core;
using TouchSocket.Modbus;
using TouchSocket.Sockets;

// 内置单寄存器模拟器只支持 FC3/FC6，用来验证主站 API；不代表真实 PLC 互通。
using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
using var listener = new TcpListener(IPAddress.Loopback, 0);
listener.Start();
var port = ((IPEndPoint)listener.LocalEndpoint).Port;
var simulator = SimulateAsync(listener, deadline.Token);
try
{
    using var master = new ModbusTcpMaster();
    await master.SetupAsync(new TouchSocketConfig().SetRemoteIPHost($"127.0.0.1:{port}"));
    await master.ConnectAsync(deadline.Token);
    await master.WriteSingleRegisterAsync(1, 0, (short)1234, 5000, deadline.Token);
    var response = await master.ReadHoldingRegistersAsync(1, 0, 1, 5000, deadline.Token);
    if (TouchSocketBitConverter.BigEndian.To<short>(response.Data.Span) != 1234)
        throw new InvalidDataException("Modbus register mismatch");
    await master.CloseAsync("Demo completed");
    await simulator;
    Console.WriteLine("MODBUS_LOOPBACK_PASS");
}
finally
{
    deadline.Cancel();
    listener.Stop();
    try { await simulator; } catch (OperationCanceledException) when (deadline.IsCancellationRequested) { }
}

static async Task SimulateAsync(TcpListener listener, CancellationToken token)
{
    using var peer = await listener.AcceptTcpClientAsync(token);
    await using var stream = peer.GetStream();
    var request = new byte[12];
    short register = 0;
    // 演示严格处理先写后读两个请求，ReadExactlyAsync 负责半包。
    for (var index = 0; index < 2; index++)
    {
        await stream.ReadExactlyAsync(request, token);
        if (BinaryPrimitives.ReadUInt16BigEndian(request.AsSpan(2)) != 0 ||
            BinaryPrimitives.ReadUInt16BigEndian(request.AsSpan(4)) != 6 || request[6] != 1 ||
            BinaryPrimitives.ReadUInt16BigEndian(request.AsSpan(8)) != 0)
            throw new InvalidDataException("Unexpected simulator request");
        if (request[7] == 6)
        {
            register = BinaryPrimitives.ReadInt16BigEndian(request.AsSpan(10));
            await stream.WriteAsync(request, token);
        }
        else if (request[7] == 3 && BinaryPrimitives.ReadUInt16BigEndian(request.AsSpan(10)) == 1)
        {
            var reply = new byte[11];
            request.AsSpan(0, 8).CopyTo(reply);
            BinaryPrimitives.WriteUInt16BigEndian(reply.AsSpan(4), 5);
            reply[8] = 2;
            BinaryPrimitives.WriteInt16BigEndian(reply.AsSpan(9), register);
            await stream.WriteAsync(reply, token);
        }
        else throw new InvalidDataException("Simulator only supports FC3/FC6 at register 0");
    }
}
