---
name: touchsocket-networking
description: 使用 TouchSocket 开发 TCP、UDP、KCP、TLS、串口、NamedPipe、Pipeline、适配器及请求响应，核实 CoAP 能力。适用于连接、收发和自定义通信组件，不用于替代具体工业或消息协议。
---

# 基础通信

先确定对端接口、客户端/服务端角色、完整消息边界和已有工程。按 [连接入口](references/connections.md) 选择普通组件或通用管道，按 [消息与所有权](references/messages.md) 实现接收、解析、请求匹配和释放。扩展框架组件时再读 [组件扩展](references/extensions.md)。

任务重点是自定义报文、设备协议或稳态分配优化时，优先使用已安装/总入口内置的 touchsocket-data-adapters 专项。独立使用本技能时仍按本地说明选择 BytesPool，并以 Modbus 的 WaitPool 流程完成自定义请求等待，不为每个请求新建 TaskCompletionSource。

开源按组件选择 TouchSocket、TouchSocket.SerialPorts、TouchSocket.NamedPipe、TouchSocket.CoAP。统一 Pro 只引用 TouchSocketPro 并启用所需模块；基础 TCP/UDP/KCP/TLS/Pipeline 默认包含，现代串口另需 System.IO.Ports。保留现有中央包配置和实际包版本，不混装提供相同类型的开源 DLL。

实现完整的配置、连接/监听、收发、取消/断线和资源收尾。先做一次可观察的消息往返，再检查当前改动涉及的分包、并发和错误恢复。物理串口或设备不可用时明确报告编译/模拟范围。

先读本技能的内置示例，按已有项目的 NuGet 引用和编译诊断接入。资料和运行工程随技能一起分发。

## 内置代码

按需读取 [完整代码与可运行工程](references/examples.md)。代码、项目文件、依赖和执行命令全部随包提供；无需下载框架源码或跳转外部文档。已有工程只移植当前需要的部分。

## Pro 专业组件

[Pro 传输、直接属性与 KCP](references/pro-transports.md) 随技能提供。直接属性样板基线为 `5.0.0-beta.349`，不要将此形状套到不支持它的旧 beta。构造参数只保留必需地址或依赖，可选队列、窗口、超时、串口参数直接设置属性；普通配置型组件沿用 SetupAsync。

KCP 回答必须区分本地就绪、收到首包后接受会话、协议握手和业务响应；不得把 KCP 当原生 UDP 数据报或承诺远端 EOF。UDP 的每段数据报与空报文、KCP 的多次字节流读取分别使用对应内置工程验证。
