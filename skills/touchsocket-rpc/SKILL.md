---
name: touchsocket-rpc
description: 使用 TouchSocket 实现 RPC 契约、服务注册、代理、DMTP、JSON-RPC、XML-RPC、MQTT RPC 以及 DMTP 通道和文件扩展。适用于远程调用与节点通信，普通 MQTT 消息使用 MQTT 专项。
---

# RPC 与 DMTP

1. 明确对端协议、客户端/服务端角色、契约和调用是否产生副作用；保留用户指定协议。先读 [服务与协议入口](references/contracts.md)。
2. 选择开源对应组件包，或统一 TouchSocketPro 及 TSP_RPC/TSP_DMTP/TSP_JSONRPC/TSP_XMLRPC/TSP_MQTT_RPC。Pro 通信类型由一个项目生成；下游代理确有需要时才直接引用并定义 TSP_DISABLED。
3. 注册服务、配置序列化和实际容器，再建立连接、完成必要握手并调用。普通组件与新 DmtpClient/DmtpServer 的配置入口不同。
4. 依据 [调用可靠性](references/reliability.md) 处理超时、取消、调度、重入和断线；扩展通道、文件或远程流时读 [DMTP 扩展](references/dmtp-features.md)。
5. 用双方真实进程或回环校验方法结果及错误恢复，输出实际运行入口。只生成了代理或通过编译不算 RPC 调用成功。

先使用本技能内置的服务、契约和调用代码，按实际 NuGet 引用和编译诊断接入。不要因注册了某个服务就假设所有传输和序列化路径可用。

## 内置代码

按需读取 [完整代码与可运行工程](references/examples.md)。代码、项目文件、依赖和执行命令全部随包提供；无需下载框架源码或跳转外部文档。已有工程只移植当前需要的部分。

## Pro 专业组件

[Pro 文件、远程流、路由、中继与像素流](references/pro-extensions.md) 随技能提供。新通用宿主使用构造参数及直接属性；普通配置型组件沿用 SetupAsync。统一引用 TouchSocketPro、启用需要的 TSP_*，不能混装重复定义同名通信类型的开源 DLL。
