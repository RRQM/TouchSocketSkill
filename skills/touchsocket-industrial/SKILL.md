---
name: touchsocket-industrial
description: 使用 TouchSocket 实现 Modbus、S7、PLC Bridge 和 HSMS/SECS-II 设备读写、采集及主从站服务。适用于工业设备接入，区分模拟闭环与真实设备互通。
---

# 工业通信

先从上下文确定设备规约、连接方式、主从/主动被动角色及要读写的数据；缺失且会影响报文时才询问设备型号、地址表和连接参数。不能仅凭“PLC”推断 Modbus 或 S7。

读 [协议与读写](references/protocols.md)，按功能选择 TouchSocket.Modbus、TouchSocket.Semi 等开源组件，或统一 TouchSocketPro 和对应模块；串口、设备驱动及授权依赖按实际项目补齐。

从一次确定的读取开始，需要写入时使用用户指定点位和值，再扩大为轮询/桥接。给出工程配置、连接、数据映射、超时与清理，并校验实际返回数据。无设备时可做模拟主从闭环，明确哪些型号、现场参数和互通仍未验证。

新增设备驱动、PLC 私有报文或上位机命令通道时，使用可用的 touchsocket-data-adapters 专项；按 BytesPool 泛型 ref writer/reader 编解码并测量稳态分配，请求等待参考 Modbus 使用 WaitPool。现有协议组件已覆盖的部分直接复用，不在驱动外再造事务匹配层。

## 内置代码

按需读取 [完整代码与可运行工程](references/examples.md)。代码、项目文件、依赖和执行命令全部随包提供；无需下载框架源码或跳转外部文档。已有工程只移植当前需要的部分。

## Pro 专业组件

[Pro Modbus 主从站、S7 服务端与 PLC Bridge 完整工程](references/examples.md) 随技能提供。新通用宿主使用构造参数及直接属性；普通配置型组件沿用 SetupAsync。统一引用 TouchSocketPro、启用需要的 TSP_*，不能混装重复定义同名通信类型的开源 DLL。
