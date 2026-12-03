using System.Buffers;
using System.IO.Pipelines;
using System.Text;
using TouchSocket.Core;

namespace TouchSocketSkill.CustomProtocols;

internal static class Program
{
    private static IRequestInfo? boxedSink;
    private static async Task Main()
    {
        VerifyCodec();
        await VerifyWritersAsync();
        await VerifyWaitPoolAsync();
        MeasureCodec();
        MeasureSegmentedReader();
        MeasureInterfaceBoxing();
        await MeasureWaitPoolAsync();
        await MeasureSuspendedWaitPoolAsync();
        Console.WriteLine("CUSTOM_PROTOCOL_PASS");
    }

    private static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    private static byte[] Encode(in SensorPacket packet)
    {
        var memory = new byte[packet.MaxLength];
        var writer = new BytesWriter(memory);
        packet.Build(ref writer);
        Check(writer.WrittenCount == packet.MaxLength, "Wrong committed length.");
        return memory;
    }

    private static SensorPacket Parse(SensorAdapter adapter, ReadOnlyMemory<byte> memory)
    {
        var reader = new BytesReader(memory);
        try
        {
            Check(adapter.TryParseRequest(ref reader, out var packet), "Expected full frame.");
            Check(reader.BytesRemaining == 0, "Unexpected trailing bytes.");
            return packet; // 连续 memory 由调用方持有，不借用跨段合并缓存。
        }
        finally { reader.Dispose(); }
    }

    private static void VerifyCodec()
    {
        Check(SensorPacket.Crc16("123456789"u8) == 0x4b37, "CRC known vector.");
        using var adapter = new SensorAdapter();
        var payload = new byte[] { 0, 0, 0, 42 };
        var bytes = Encode(new SensorPacket(0x1234, 7, 3, 1, payload));
        Check(bytes[0] == 0x54 && bytes[1] == 0x53 && bytes[4] == 0x12 && bytes[5] == 0x34 && bytes[8] == 0 && bytes[9] == 4, "Wire field layout.");
        var parsed = Parse(adapter, bytes);
        Check(parsed.Sign == 0x1234 && parsed.Station == 7 && parsed.Function == 3 && parsed.Payload.Span.SequenceEqual(payload), "Round trip.");
        for (var cut = 0; cut < bytes.Length; cut++)
        {
            var partial = new BytesReader(bytes.AsMemory(0, cut));
            try
            {
                Check(!adapter.TryParseRequest(ref partial, out _), "Half frame accepted.");
                Check(partial.BytesRead == 0, "Half frame consumed.");
            }
            finally { partial.Dispose(); }
            Check(Parse(adapter, bytes).Sign == 0x1234, "Recovery after retained half frame.");
        }
        using var owner = new PooledBytesReader();
        for (var cut = 1; cut < bytes.Length; cut++)
        {
            var sequence = Sequence(bytes.AsMemory(0, cut), bytes.AsMemory(cut));
            owner.Reset(sequence);
            var reader = owner;
            Check(adapter.TryParseRequest(ref reader, out var packet) && packet.Payload.Span.SequenceEqual(payload), "Segmented frame.");
        }
        var joined = new byte[bytes.Length * 2];
        bytes.CopyTo(joined, 0);
        bytes.CopyTo(joined, bytes.Length);
        var multiple = new BytesReader(joined);
        try
        {
            Check(adapter.TryParseRequest(ref multiple, out var first) && first.Sign == 0x1234, "First frame.");
            Check(adapter.TryParseRequest(ref multiple, out var second) && second.Sign == 0x1234 && multiple.BytesRemaining == 0, "Second frame.");
        }
        finally { multiple.Dispose(); }
        var prefixed = new byte[100_000 + bytes.Length];
        bytes.CopyTo(prefixed, 100_000);
        Check(Parse(adapter, prefixed).Sign == 0x1234, "Iterative resynchronization.");
        Check(Parse(adapter, Encode(new SensorPacket(1, 1, 1, 0, ReadOnlyMemory<byte>.Empty))).Payload.Length == 0, "Empty payload.");
        Check(Parse(adapter, Encode(new SensorPacket(1, 1, 1, 0, new byte[SensorPacket.MaximumPayload]))).Payload.Length == SensorPacket.MaximumPayload, "Maximum payload.");
        var broken = (byte[])bytes.Clone();
        broken[^1] ^= 1;
        ExpectInvalid(() => Parse(adapter, broken));
        broken = (byte[])bytes.Clone();
        broken[8] = 0x7f;
        broken[9] = 0xff;
        ExpectInvalid(() => Parse(adapter, broken));
        Console.WriteLine("FRAMING_PASS: cuts, segments, multiple frames, CRC, limits, resynchronization");
    }

