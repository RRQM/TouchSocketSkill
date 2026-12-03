using TouchSocket.Core;

namespace TouchSocketSkill.CustomProtocols;

public delegate ValueTask PacketSender(SensorPacket packet, CancellationToken cancellationToken);

// 每个连接代际创建一个通道。返回标量，不把借用 payload 或池化 pending 暴露给调用方。
public sealed class SensorCommandChannel : IDisposable
{
    private readonly object sync = new();
    private readonly WaitHandlePool<Pending> waits = new(0, ushort.MaxValue);
    private readonly Stack<Pending> pendingPool;
    private readonly SemaphoreSlim gate;
    private readonly PacketSender send;
    private int operations;
    private int issued;
    private bool closed;
    private bool disposed;

    public SensorCommandChannel(PacketSender send, int maximumInFlight = 8)
    {
        ArgumentNullException.ThrowIfNull(send);
        if (maximumInFlight < 1 || maximumInFlight > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(maximumInFlight));
        this.send = send;
        gate = new SemaphoreSlim(maximumInFlight, maximumInFlight);
        pendingPool = new Stack<Pending>(maximumInFlight);
        for (var i = 0; i < maximumInFlight; i++) pendingPool.Push(new Pending());
    }

    public async ValueTask<int> ReadValueAsync(byte station, byte function, ReadOnlyMemory<byte> payload, CancellationToken cancellationToken)
    {
        lock (sync)
        {
            ThrowIfClosed();
            operations++; // 包括仍在 gate 上排队的调用。
        }
        var acquired = false;
        Pending? pending = null;
        AsyncWaitData<Pending>? waiter = null;
        try
        {
            await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            acquired = true;
            lock (sync)
            {
                ThrowIfClosed();
                cancellationToken.ThrowIfCancellationRequested();
                // 保守策略：连接代际内不重用序号，避免环绕后的旧包误匹配。
                if (issued == ushort.MaxValue)
                {
                    CloseLocked();
                    throw new IOException("Sequence exhausted; create a new connection and channel.");
                }
                pending = pendingPool.Pop();
                pending.Station = station;
                pending.Function = function;
                waiter = waits.GetWaitDataAsync(pending);
                issued++;
            }
            await send(new SensorPacket(checked((ushort)waiter.Sign), station, function, 0, payload), cancellationToken).ConfigureAwait(false);
            var status = await waiter.WaitAsync(cancellationToken).ConfigureAwait(false);
            status.ThrowIfNotRunning();
            return waiter.CompletedData.Value;
        }
        finally
        {
            lock (sync)
            {
                waiter?.Dispose();
                if (pending != null)
                {
                    pending.Sign = 0;
                    pending.Station = pending.Function = 0;
                    pending.Value = 0;
                    pendingPool.Push(pending);
                }
                if (acquired) gate.Release();
                operations--;
            }
        }
    }

    // 仅传入已通过长度/CRC 检查的完整帧；在 reader/输入回收前调用。
    public bool TryComplete(in SensorPacket response)
    {
        if (response.Flags != SensorPacket.ResponseFlag) return false;
        lock (sync)
        {
            // 同一把锁覆盖登记、查找完成与 Dispose，旧等待引用不会跨回收边界使用。
            if (closed || !waits.TryGetDataAsync(response.Sign, out var waiter) || waiter.Status != WaitDataStatus.Default) return false;
            var pending = waiter.PendingData;
            if (response.Station != pending.Station || response.Function != pending.Function || response.Payload.Length != 4)
            {
                CloseLocked();
                throw new InvalidDataException("Response metadata does not match the pending request.");
            }
            pending.Value = TouchSocketBitConverter.BigEndian.To<int>(response.Payload.Span);
            waiter.Set(pending);
            return true;
        }
    }

    public void Close()
    {
        lock (sync) CloseLocked();
    }

    private void CloseLocked()
    {
        if (closed) return;
        closed = true;
        waits.CancelAll();
    }

    private void ThrowIfClosed()
    {
        if (closed) throw new OperationCanceledException("Command channel closed.");
    }

    public void Dispose()
    {
        lock (sync)
        {
            if (disposed) return;
            CloseLocked();
            // Close 后先等待调用退出，再 Dispose；不能让 finally Release 已销毁的门限。
            if (operations != 0) throw new InvalidOperationException("Await outstanding calls before disposing the channel.");
            disposed = true;
            gate.Dispose();
        }
    }

    private sealed class Pending : IWaitHandle
    {
        public int Sign { get; set; }
        public byte Station;
        public byte Function;
        public int Value;
    }
}
