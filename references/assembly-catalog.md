# 组件与包索引

由维护仓库的组件目录生成。先核实实际包及公开 API，不能把源码项目名当成 NuGet 分发名。Pro 列统一引用 TouchSocketPro，不安装旧专业版分包。没有开源包的记录不代表可以猜一个同名包。

| 组件 | 开源 NuGet | 统一 Pro 模块 | 用途 |
| --- | --- | --- | --- |
| BytesPool 字节读写 | TouchSocket.Core | 默认包含 | 协议构建解析、内存拥有权与稳态分配优化 |
| 数据处理适配器 | TouchSocket.Core | 默认包含 | IoT、PLC、上位机和设备协议分帧及模型解析 |
| WaitPool 请求等待 | TouchSocket.Core | 默认包含 | 参考 Modbus 的事务匹配、待处理对象复用与取消关闭 |
| TCP / TLS | TouchSocket | 默认包含 | 设备长连接、会话和适配器分帧 |
| UDP | TouchSocket | 默认包含 | 独立数据报、广播与端点收发 |
| NamedPipe | TouchSocket.NamedPipe | TSP_NAMEDPIPE | 本机进程通信 |
| 串口 | TouchSocket.SerialPorts | TSP_SERIALPORTS | 仪器仪表、扫码器，现代框架补 System.IO.Ports |
| Pipeline | Pro 专有 | 默认包含 | Pro 管道读写与可替换连接，不猜独立管道包 |
| HTTP / WebSocket | TouchSocket.Http | TSP_HTTP | HTTP 请求响应、SSE、静态资源和实时消息 |
| WebAPI | TouchSocket.WebApi | TSP_WEBAPI | 业务方法映射与参数绑定 |
| Swagger | TouchSocket.WebApi.Swagger | TSP_WEBAPI_SWAGGER | WebAPI 接口查看和调试 |
| Socket.IO | TouchSocket.SocketIo | TSP_SOCKETIO | 事件、Ack 与命名空间，服务端按分发核实 |
| RPC 基础 | TouchSocket.Rpc | TSP_RPC | 契约、注册、代理、调用上下文 |
| DMTP | TouchSocket.Dmtp | TSP_DMTP | 双向 RPC、路由、通道与文件扩展 |
| JSON-RPC | TouchSocket.JsonRpc | TSP_JSONRPC | 接入约定的 JSON-RPC 对端 |
| XML-RPC | TouchSocket.XmlRpc | TSP_XMLRPC | 接入约定的 XML-RPC 对端 |
| MQTT RPC | TouchSocket.Mqtt.Rpc | TSP_MQTT_RPC | MQTT 消息通道上的远程方法调用 |
| MQTT | TouchSocket.Mqtt | TSP_MQTT | 客户端、Broker、发布订阅与会话 |
| Modbus | TouchSocket.Modbus | TSP_MODBUS | 开源主站，Pro 从站与相关扩展 |
| PLC Bridge | Pro 专有 | TSP_PLCBRIDGES | Pro 点位采集、驱动与请求合并 |
| S7 | Pro 专有 | TSP_S7 | Pro 西门子设备接入，型号与访问能力按实际验证 |
| HSMS / SECS-II | TouchSocket.Semi | TSP_SEMI | 半导体设备与主机消息交互 |
| Redis | TouchSocket.Redis | TSP_REDIS | RESP 客户端及实现范围内的兼容服务端 |
| SSH / SFTP | Pro 专有 | TSP_SSH | Pro 命令、Shell 与文件操作，补密码学依赖 |
| MCP | TouchSocket.Mcp | TSP_MCP | 工具、资源、提示模板和客户端，补 AI.Abstractions |
| CoAP | TouchSocket.CoAP | TSP_COAP | 受限设备请求响应，功能按实际实现核对 |
| Generic Host | TouchSocket.Hosting | TSP_HOSTING | 复用后台应用容器和生命周期 |
| ASP.NET Core | TouchSocket.AspNetCore | TSP_ASPNETCORE | 复用 Web 宿主，核实框架与 AspNetCore.App |
| RPC 限流 | TouchSocket.Rpc.RateLimiting | TSP_RPC_RATELIMITING | RPC 调用限流，补 System.Threading.RateLimiting |
| DMTP 像素流 | Pro 专有 | TSP_DMTP_PIXSTREAM | Pro 图像传输，核实平台及 SkiaSharp 本机依赖 |
| SMB | Pro 专有 | TSP_SMB | SMB 共享客户端、认证、目录与文件操作 |
| KCP 通用传输 · NEW | Pro 专有 | 默认包含 | KcpTransportConnector/Listener，直接属性、可靠有序字节流、首包发现会话与确认排空；样板基线 .349 |
| Unix Domain Socket · NEW | Pro 专有 | 默认包含 | 本机可靠字节流，系统能力、唯一套接字路径及连接清理 |
| Memory / SharedMemory 传输 | Pro 专有 | 默认包含 | 进程内闭环及本机进程间共享内存 |
| TCP / UDP / KCP EndPoint 构造 · NEW | Pro 专有 | 默认包含 | 监听器接收 IPEndPoint；可选配置直接作为属性，启动时绑定端口 0 |
| HttpTransportClient · NEW | Pro 专有 | TSP_HTTP | 通用传输 HTTP/1.1、HTTP/2、重定向与升级 |
| HttpServer / IHttpServer · NEW | Pro 专有 | TSP_HTTP | 直接属性服务端、会话查询与连接管理 |
| Socket.IO 服务端 | Pro 专有 | TSP_SOCKETIO | 事件、Ack、命名空间及 HTTP 传输接入 |
| DmtpClient / DmtpServer / IDmtpServer · NEW | Pro 专有 | TSP_DMTP | 直接属性双向 RPC、握手与会话管理 |
| MqttClient / MqttServer / IMqttServer · NEW | Pro 专有 | TSP_MQTT | 直接属性 MQTT、Broker、订阅发布和会话管理 |
| McpClient / McpServer / IMcpServer · NEW | Pro 专有 | TSP_MCP | 新增通用传输 MCP，初始化、分页、工具调用和会话关闭 |
| ASP.NET Core MCP · NEW | Pro 专有 | TSP_MCP | AddMcpServer / UseMcp，共享容器与生命周期，另启 TSP_ASPNETCORE |
| ASP.NET Core DMTP / MQTT · NEW | Pro 专有 | TSP_ASPNETCORE | AddDmtpServer/UseDmtp、AddMqttServer/UseMqtt 和协议服务接口 |
| ModbusMaster / ModbusSlave · NEW | Pro 专有 | TSP_MODBUS | 传输连接与主从角色解耦，显式 Mbap/Rtu，站点映射 |
| S7Server | Pro 专有 | TSP_S7 | DB 与区域内存映射，客户端读写模拟闭环 |
| SMB 共享服务端 | Pro 专有 | TSP_SMB | 共享根目录、身份验证与文件访问 |
| DMTP 文件与多连接传输 | Pro 专有 | TSP_DMTP | FileOperator、MultithreadingFileOperator、分块与续传 |
| DMTP 远程流 / 访问 | Pro 专有 | TSP_DMTP | 流映射、目录信息、审批及拥有权 |
| DMTP 路由包 / 中继 | Pro 专有 | TSP_DMTP | 定向路由、双端身份、通道及连接清理 |

具体包版本、外部依赖、目标框架和授权以消费项目及包内 Readme 为准。此索引不固定默认安装版本，不承诺所有承载或设备支持范围。
