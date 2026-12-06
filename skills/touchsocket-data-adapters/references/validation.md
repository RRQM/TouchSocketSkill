# 样板与验证

完整样板：[报文与适配器](../assets/sensor-protocol/SensorPacket.cs)、[命令通道](../assets/sensor-protocol/SensorCommandChannel.cs)、[功能与分配验证](../assets/sensor-protocol/Program.cs)。复制到现代 .NET 控制台，按现有包管理引用实际可用的 TouchSocket.Core，不依赖网络设备或 Pro 授权。

## 演示帧

固定头 10 字节：魔数 0x5453（大端）、版本 1、站号 1 字节、事务号 2 字节（大端）、功能码 1 字节、标志 1 字节、载荷长度 2 字节（大端）。后接最多 1024 字节载荷及小端 CRC16/Modbus 算法的 2 字节校验。CRC 覆盖头与载荷，不包括自身。它是自定义教学帧，不是 Modbus 协议帧。

Flags 0 表示请求、1 表示响应、2 表示上报。等待样板响应为大端 Int32 标量；可变长业务响应应设计独立拥有者及明确回收，而不能把借用 payload 直接返回给 await 后的调用方。

## 最少需要验证

- 对照已知字节字段/端序和独立 CRC 样本，空载荷、最大载荷、超长拒绝。
- 每个切点的半包与恢复、多帧连续输入、跨段头/体/尾、错误校验和长串无效前缀。
- writer 的实际提交长度、ValueByteBlock 增长后锚点回填、Segmented/Pipe writer 的能力与借用内存生命周期。
- WaitPool 的立即响应（先于发送 await 返回）、乱序、重复、未知/迟到事务、业务字段不匹配、发送失败、取消、关闭与排队请求退出。
- 没有事务号时的串行及取消后终止/重建策略；不要用带序号样板冒充已验证无序号设备。

## 接入实际通信

普通 TCP/串口/NamedPipe 对象在连接前通过对应工厂创建独立 SensorAdapter；它默认不支持 IRequestInfo 模型发送，不能假设 SendAsync(packet) 会调用 Build。PacketSender 可以先在 ValueByteBlock/已有 writer 中 Build(ref writer)，await 实际 Memory 发送完成后再释放块。委托在连接生命周期内配置，避免逐请求捕获闭包。

Received 回调中处理完整模型，在借用载荷失效前 TryComplete；主动上报走单独业务路径。连接关闭时 channel.Close，等待在途及排队调用退出，再 Dispose。发送委托也必须遵守连接关闭和取消，不让已断线的发送永久挂起。

普通回调将 struct 装箱为 IRequestInfo 的开销单独测量。严格控制分配时在 `PipelineServer/Client` 或协议宿主的读取循环里复用 `PooledBytesReader`，循环条件固定为 `TryParseRequest(ref reader, out var packet)`，消费模型后按 `reader.BytesRead` 推进底层 `PipeReader`；半包保留与断线重连各跑一次，确认未消费字节没有被 `AdvanceTo(End)` 丢弃。`Input` 只由一个读取者拥有，不能在普通客户端原有接收循环旁再起第二个读取者。`PipelineEventServer/Client` 的回调在返回后按 End 推进，不能用来验证分帧。

## 分配测量

预先创建并预热适配器、缓冲区、样本、委托、pending 池及等待路径。同步编解码可用 GC.GetAllocatedBytesForCurrentThread，计时与日志放到循环外；跨线程 await 不能将该线程计数前后相减当作总分配。

分开报告：连续输入 typed pull、复用分段 reader、接口回调装箱、WaitPool 快速完成与真实挂起。重复使用 ValueTask source 时保持每次只消费一次。整个异步请求的分配可在隔离进程用 BenchmarkDotNet 的 MemoryDiagnoser 或运行时事件测量；同时报告负载和路径。

0 B/op 是在指定预热、输入和实现范围内的实测分配，不表示从未 GC、池冷启动不分配或错误路径无分配。保持校验、截止和资源拥有权，不能靠省掉这些步骤获得“0 GC”。
