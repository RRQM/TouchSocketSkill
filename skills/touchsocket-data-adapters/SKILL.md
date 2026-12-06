---
name: touchsocket-data-adapters
description: 基于 TouchSocket.Core BytesPool 构建和解析自定义二进制协议，实现数据处理适配器与 WaitPool 请求等待，优化稳态分配。适用于物联网、PLC、上位机、串口/TCP/UDP 设备协议及业务载荷编解码。
---

# 数据处理适配器与低分配协议

面向设备与业务协议开发，优先复用 TouchSocket.Core 的字节读写、适配器及等待池。目标是在明确的稳态构建/解析路径达到 0 B/op，并对异步通信和请求等待分别测量；不能仅凭使用内存池就承诺整条链路 0 GC。

## 执行流程

1. 从设备规约和已有代码确定魔数、头长、长度口径、端序、校验、站号、功能码、事务号、最大帧及主动上报。已有协议库覆盖需求时复用，不重写 Modbus、MQTT 等框架协议。
2. 读 [BytesPool 选型与拥有权](references/bytespool.md)，按连续/分段、同步/异步和借用/持有选择 writer、reader 和缓冲区。用泛型 `ref TWriter/TReader` 完成编解码，避免结构体接口装箱。
3. 读 [分帧与适配器](references/framing.md)，实现完整帧后提交、半包保留、连续包和坏帧策略。解析入口必须是 `CustomDataHandlingAdapter<TRequest>` 的 `TryParseRequest`：普通连接与协议宿主直接注册适配器，Pro 通用传输在 `PipelineServer/Client` 的读循环中显式调用；不要在事件回调里手写拼帧。MQTT/WebSocket 等已有框架分帧只解析其业务载荷。
4. 涉及“发送命令并等待响应”，必须读 [参考 Modbus 的 WaitPool](references/waitpool.md)：发送前注册等待，按事务及业务字段验证，处理取消、断线、迟到和复用；无事务号协议串行化并处理超时后的失配风险。不为每个请求新建 TaskCompletionSource。
5. 按 [样板与验证](references/validation.md) 实现正确性及分配测量，说明测量边界、预热、帧大小、并发和实际 B/op；优化后重跑分帧、内存及等待竞争用例。

## 使用边界

开源按项目引用 TouchSocket.Core，实际网络组件再引用其包；统一 Pro 用 TouchSocketPro，Core 与基础 TCP/UDP 默认包含，串口等按模块配置。不要求消费项目拥有私有源码，不把 BytesPool 目录名当成独立 NuGet 包或命名空间。

为 IoT 设备、PLC 驱动、上位机命令通道、自定义 RPC/消息载荷提供相同编解码方法，保留各协议已有的事务和会话语义。本技能内置完整构建器、适配器、等待通道和验证入口，按实际包的编译诊断调整差异。

`PipelineEventServer/Client` 的 `Received` 回调在返回后按 `End` 推进，不能承担分帧；需要自定义协议时换 `PipelineServer/Client` 自建读循环，或交给已有协议宿主（新包已统一更名为 `PipelineTransport*`）。`CustomFixedHeaderDataHandlingAdapter`/`IFixedHeaderRequestInfo` 仅存量兼容，新代码直接实现 `Filter`。

本技能内附完整 [编解码与适配器](assets/sensor-protocol/SensorPacket.cs)、[WaitPool 命令通道](assets/sensor-protocol/SensorCommandChannel.cs) 及 [验证入口](assets/sensor-protocol/Program.cs)。样板使用自定义演示帧，不能冒充任何真实设备规约。

## 内置代码

按需读取 [完整代码与可运行工程](references/examples.md)。代码、项目文件、依赖和执行命令全部随包提供；无需下载框架源码或跳转外部文档。已有工程只移植当前需要的部分。
