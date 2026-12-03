# 连接与入口

| 场景 | 普通入口与配置 | 统一 Pro 的连接入口 |
| --- | --- | --- |
| TCP 客户端/多会话服务 | TcpClient、TcpService；SetRemoteIPHost / SetListenIPHosts | TcpTransportConnector / TcpTransportListener |
| TLS | 普通 TCP 的 SSL 选项 | 对应 TCP 构造参数及 ClientSslOption |
| UDP | UdpSession；本地绑定、远端或发送目标 | UdpTransportConnector / UdpTransportListener |
| 串口 | SerialPortClient；端口、波特率、校验、停止位 | SerialPortTransportConnector / SerialPortTransportListener |
| 命名管道 | NamedPipeClient / NamedPipeService | NamedPipeTransportConnector / NamedPipeTransportListener |
| 手工管道读取或异步委托 | 按需求选择，避免多套接收循环 | PipelineClient / PipelineEventClient、PipelineServer / PipelineEventServer |
| 进程内或本机跨进程 | 按边界选择 | MemoryTransportListener.CreateConnector、SharedMemoryTransportConnector/Listener |

普通入口先 SetupAsync(TouchSocketConfig)，客户端 ConnectAsync，服务端 StartAsync；重用已有进程时不重复绑定端口。服务端业务对象属于具体会话，不能用全局“最后一个客户端”发送回包。

Pro 的 Pipeline 和通用协议宿主由构造参数接收连接器或监听器，按直接属性配置；PipelineServer 是抽象基类，简单事件服务选择 PipelineEventServer。TransportConnection 本身是抽象契约，不直接 new，也不调用 SetupAsync。

连接器负责建立连接并返回 TransportConnection，监听器 StartAsync 后 AcceptAsync。手动取得连接时调用方负责清理；交给协议宿主时遵循宿主/会话拥有权，不再另起读取循环。取消监听和释放已交付连接是不同操作，按实现核实。

协议依赖可靠有序字节流时不能任意改成 UDP。直接写 PipeWriter 前检查 SupportsDirectWrite；WebSocket 承载不能假设支持直接输出，应使用对应 SendAsync 路径。不能根据“都实现连接接口”推断所有协议支持所有承载。

TLS 先核对证书、主机名、客户端/服务端角色和信任链。演示自签名证书时仅信任明确的测试证书，不把无条件返回 true 的校验放进业务代码。

## CoAP 与 KCP

CoAP 开源包为 TouchSocket.CoAP，Pro 为 TSP_COAP，实际类型 CoAPClient/CoAPServer。按目标实现核对 CON/NON、确认、Token、选项、重传和超时；未验证 Observe、分块或 DTLS 时不承诺。使用同一个请求标识不能代替业务幂等。

本包不提供已验证的独立公共 KCP 示例。中继/内部流类型不代表独立公共 KCP 包，不编造 KcpClient 或安装命令。用户已有外部 KCP 实现时根据其边界接入，不擅自更换技术。

## 宿主

Generic Host 使用实际包提供的注册入口和生命周期；ASP.NET Core 使用该宿主的容器、日志及连接集成。开源引用 Hosting/AspNetCore 包，统一 Pro 用 TSP_HOSTING/TSP_ASPNETCORE，后者核实现代框架限制及 AspNetCore.App 引用。

