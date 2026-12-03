# 自定义协议与适配器

## 先固定报文契约

为实际设备写出字段偏移、长度单位、是否包含头/尾、端序、站号、功能码、事务号、校验覆盖范围和最大长度。用设备给出的十六进制样本与期望值验证，不能只验证自己编码再解码。

标准终止符、定长、长度头先使用内置适配器。需要状态机、校验或特定设备模型时，选择 CustomDataHandlingAdapter<TRequest> 或目标包中适合的固定头/大包模型，避免重新维护第二套接收缓存。普通 TCP/串口/NamedPipe 按对应配置注册独立适配器实例；UDP 保留报文边界，跨报文组包需协议明确规定。

MQTT、WebSocket、DMTP 或 HTTP 已有协议层时，该技能编解码的是其业务载荷或明确扩展点；不替换框架握手、主题、WebSocket 帧和 RPC 关联模型。

## Filter 与 typed pull

CustomDataHandlingAdapter 的 Filter<TReader>(ref reader, beCached, ref request) 通常返回：

- Cache：还缺数据，保留本帧需要的未消费数据和必要状态。
- Success：完整且校验通过，推进恰好一个帧并产出模型。
- GoOn：已丢弃/消费异常部分继续寻找，必须保证游标前进，防止死循环或递归耗尽。

TryParseRequest(ref reader, out TRequest) 可在调用方提供的序列上 typed pull，适合控制 IRequestInfo 装箱与同步生命周期。输入缓存仍由调用方按未消费区域保留；返回 false 不代表适配器替调用方永久保存了所有输入字节。

先检查 BytesRemaining 与固定头，再读取长度；计算总长时防负值、整数溢出与上限，确认完整帧后才提交游标或分配 body。设计有状态头解析时区分“头已消费的暂存请求”和“尚未消费的整帧”；Reset、缓存超时、断线应清除对应状态。

若仅在完整帧时产出值模型，可重写 IsBeCached(in request) 返回 false，避免对默认 struct 做不必要的相等比较/装箱。这不适用于确实需要跨批次保存部分模型的解析器。

无意义字节扫描在 Filter 内迭代推进，避免为长串坏数据反复返回 GoOn 导致递归。魔数只收到一部分时保留可能的前缀；CRC/功能码/站号检查通过前不唤醒请求等待。

## 组包与载荷

结构体实现 IRequestInfo 并不自动使网络回调 0 GC；实际分发接口可能装箱。typed pull、池化引用模型、同步标量消费分别适用于不同场景。参考样板把完整帧载荷作为借用 Memory，响应整数在回调内解码后才唤醒等待者。

长度字段、CRC、转义和业务字段分别验证。Modbus 的 CRC、MBAP 长度以及功能码扩展是参考实现，不是所有设备协议的默认格式。PLC 多寄存器字序、位域、BCD、文本编码与缩放由设备规定。