    private static void VerifyBufferedWriters()
    {
        using var adapter = new SensorAdapter();
        var packet = new SensorPacket(9, 2, 3, 0, new byte[] { 1, 2, 3, 4 });
        var block = new ValueByteBlock(1);
        try
        {
            packet.Build(ref block);
            Check(Parse(adapter, block.Memory).Sign == 9, "ValueByteBlock growth.");
        }
        finally { block.Dispose(); }
        var expanded = new ValueByteBlock(2);
        try
        {
            var anchor = new WriterAnchor<ValueByteBlock>(ref expanded, 2);
            expanded.Write(new byte[2048]);
            var lengthField = anchor.Rewind(ref expanded, out var length);
            lengthField[0] = (byte)(length >> 8);
            lengthField[1] = (byte)length;
            Check(expanded.Span[0] == 8 && expanded.Span[1] == 0, "Anchor after growth.");
        }
        finally { expanded.Dispose(); }
        var segmented = new SegmentedBytesWriter(8);
        try
        {
            packet.Build(ref segmented);
            using var owner = new PooledBytesReader();
            owner.Reset(segmented.Sequence);
            var reader = owner;
            Check(adapter.TryParseRequest(ref reader, out var decoded) && decoded.Sign == 9, "Segmented writer.");
        }
        finally { segmented.Dispose(); }
    }

    private static async Task VerifyWritersAsync()
    {
        VerifyBufferedWriters();
        using var adapter = new SensorAdapter();
        var packet = new SensorPacket(9, 2, 3, 0, new byte[] { 1, 2, 3, 4 });
        var pipe = new Pipe();
        try
        {
            var writer = new PipeBytesWriter(pipe.Writer);
            packet.Build(ref writer);
            await writer.FlushAsync();
            var result = await pipe.Reader.ReadAsync();
            using var owner = new PooledBytesReader();
            owner.Reset(result.Buffer);
            var reader = owner;
            Check(adapter.TryParseRequest(ref reader, out var decoded) && decoded.Sign == 9, "Pipe writer.");
            pipe.Reader.AdvanceTo(result.Buffer.End);
        }
        finally
        {
            await pipe.Writer.CompleteAsync();
            await pipe.Reader.CompleteAsync();
        }
        Console.WriteLine("WRITERS_PASS: ValueByteBlock, BytesWriter, WriterAnchor, SegmentedBytesWriter, PipeBytesWriter");
    }

    private static async Task VerifyWaitPoolAsync()
    {
        var sent = new List<SensorPacket>(32);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        using (var channel = new SensorCommandChannel((packet, _) => { sent.Add(packet); return ValueTask.CompletedTask; }, 2))
        {
            var first = channel.ReadValueAsync(1, 3, default, deadline.Token).AsTask();
            var second = channel.ReadValueAsync(1, 3, default, deadline.Token).AsTask();
            Check(sent.Count == 2 && sent[0].Sign != sent[1].Sign, "Registration and sequence.");
            Check(channel.TryComplete(Response(sent[1], 22)), "Out of order second.");
            Check(channel.TryComplete(Response(sent[0], 11)), "Out of order first.");
            Check(await first == 11 && await second == 22, "Waiter result mapping.");
            Check(!channel.TryComplete(Response(sent[0], 99)), "Late duplicate ignored.");
            using var cancellation = new CancellationTokenSource();
            var cancelled = channel.ReadValueAsync(1, 3, default, cancellation.Token).AsTask();
            var old = sent[^1];
            cancellation.Cancel();
            await ExpectCancelled(cancelled);
            var next = channel.ReadValueAsync(1, 3, default, deadline.Token).AsTask();
            Check(!channel.TryComplete(Response(old, 99)), "Late cancelled response ignored.");
            Check(channel.TryComplete(Response(sent[^1], 33)) && await next == 33, "Reused pending remains valid.");
            var wrong = channel.ReadValueAsync(1, 3, default, deadline.Token).AsTask();
            var expected = sent[^1];
            ExpectInvalid(() => channel.TryComplete(new SensorPacket(expected.Sign, 2, expected.Function, 1, new byte[4])));
            await ExpectCancelled(wrong);
        }
        using (var channel = new SensorCommandChannel((_, _) => ValueTask.CompletedTask, 2))
        {
            var requests = new Task<int>[6];
            for (var i = 0; i < requests.Length; i++) requests[i] = channel.ReadValueAsync(1, 3, default, deadline.Token).AsTask();
            channel.Close();
            foreach (var request in requests) await ExpectCancelled(request);
        }
        var failOnce = true;
        SensorCommandChannel? immediate = null;
        immediate = new SensorCommandChannel((packet, _) =>
        {
            if (failOnce) { failOnce = false; throw new IOException("Simulated send failure."); }
            immediate!.TryComplete(Response(packet, 77));
            return ValueTask.CompletedTask;
        }, 1);
        using (immediate)
        {
            try { await immediate.ReadValueAsync(1, 3, default, deadline.Token); throw new Exception("Send must fail."); }
            catch (IOException) { }
            Check(await immediate.ReadValueAsync(1, 3, default, deadline.Token) == 77, "Immediate response after failed send.");
        }
        var seen = new bool[ushort.MaxValue + 1];
        var valueBytes = new byte[] { 0, 0, 0, 1 };
        SensorCommandChannel? bounded = null;
        bounded = new SensorCommandChannel((packet, _) =>
        {
            Check(packet.Sign != 0 && !seen[packet.Sign], "Wire sequence reused within one connection.");
            seen[packet.Sign] = true;
            bounded!.TryComplete(new SensorPacket(packet.Sign, packet.Station, packet.Function, 1, valueBytes));
            return ValueTask.CompletedTask;
        }, 1);
        using (bounded)
        {
            for (var i = 0; i < ushort.MaxValue; i++) Check(await bounded.ReadValueAsync(1, 3, default, deadline.Token) == 1, "Sequence boundary result.");
            try { await bounded.ReadValueAsync(1, 3, default, deadline.Token); throw new Exception("Exhausted sequence must not wrap."); }
            catch (IOException) { }
        }
        Console.WriteLine("WAITPOOL_PASS: out of order, duplicate, cancel, late reply, mismatch, close, queued calls, immediate reply, send failure, sequence exhaustion");
    }

