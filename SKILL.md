---
name: touchsocket
description: 使用 TouchSocket 或 TouchSocketPro 完成组件选型、项目接入、通信开发、排错和迁移。适用于跨组件任务、首次使用或尚未明确具体组件的需求；已明确的专项按内置技能路由处理。
---

# TouchSocket

把需求落实为可用的通信功能。先利用请求和项目判断要连接什么、双方角色、消息格式和部署环境；信息足够时直接推进，不要求用户先了解框架术语。

## 按任务读取

以下文件随本技能分发，按需读取即可，不依赖子技能被单独安装。不要一次加载全部专项。已安装的同名专项也可独立使用。

| 当前任务 | 读取 |
| --- | --- |
| 初次使用、组件选择、第一次通信 | [入门与选型](skills/touchsocket-start/SKILL.md) |
| NuGet、开源/Pro、配置、模块、日志/DI、多项目 | [安装与配置](skills/touchsocket-setup/SKILL.md) |
| ConsoleAction、控制台菜单、启动参数与交互命令 | [安装与配置](skills/touchsocket-setup/SKILL.md) |
| TCP/UDP/TLS、串口、管道、连接收发、CoAP/KCP | [基础通信](skills/touchsocket-networking/SKILL.md) |
| 自定义协议、IoT/PLC/上位机报文、BytesPool、适配器、WaitPool、低分配 | [数据处理适配器](skills/touchsocket-data-adapters/SKILL.md) |
| HTTP、WebSocket、WebAPI、Socket.IO、Web 宿主 | [Web 通信](skills/touchsocket-web/SKILL.md) |
| RPC、DMTP、代理、JSON/XML/MQTT RPC、文件/通道 | [远程调用](skills/touchsocket-rpc/SKILL.md) |
| MQTT 客户端、Broker、主题、会话 | [MQTT](skills/touchsocket-mqtt/SKILL.md) |
| Modbus、S7、PLC Bridge、HSMS/SECS-II | [工业通信](skills/touchsocket-industrial/SKILL.md) |
| Redis 客户端或兼容服务端 | [Redis](skills/touchsocket-redis/SKILL.md) |
| SSH/SFTP、远程命令与文件 | [SSH](skills/touchsocket-ssh/SKILL.md) |
| SMB 共享、目录与文件服务 | [SMB](skills/touchsocket-smb/SKILL.md) |
| MCP 工具、资源、提示模板、客户端/服务端 | [MCP](skills/touchsocket-mcp/SKILL.md) |
| 复现、定位和修复已有问题 | [排错](skills/touchsocket-troubleshoot/SKILL.md) |
| 升级、兼容性审计 | [升级](skills/touchsocket-upgrade-5/SKILL.md) |

组合任务按实际依赖串联。例如首次接入仪表：选型 → 必要的安装配置 → 组件收发 → 验证。已有 MQTT 工程新增订阅直接进入 MQTT，不重复创建项目或安装整套依赖。

Pro 选型及新增入口读 [专业组件覆盖表](references/pro-components.md)。通用传输按使用它的协议进入专项：Pipeline/UnixSocket 在基础通信，HttpTransportClient 在 Web，McpClient/McpServer 在 MCP；不将所有协议写成 SetupAsync 模板。

## 共同判断

- 用户项目实际解析的包决定 API。使用本技能内置的片段和可运行工程作为起点；已有项目按其真实 NuGet 引用、中央配置和编译诊断调整。
- 开源 DLL 与统一 Pro 源码包是不同分发方式。采用统一源码包时安装 `TouchSocketPro` 并启用所需 `TSP_*`，不能把旧 Pro 分包当成当前安装方案。按需读 [包与组件索引](references/assembly-catalog.md)。
- 普通配置型组件使用 `TouchSocketConfig` / `SetupAsync`；通用传输入口的必需地址、名称或依赖走构造参数，具有默认值的可选配置直接暴露属性。不要新建公开选项包装类，或继续使用已移除的 KCP/UDP 选项对象；PipeOptions 与已有 TLS 证书配置按框架类型复用。先核实目标包版本，再选择配置方式。
- 优先使用框架已有会话管理、适配器、插件、等待匹配和代理能力，说明解决用户哪项工作，省略通用协议科普与无依据的性能承诺。
- 自定义设备/业务二进制协议按数据处理适配器专项使用 BytesPool 的泛型 ref 编解码；解析入口统一为 `CustomDataHandlingAdapter<TRequest>` + `TryParseRequest`，通用传输自建读循环也显式调用它，不在事件回调里手写拼帧；请求等待参考 Modbus 用 WaitPool 完成。构建解析力求稳态 0 B/op，异步等待、装箱和完整通信另测分配。
- 发送完成、收到响应、业务成功分别验证；给出执行入口、预期结果和停止方法。只做过编译时如实记录，不宣称设备互通或授权运行成功。

需要检查消费工程时读 [项目内核对与扩展](references/repository-workflow.md)；生成输出缺失或修改契约时读 [源生成器](references/source-generators.md)。消费项目不执行产品版本递增、全仓打包或无关测试。
