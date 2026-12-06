# 自定义协议与适配器

## 先固定报文契约

为实际设备写出字段偏移、长度单位、是否包含头/尾、端序、站号、功能码、事务号、校验覆盖范围和最大长度。用设备给出的十六进制样本与期望值验证，不能只验证自己编码再解码。

标准终止符、定长、长度头优先使用已有内置适配器；需要状态机、校验或特定设备模型时，直接继承 `CustomDataHandlingAdapter<TRequest>` 实现 `Filter`，解析入口统一走 `TryParseRequest`。不要选 `CustomFixedHeaderDataHandlingAdapter` / `IFixedHeaderRequestInfo` 这类固定头封装：它们只覆盖“整头已到”的窄场景，半包头状态与坏帧重同步仍要另写一套，属存量兼容。

普通 TCP/串口/NamedPipe 在连接前挂独立适配器实例；UDP 每段是一份完整数据报，跨报文组包必须由协议明确规定。MQTT、WebSocket、DMTP 或 HTTP 已有协议层时，本技能编解码的是其业务载荷或明确扩展点；不替换框架握手、主题、WebSocket 帧和 RPC 关联模型。

## 解析入口只有 TryParseRequest

`TryParseRequest(ref TReader reader, out TRequest request)` 由适配器基类提供，内部循环推进 `Filter`。因此自定义帧的产出只能在 `Filter<TReader>` 中决定，调用方只通过 `TryParseRequest` 取帧：不要在 `Received` 回调里按长度手写拼接缓存，也不要维护第二套接收缓冲。`IRequestInfo` 模型只存状态（长度、已读标量），不放缓存、连接或池化对象。

`Filter<TReader>(ref reader, beCached, ref request)` 的返回值：

| 返回 | 含义 | 约束 |
| --- | --- | --- |
| Cache | 本帧还缺数据 | 不提交游标；未完成状态留在 `request` 中 |
| Success | 完整且校验通过 | 推进恰好一帧，产出模型 |
| GoOn | 已消费无效部分继续找 | 必须已 `Advance`，防止死循环；长串坏数据用迭代而非递归 |

这是必须遵守的三条约定：

- `Cache`/`GoOn` 退出时按协议清除未完成状态（例如 `request = null` 或把已读长度归零），否则下次复用到旧长度，帧会错位。
- 先检查 `BytesRemaining` 与固定头，再读长度；计算总长防负值、整数溢出与上限，确认完整后才提交游标。
- 取得 `GetSpan(HeaderLength)` 后不要再 `GetMemory`（可能扩容跨段缓存），先把站号、事务号等头部标量全部取出，再取整帧内存。

无意义字节扫描在 `Filter` 内迭代推进；魔数只收到一部分时保留可能的前缀；CRC/功能码/站号检查通过前不唤醒请求等待。若仅在完整帧时产出值模型，可重写 `IsBeCached(in request)` 返回 false，省掉默认 struct 的相等比较；需要跨批保存部分模型时不要这样做。

## 宿主决定能否保留半包

| 宿主 | 输入形态 | 能否挂适配器 |
| --- | --- | --- |
| 普通 TCP/串口/NamedPipe 客户端、DMTP/Modbus/MQTT 等协议宿主 | 框架接收循环 | 能：注册适配器后由框架调用 `TryParseRequest` |
| 通用传输宿主 `PipelineServer` / `PipelineClient`（新包更名 `PipelineTransportServer` / `PipelineTransportClient`） | `Input` 是 `PipeReader` | 能：自建读循环并显式调用 `TryParseRequest` |
| 事件型宿主 `PipelineEventServer` / `PipelineEventClient`（新包更名 `PipelineTransportEvent*`） | `Received` 回调整段数据 | 不能：回调返回后框架 `AdvanceTo(End)`，未消费半帧直接丢，只适合整包业务事件 |

Pro 通用传输服务端读循环（`using TouchSocket.Core; using TouchSocket.Sockets;`）：

```csharp
internal sealed class SensorServer : PipelineServer
{
    protected override async Task OnConnectedAsync(PipelineSession session, CancellationToken token)
    {
        using var adapter = new SensorAdapter();
        using var owner = new PooledBytesReader();
        while (!token.IsCancellationRequested)
        {
            var read = await session.Input.ReadAsync(token);
            owner.Reset(read.Buffer);
            var reader = owner;                       // using 变量不能作 ref（CS1657）
            while (adapter.TryParseRequest(ref reader, out var packet))
            {
                await HandlePacketAsync(session, packet, token);   // 业务处理，借用载荷在此处消费完
            }
            session.Input.AdvanceTo(read.Buffer.GetPosition(reader.BytesRead), read.Buffer.End);
            if (read.IsCanceled || read.IsCompleted)
            {
                return;
            }
            owner.Clear();                            // AdvanceTo 之后再回收
        }
    }
}
```

要点：

- `AdvanceTo(已消费, End)` 保留未消费的半帧，`examined` 传 `End` 让 Pipe 尽快释放已检查区域。
- 借用载荷必须在下次 `Reset`/`GetMemory`/`AdvanceTo`/`Clear` 前用完；要跨 await 排队或回写业务队列时，复制到自有块，或只把标量交给 WaitPool。
- 客户端读 `client.Input` 用同一循环；一条输入只允许一个读取者，不要再叠加事件回调或框架接收循环。
- 已有协议宿主（DMTP/Modbus/MQTT/HTTP）自带适配器位置时直接注册，不要另起读循环。
- 连接级适配器与读取池随 `OnConnectedAsync` 结束释放；服务端全局资源放 `DisposeServices`，客户端自有资源放 `DisposeAsyncCore`。

## 组包与载荷

结构体实现 `IRequestInfo` 并不自动使网络回调 0 GC；实际分发接口可能装箱。typed pull、池化引用模型、同步标量消费分别适用于不同场景。参考样板把完整帧载荷作为借用 `Memory`，响应整数在回调内解码后才唤醒等待者。

长度字段、CRC、转义和业务字段分别验证。Modbus 的 CRC、MBAP 长度以及功能码扩展是参考实现，不是所有设备协议的默认格式。PLC 多寄存器字序、位域、BCD、文本编码与缩放由设备规定。
