using System.Buffers;
using System.Text;
using TouchSocket.Sockets;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
using var listener = new MemoryTransportListener
{
    PipeOptions = new System.IO.Pipelines.PipeOptions(pauseWriterThreshold: 65536, resumeWriterThreshold: 32768)
};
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
    await using var client = new PipelineClient(listener.CreateConnector());
    await client.ConnectAsync(deadline.Token);
    var expected = Encoding.UTF8.GetBytes("Pipeline 回显");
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
    if (!actual.AsSpan().SequenceEqual(expected)) throw new InvalidDataException("Pipeline echo mismatch");
    await client.CloseAsync(cancellationToken: deadline.Token);
    Console.WriteLine("PRO_PIPELINE_PASS");
}
finally { await server.StopAsync(); }
