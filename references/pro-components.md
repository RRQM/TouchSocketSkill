# Pro 组件覆盖与选择

统一安装 TouchSocketPro，使用原 TouchSocket.* 命名空间。本技能把专业能力放入所属专项，代码随包提供；不用历史专业版分包，不依赖框架源码或外部文档。

| 组件/能力 | 配置与用途 | 内置入口 |
| --- | --- | --- |
| PipelineClient、PipelineEventClient、PipelineEventServer | 默认包含；手工管道或事件读写 | [基础通信代码](../skills/touchsocket-networking/references/examples.md) |
| TCP/TLS、UDP、KCP、Memory、SharedMemory、NamedPipe、SerialPort、UnixSocket 传输 | KCP 与直接属性样板为 .349；基础网络默认包含，其他按模块；仍需匹配协议语义 | [传输选型](../skills/touchsocket-networking/references/pro-transports.md) |
| HttpServer / IHttpServer | TSP_HTTP，监听器及直接属性、服务与插件 | [HTTP 双端](../skills/touchsocket-web/references/examples.md) |
| HttpTransportClient / IHttpTransportClient | 新增；TSP_HTTP，HTTP/1.1、HTTP/2、重定向、Upgrade/WebSocket | [HTTP 新入口](../skills/touchsocket-web/references/pro-http.md) |
| WebAPI、Swagger、JSON/XML-RPC | TSP_WEBAPI/TSP_WEBAPI_SWAGGER/TSP_JSONRPC/TSP_XMLRPC | [Web](../skills/touchsocket-web/SKILL.md)、[RPC](../skills/touchsocket-rpc/SKILL.md) |
| Socket.IO 服务端 | TSP_SOCKETIO，注册 SocketIoService、HTTP 插件接入 | [服务端代码](../skills/touchsocket-web/references/pro-http.md) |
| DmtpClient/DmtpServer/IDmtpServer | TSP_DMTP，双向调用、路由、会话管理及宿主 | [DMTP 双端](../skills/touchsocket-rpc/references/examples.md) |
| DMTP 文件、多线程文件、远程流、远程访问、路由包、缓存、Channel | TSP_DMTP，双方注册对应扩展 | [专业扩展](../skills/touchsocket-rpc/references/pro-extensions.md) |
| DMTP 像素流 | TSP_DMTP_PIXSTREAM，.NET 8+、SkiaSharp 及平台资源 | [像素流](../skills/touchsocket-rpc/references/pro-extensions.md) |
| RPC 限流 | TSP_RPC_RATELIMITING，System.Threading.RateLimiting | [调用可靠性](../skills/touchsocket-rpc/references/reliability.md) |
| MqttClient/MqttServer/IMqttServer | TSP_MQTT，直接属性、Broker 和会话管理 | [MQTT 双端](../skills/touchsocket-mqtt/references/examples.md) |
| MQTT RPC | TSP_MQTT_RPC | [RPC 契约](../skills/touchsocket-rpc/references/contracts.md) |
| ModbusMaster/ModbusSlave、TCP/UDP/RTU 旧入口、从站映射 | TSP_MODBUS，System.IO.Ports；帧类型与传输角色分开选择 | [工业双端](../skills/touchsocket-industrial/references/examples.md) |
| S7Client/S7Server、DB/Marker 等内存区 | TSP_S7 | [工业双端](../skills/touchsocket-industrial/references/examples.md) |
| PLC Bridge、驱动、点位、采集、对象生成 | TSP_PLCBRIDGES | [驱动与点位](../skills/touchsocket-industrial/references/examples.md) |
| HSMS/SECS-II、CoAP | TSP_SEMI/TSP_COAP，匹配设备协议 | [工业](../skills/touchsocket-industrial/SKILL.md)、[基础通信](../skills/touchsocket-networking/SKILL.md) |
| Redis | TSP_REDIS，RESP 客户端及支持的服务端命令 | [Redis](../skills/touchsocket-redis/SKILL.md) |
| SSH、Shell、SFTP、SSH 服务端 | TSP_SSH，密码学依赖 | [SSH](../skills/touchsocket-ssh/SKILL.md) |
| SMB 客户端、共享服务端 | TSP_SMB，域/身份/共享及文件操作 | [SMB](../skills/touchsocket-smb/SKILL.md) |
| McpClient/McpServer/IMcpServer | 新增通用传输入口；TSP_MCP、AI.Abstractions | [完整 MCP 双端](../skills/touchsocket-mcp/references/examples.md) |
| ASP.NET Core 的 DMTP、MQTT、MCP | TSP_ASPNETCORE + 对应模块；.NET 8+ 与 AspNetCore.App | [宿主接入](../skills/touchsocket-web/references/pro-hosting.md)、[MCP 工程](../skills/touchsocket-mcp/references/examples.md) |
| Generic Host | TSP_HOSTING，宿主拥有依赖及生命周期 | [配置与宿主](../skills/touchsocket-setup/references/configuration.md) |

新入口样板单独标记包基线，旧包不一定包含新类型。保持用户项目的依赖和模块约束；类型缺失时核实目标版本，不复制本机开发仓库的相对文件、不混入另一套通信实现。

Release 编译和实际运行需要合法 Pro 授权。本包不含许可证；首次构建生成配置后在本机填写。Debug 可以检查 API 编译，但不能替代授权运行、设备互通、第三方兼容或发布验证。
