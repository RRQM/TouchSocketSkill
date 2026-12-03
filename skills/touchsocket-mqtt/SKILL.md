---
name: touchsocket-mqtt
description: 使用 TouchSocket MQTT 客户端或 Broker 实现连接、订阅、发布、认证与会话管理。适用于物联网遥测和主题分发；在 MQTT 上调用远程方法时使用 RPC 专项的 MQTT RPC 指引。
---

# MQTT

先确认客户端还是 Broker、对端协议、主题、认证和所需 QoS，保留现有 Broker。读 [MQTT 实现流程](references/mqtt.md)，完成实际订阅与发布往返，不以 TCP 连接成功代替会话建立。

开源引用 TouchSocket.Mqtt；统一 Pro 用 TouchSocketPro 和 TSP_MQTT。按项目实际包核实 MqttTcpClient/MqttTcpService 或新 MqttClient/MqttServer 的签名，不混用 SetupAsync 与构造参数入口。

交付所需引用、配置、处理消息代码、启动顺序和成功判据。业务请求响应需要关联条件；若任务明确是远程方法，选择 MQTT RPC，普通消息不额外引入 RPC。

## 内置代码

按需读取 [完整代码与可运行工程](references/examples.md)。代码、项目文件、依赖和执行命令全部随包提供；无需下载框架源码或跳转外部文档。已有工程只移植当前需要的部分。

## Pro 专业组件

[Pro MqttClient/MqttServer 完整双端](references/examples.md) 随技能提供。新通用宿主使用构造参数及直接属性；普通配置型组件沿用 SetupAsync。统一引用 TouchSocketPro、启用需要的 TSP_*，不能混装重复定义同名通信类型的开源 DLL。
