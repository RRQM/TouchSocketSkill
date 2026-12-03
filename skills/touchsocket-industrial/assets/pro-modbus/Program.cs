using TouchSocket.Core;
using TouchSocket.Modbus;
using TouchSocket.Sockets;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
using var listener = new MemoryTransportListener();
await listener.StartAsync(deadline.Token);
try
{
    await using var master = new ModbusMaster(await listener.CreateConnector().ConnectAsync(deadline.Token), ModbusFrameType.Mbap);
    await using var slave = new ModbusSlave(await listener.AcceptAsync(deadline.Token), ModbusFrameType.Mbap);
    slave.AddSlavePoint(new ModbusSlavePoint { SlaveId = 1, DataLocater = new ModbusDataLocater(100, 100, 100, 100) });
    await slave.StartAsync(deadline.Token);
    await master.StartAsync(deadline.Token);
    await master.WriteSingleRegisterAsync(1, 0, (short)1234, 5000, deadline.Token);
    var response = await master.ReadHoldingRegistersAsync(1, 0, 1, 5000, deadline.Token);
    if (TouchSocketBitConverter.BigEndian.To<short>(response.Data.Span) != 1234)
        throw new InvalidDataException("Modbus register mismatch");
    await master.CloseAsync(cancellationToken: deadline.Token);
    await slave.Completion.WaitAsync(deadline.Token);
    Console.WriteLine("PRO_MODBUS_PASS");
}
finally { await listener.StopAsync(); }
