# 契约与协议

| 需求 | 组件/包 | Pro 符号 |
| --- | --- | --- |
| 通用注册、代理、上下文 | TouchSocket.Rpc | TSP_RPC |
| 双向调用及节点扩展 | TouchSocket.Dmtp | TSP_DMTP |
| 既有 JSON-RPC / XML-RPC 对端 | TouchSocket.JsonRpc / TouchSocket.XmlRpc | TSP_JSONRPC / TSP_XMLRPC |
| 已有 MQTT 通道上的调用 | TouchSocket.Mqtt.Rpc | TSP_MQTT_RPC |

统一 Pro 引用 TouchSocketPro，不安装旧 Pro.Dmtp 等分包。DMTP 专业扩展与原命名空间的关系按实际包核实。旧框架使用 DispatchProxy 时检查其显式依赖。

## 服务、代理和 DI

先定义业务契约、显式调用名、参数和返回结果。根据目标协议声明 DmtpRpc/JsonRpc/XmlRpc/MqttRpc 等对应特性，注册到实际服务所用的 RpcStore。确定单例、瞬态、scope 及依赖生命周期，不用另一个临时 provider 注册“看起来相同”的服务。

使用目标包支持的 GeneratorRpcProxy / 生成接口代理时核实 partial、访问性、命名空间和协议生成器。先构建消费工程并检查生成诊断，再引用实际生成方法；不手写猜测的代理类名，不修改 obj 下文件。

Pro 多项目由通信基础库生成唯一通信实现，下游引用该库；下游直接使用 Pro 生成业务代理时定义 TSP_DISABLED。类型冲突检查引用图与生成文件，不能以全局别名改变程序集身份。

## DMTP

普通 TcpDmtpClient/TcpDmtpService 使用配置型入口，协议扩展在启动前注册。握手身份与 Token 按对端一致配置，连接完成后确认握手成功再调用 Actor。

Pro 通用 DmtpClient/DmtpServer 由连接器/监听器构造，使用直接属性和服务注册，不走 SetupAsync。不要只替换旧类型名而保留旧配置代码。Actor 绑定当前认证连接，重连后重新获取，不缓存为跨连接的全局对象。

## JSON/XML 与 MQTT RPC

JSON-RPC 对齐对端的方法名、参数、请求 ID、通知和错误；XML-RPC 对齐数据类型、方法名及编码。使用 HTTP/TCP/WebSocket 的入口按具体组件核实，HTTP 成功不自动保证 Caller 是 TCP 会话。

MQTT RPC 先完成 MQTT 连接及主题/权限约定，再配置调用方和响应方契约。普通消息订阅成功不等于响应主题或调用关联正确；测试两个独立请求以及超时取消，避免跨客户端串响应。

