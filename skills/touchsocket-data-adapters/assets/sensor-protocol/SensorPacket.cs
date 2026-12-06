using TouchSocket.Core;

namespace TouchSocketSkill.CustomProtocols;

// 自定义演示协议；不对应任何设备的实际规约。
public readonly struct SensorPacket : IRequestInfo, IBytesBuilder
{
    public const int HeaderLength = 10;
    public const int MaximumPayload = 1024;
    public const byte ResponseFlag = 1;
    public const byte NotificationFlag = 2;

    public SensorPacket(ushort sign, byte station, byte function, byte flags, ReadOnlyMemory<byte> payload)
    {
        if (payload.Length > MaximumPayload) throw new ArgumentOutOfRangeException(nameof(payload));
        if (flags > NotificationFlag) throw new ArgumentOutOfRangeException(nameof(flags));
        Sign = sign;
        Station = station;
        Function = function;
        Flags = flags;
        Payload = payload;
    }

    public ushort Sign { get; }
    public byte Station { get; }
    public byte Function { get; }
    public byte Flags { get; }
    // 借用输入内存，消费结束前不能重置 reader 或回收输入。
    public ReadOnlyMemory<byte> Payload { get; }
    public int MaxLength => HeaderLength + Payload.Length + 2;

    public void Build<TWriter>(ref TWriter writer) where TWriter : IBytesWriter
    {
        // 在任何外层 writer 上预留完整小帧，锚点仅指向这个固定区域。
        var frame = new BytesWriter(writer.GetMemory(MaxLength));
        WriterExtension.WriteValue(ref frame, (ushort)0x5453, EndianType.Big);
        WriterExtension.WriteValue(ref frame, (byte)1);
        WriterExtension.WriteValue(ref frame, Station);
        WriterExtension.WriteValue(ref frame, Sign, EndianType.Big);
        WriterExtension.WriteValue(ref frame, Function);
        WriterExtension.WriteValue(ref frame, Flags);
        var anchor = new WriterAnchor<BytesWriter>(ref frame, 2);
        frame.Write(Payload.Span);
        var lengthField = anchor.Rewind(ref frame, out var length);
        lengthField[0] = (byte)(length >> 8);
        lengthField[1] = (byte)length;
        var crc = Crc16(frame.Span);
        WriterExtension.WriteValue(ref frame, crc, EndianType.Little);
        writer.Advance(checked((int)frame.WrittenCount));
    }

    public static ushort Crc16(ReadOnlySpan<byte> bytes)
    {
        ushort crc = 0xffff;
        foreach (var value in bytes)
        {
            crc ^= value;
            for (var bit = 0; bit < 8; bit++) crc = (ushort)((crc & 1) != 0 ? (crc >> 1) ^ 0xa001 : crc >> 1);
        }
        return crc;
    }

    internal static FilterResult Filter<TReader>(ref TReader reader, ref SensorPacket packet) where TReader : IBytesReader
    {
        // 迭代扫描，长串无效前缀不造成 GoOn 的递归链。
        while (reader.BytesRemaining >= 2)
        {
            var prefix = reader.GetSpan(2);
            if (prefix[0] == 0x54 && prefix[1] == 0x53) break;
            reader.Advance(1);
        }
        if (reader.BytesRemaining < HeaderLength) return FilterResult.Cache;
        var header = reader.GetSpan(HeaderLength);
        if (header[2] != 1 || header[7] > NotificationFlag) throw new InvalidDataException("Unsupported frame header.");
        var size = TouchSocketBitConverter.BigEndian.To<ushort>(header.Slice(8, 2));
        if (size > MaximumPayload) throw new InvalidDataException("Payload exceeds protocol limit.");
        var total = HeaderLength + size + 2;
        if (reader.BytesRemaining < total) return FilterResult.Cache;

        // 下一次 GetMemory 可能扩容跨段缓存，先提取所有头部标量。
        var station = header[3];
        var sign = TouchSocketBitConverter.BigEndian.To<ushort>(header.Slice(4, 2));
        var function = header[6];
        var flags = header[7];
        var memory = reader.GetMemory(total);
        var expected = TouchSocketBitConverter.LittleEndian.To<ushort>(memory.Span.Slice(total - 2, 2));
        if (Crc16(memory.Span.Slice(0, total - 2)) != expected) throw new InvalidDataException("CRC mismatch.");
        packet = new SensorPacket(sign, station, function, flags, memory.Slice(HeaderLength, size));
        reader.Advance(total);
        return FilterResult.Success;
    }
}

public sealed class SensorAdapter : CustomDataHandlingAdapter<SensorPacket>
{
    public SensorAdapter() => MaxPackageSize = SensorPacket.HeaderLength + SensorPacket.MaximumPayload + 2;

    // 解析入口只由基类 TryParseRequest 循环调用 Filter；半包由未消费输入保存。
    protected override bool IsBeCached(in SensorPacket request) => false;

    protected override FilterResult Filter<TReader>(ref TReader reader, bool beCached, ref SensorPacket request)
        => SensorPacket.Filter(ref reader, ref request);
}