    private static SensorPacket Response(in SensorPacket request, int value)
    {
        var body = new byte[4]; // 测试数据准备，不属于编解码分配测量。
        body[0] = (byte)(value >> 24);
        body[1] = (byte)(value >> 16);
        body[2] = (byte)(value >> 8);
        body[3] = (byte)value;
        return new SensorPacket(request.Sign, request.Station, request.Function, 1, body);
    }

    private static void MeasureCodec()
    {
        using var adapter = new SensorAdapter();
        var packet = new SensorPacket(7, 1, 3, 0, new byte[] { 0, 0, 0, 42 });
        var memory = new byte[packet.MaxLength];
        _ = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 10_000; i++) Cycle(adapter, packet, memory);
        const int iterations = 10_000;
        for (var trial = 0; trial < 3; trial++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            var sum = 0;
            for (var i = 0; i < iterations; i++) sum += Cycle(adapter, packet, memory);
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Check(sum == iterations * 7, "Measured results consumed.");
            Console.WriteLine($"CODEC_TRIAL {trial + 1} ALLOCATED_BYTES {allocated} ITERATIONS {iterations} B_PER_OP {(double)allocated / iterations:F4}");
            Check(allocated == 0, "Contiguous typed codec allocated after warmup.");
        }
    }

    private static int Cycle(SensorAdapter adapter, SensorPacket packet, Memory<byte> memory)
    {
        var writer = new BytesWriter(memory);
        packet.Build(ref writer);
        var reader = new BytesReader((ReadOnlyMemory<byte>)memory);
        try
        {
            if (!adapter.TryParseRequest(ref reader, out var response)) throw new InvalidOperationException("Expected complete frame.");
            return response.Sign;
        }
        finally { reader.Dispose(); }
    }

    private static async Task MeasureWaitPoolAsync()
    {
        var body = new byte[] { 0, 0, 0, 42 };
        SensorCommandChannel? channel = null;
        channel = new SensorCommandChannel((packet, _) =>
        {
            channel!.TryComplete(new SensorPacket(packet.Sign, packet.Station, packet.Function, 1, body));
            return ValueTask.CompletedTask;
        });
        using (channel)
        {
            for (var i = 0; i < 1000; i++) Check(await channel.ReadValueAsync(1, 3, default, default) == 42, "WaitPool warmup.");
            const int iterations = 2000;
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < iterations; i++)
            {
                var operation = channel.ReadValueAsync(1, 3, default, default);
                Check(operation.IsCompletedSuccessfully, "Measurement requires synchronous completion.");
                Check(operation.GetAwaiter().GetResult() == 42, "WaitPool value.");
            }
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Console.WriteLine($"WAITPOOL_FAST_PATH_ALLOCATED_BYTES {allocated} ITERATIONS {iterations} B_PER_OP {(double)allocated / iterations:F2}");
        }
    }

    private static void MeasureSegmentedReader()
    {
        using var adapter = new SensorAdapter();
        using var owner = new PooledBytesReader();
        var bytes = Encode(new SensorPacket(7, 1, 3, 0, new byte[] { 0, 0, 0, 42 }));
        var sequence = Sequence(bytes.AsMemory(0, 5), bytes.AsMemory(5));
        for (var i = 0; i < 10_000; i++) SegmentedCycle(adapter, owner, sequence);
        const int iterations = 10_000;
        var before = GC.GetAllocatedBytesForCurrentThread();
        var sum = 0;
        for (var i = 0; i < iterations; i++) sum += SegmentedCycle(adapter, owner, sequence);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Check(sum == iterations * 42, "Segmented results consumed.");
        Console.WriteLine($"POOLED_SEGMENTED_READER_ALLOCATED_BYTES {allocated} ITERATIONS {iterations} B_PER_OP {(double)allocated / iterations:F4}");
        Check(allocated == 0, "Reused segmented reader allocated after warmup.");
    }

    private static int SegmentedCycle(SensorAdapter adapter, PooledBytesReader owner, ReadOnlySequence<byte> sequence)
    {
        owner.Reset(sequence);
        var reader = owner;
        if (!adapter.TryParseRequest(ref reader, out var packet)) throw new InvalidOperationException("Segmented parse failed.");
        // 在下一次 Reset 前消费借用载荷，合并缓存不跨等待边界暴露。
        return TouchSocketBitConverter.BigEndian.To<int>(packet.Payload.Span);
    }

    private static void MeasureInterfaceBoxing()
    {
        var packet = new SensorPacket(7, 1, 3, 0, default);
        for (var i = 0; i < 10_000; i++) boxedSink = packet;
        const int iterations = 10_000;
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < iterations; i++) boxedSink = packet;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Console.WriteLine($"IREQUESTINFO_BOXING_ALLOCATED_BYTES {allocated} ITERATIONS {iterations} B_PER_OP {(double)allocated / iterations:F2}");
        GC.KeepAlive(boxedSink);
        boxedSink = null;
    }

    private static async Task MeasureSuspendedWaitPoolAsync()
    {
        var body = new byte[] { 0, 0, 0, 42 };
        SensorPacket sent = default;
        using var channel = new SensorCommandChannel((packet, _) => { sent = packet; return ValueTask.CompletedTask; });
        for (var i = 0; i < 1000; i++)
        {
            var operation = channel.ReadValueAsync(1, 3, default, default);
            Check(!operation.IsCompleted, "Expected suspended operation.");
            channel.TryComplete(new SensorPacket(sent.Sign, sent.Station, sent.Function, 1, body));
            Check(await operation == 42, "Suspended warmup.");
        }
        const int iterations = 2000;
        var before = GC.GetTotalAllocatedBytes(precise: true);
        for (var i = 0; i < iterations; i++)
        {
            var operation = channel.ReadValueAsync(1, 3, default, default);
            Check(!operation.IsCompleted, "Operation must suspend before response.");
            channel.TryComplete(new SensorPacket(sent.Sign, sent.Station, sent.Function, 1, body));
            Check(await operation == 42, "Suspended result.");
        }
        var allocated = GC.GetTotalAllocatedBytes(precise: true) - before;
        // 跨线程时使用隔离进程总分配，属于诊断值，含运行时背景开销。
        Console.WriteLine($"WAITPOOL_SUSPENDED_PROCESS_ALLOCATED_BYTES {allocated} ITERATIONS {iterations} B_PER_OP {(double)allocated / iterations:F2}");
    }

    private static void ExpectInvalid(Action action)
    {
        try { action(); }
        catch (InvalidDataException) { return; }
        throw new InvalidOperationException("Expected protocol rejection.");
    }

    private static async Task ExpectCancelled(Task<int> operation)
    {
        try { await operation; }
        catch (OperationCanceledException) { return; }
        throw new InvalidOperationException("Expected cancellation.");
    }

    private static ReadOnlySequence<byte> Sequence(ReadOnlyMemory<byte> first, ReadOnlyMemory<byte> second)
    {
        var start = new Segment(first);
        var end = start.Append(second);
        return new ReadOnlySequence<byte>(start, 0, end, end.Memory.Length);
    }

    private sealed class Segment : ReadOnlySequenceSegment<byte>
    {
        internal Segment(ReadOnlyMemory<byte> memory) => Memory = memory;
        internal Segment Append(ReadOnlyMemory<byte> memory)
        {
            var next = new Segment(memory) { RunningIndex = RunningIndex + Memory.Length };
            Next = next;
            return next;
        }
    }
}
