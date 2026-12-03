# BytesPool 类型与生命周期

这些类型位于 TouchSocket.Core 命名空间，本技能内置类型选型与完整样板。先核实目标包的成员和泛型约束。

| 类型 | 选择场景 | 分配与拥有权 |
| --- | --- | --- |
| BytesWriter | 在已有连续 Memory 上写一帧或子协议 | 结构体，不负责租借/释放；容量由外层保证 |
| ValueByteBlock | 局部池化连续缓冲区、可增长构建 | 值类型但含资源，ref 传递；一次释放，不复制后分别 Dispose |
| ByteBlock | 跨 await 持有、需要引用拥有者的连续块 | 类实例本身会分配；数组池不消除包装对象分配 |
| SegmentedBytesWriter | 未知总长或多段输出 | 可复用类；Clear/Dispose 按契约，不能假定每次 new 都无分配 |
| PipeBytesWriter | 直接写可用的 PipeWriter | 结构体；Advance 提交字节，Flush/背压及管道生命周期另管 |
| BytesReader | 连续内存或临时 ReadOnlySequence 解析 | 结构体；跨段 GetMemory 可能租借合并，必须 Dispose |
| ByteBlock / ValueByteBlock 的读取面 | 已持有块可直接作为泛型 IBytesReader | 配对管理 BytesRead/Position 与块拥有权，不重复释放 |
| PooledBytesReader | 重复解析不同序列、复用跨段合并缓存 | 初始化一次，Reset 更换输入，最终 Dispose；借用数据可能在下一次读取/扩容时失效 |
| IBytesWriter / IBytesReader | 同一编解码器支持多种缓冲区 | 泛型约束加 ref 传递，避免装箱及值拷贝丢失游标 |
| IBytesBuilder | 可直接交给框架发送的报文构建契约 | 实现 MaxLength、Build<TWriter>(ref TWriter)；结构体转接口仍可能装箱 |
| WriterAnchor<TWriter> | 长度等固定字段先占位后回填 | ref struct，仅同步有效；遵循 Version、SupportsRewind 与扩容语义 |

仓库存在某个 .cs 文件不等于其中类型已编译公开。例如 ByteBlockReader 的旧定义可能仅保留为注释，不能凭文件名编写 new ByteBlockReader；选择目标包真实存在的 BytesReader、PooledBytesReader 或已持有的块读取面。

## 构建路径

固定上限的小帧可参考 ModbusTcpRequest：先向外层 writer 获取足够连续 Memory，再用 BytesWriter 在该区域编码；保留长度锚点，写完 body 后回填，计算校验，最后只对外层 Advance 实际长度。不能将 MaxLength 当成实际帧长发送。

不支持回退的分段/Pipe writer 上不要保存可能失效的裸 Span 后跨段回填。可先计算长度，或像样板一样预留完整小帧并在固定连续子 writer 内回填。自定义 writer 不能仅因 Version 相等就推断跨段 Span 一直有效；按具体实现确认。

字段读写优先 WriterExtension、ReaderExtension、Span/ReadOnlySpan 的类型及端序扩展，字符串使用目标包支持的 WriteNormalString/WriteString/WriteVarString 等约定接口。编码规则由规约决定，不把三种长度形式混用。

避免 MemoryStream+ToArray、临时 List<byte>、数组拼接、逐字段 BitConverter.GetBytes、LINQ、热路径十六进制字符串和逐帧插值日志。需要请求模型时优先标量/切片或明确拥有权的池化对象，不为了减少一处复制留下悬挂内存。

## 借用与异步

GetSpan/GetMemory 通常只看当前区域，不等于消费；用 Advance 推进。BytesRead 用于保存/恢复读位置。先将头部标量读到局部变量，再进行可能复用/扩容缓存的下一次 GetMemory，不能继续使用旧合并缓存上的 Span。

解析出的载荷切片依赖输入或 reader 缓存。在下一次 Reset/GetMemory/AdvanceTo/缓冲区回收前消费完；跨 await、队列、请求完成信号时必须持有独立拥有者或复制到受控池块。只把整数、站号等标量写进 WaitPool 的 pending 可以避免整帧持有。

发送缓冲区保持到 SendAsync/FlushAsync 所需消费完成。不要在方法 return 前释放仍由异步发送引用的 ValueByteBlock；不能把 using 作用域中的 Memory 返回给外部。池化的请求/响应对象在消费者处理完后才能归还，返回对象本身后立即重用会造成数据串改。

0 GC 与零拷贝分别判断：复用 PooledBytesReader 可以降低稳态分配，但跨段合并仍有复制；typed pull 的值模型可以无装箱，Received 回调将 struct 传为 IRequestInfo 则可能装箱。选择由真实消费方式决定。
