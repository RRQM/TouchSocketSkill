using TouchSocket.Core;
using TouchSocket.PlcBridges;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
using var bridge = new PlcBridgeService();
await bridge.SetupAsync(new TouchSocketConfig());
var drive = new MemoryPlcDrive<short>(new PlcDriveOption { Start = 0, Count = 10 });
var added = await bridge.AddDriveAsync(drive, deadline.Token);
if (!added.IsSuccess) throw new IOException(added.Message);
await bridge.StartAsync();
try
{
    var plc = bridge.CreateOperator<short>();
    short[] expected = [1234, 5678];
    var write = await plc.WriteAsync(new WritableValueCollection<short>(new WritableValue<short>(0, expected)), cancellationToken: deadline.Token);
    if (!write.IsSuccess) throw new IOException(write.Message);
    var values = new ReadableValueCollection<short>(new ReadableValue<short>(0, expected.Length));
    var read = await plc.ReadAsync(values, cancellationToken: deadline.Token);
    if (!read.IsSuccess || !values[0].Values.Span.SequenceEqual(expected)) throw new InvalidDataException("PLC bridge mismatch");
    Console.WriteLine("PRO_PLCBRIDGE_PASS");
}
finally { await bridge.StopAsync(); }
