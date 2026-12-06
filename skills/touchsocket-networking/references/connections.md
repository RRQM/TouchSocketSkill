# 连接与入口

| 场景 | 普通入口与配置 | 统一 Pro 的连接入口 |
| --- | --- | --- |
| TCP 客户端/多会话服务 | TcpClient、TcpService；SetRemoteIPHost / SetListenIPHosts | TcpTransportConnector / TcpTransportListener |
| TLS | 普通 TCP 的 SSL 选项 | 监听器 ServiceSslOption / HandshakeTimeout 属性；连接器 ClientSslOption |
| UDP | UdpSession；本地绑定、远端或发送目标 | UdpTransportConnector / UdpTransportListener |
| KCP | 既有配置型入口按实际包核实 | KcpTransportConnector / KcpTransportListener，默认包含，直接属性样板基线 .349 |
| 串口 | SerialPortClient；端口、波特率、校验、停止位 | SerialPortTransportConnector / SerialPortTransportListener |
| 命名管道 | NamedPipeClient / NamedPipeService | NamedPipeTransportConnector / NamedPipeTransportListener |
| 手工管道读取或异步委托 | 按需求选择，避免多套接收循环 | PipelineClient / PipelineEventClient、PipelineServer / PipelineEventServer |
| 进程内或本机跨进程 | 按边界选择 | MemoryTransportListener.CreateConnector、SharedMemoryTransportConnector/Listener |

普通入口先 SetupAsync(TouchSocketConfig)，客户端 ConnectAsync，服务端 StartAsync；重用已有进程时不重复绑定端口。服务端业务对象属于具体会话，不能用全局“最后一个客户端”发送回包。

Pro 的 Pipeline 和通用协议宿主由构造参数接收连接器或监听器，按直接属性配置；PipelineServer 是抽象基类，简单事件服务选择 PipelineEventServer。TransportConnection 本身是抽象契约，不直接 new，也不调用 SetupAsync。

通用传输的可选值直接作为属性，不创建 KcpTransportOption / UdpTransportOption 或额外包装对象。TCP、UDP、KCP 在首次 StartAsync 校验、采集属性并绑定端口 0，实际端口在启动后读取 LocalEndPoint；连接器每次 ConnectAsync 采集本次配置。完整属性表与差异见 [Pro 传输](pro-transports.md)。

连接器负责建立连接并返回 TransportConnection，监听器 StartAsync 后 AcceptAsync。手动取得连接时调用方负责清理；交给协议宿主时遵循宿主/会话拥有权，不再另起读取循环。取消监听和释放已交付连接是不同操作，按实现核实。

协议依赖可靠有序字节流时不能任意改成 UDP。直接写 PipeWriter 前检查 SupportsDirectWrite；WebSocket 承载不能假设支持直接输出，应使用对应 SendAsync 路径。不能根据“都实现连接接口”推断所有协议支持所有承载。

TLS 先核对证书、主机名、客户端/服务端角色和信任链。演示自签名证书时仅信任明确的测试证书，不把无条件返回 true 的校验放进业务代码。

## CoAP 与 KCP

CoAP 开源包为 TouchSocket.CoAP，Pro 为 TSP_COAP，实际类型 CoAPClient/CoAPServer。按目标实现核对 CON/NON、确认、Token、选项、重传和超时；未验证 Observe、分块或 DTLS 时不承诺。使用同一个请求标识不能代替业务幂等。

Pro 的 KcpTransportConnector / KcpTransportListener 是公开通用承载，内置独立样板固定 .349，默认网络模块即可使用，不安装独立 KCP 包。它提供可靠有序字节流，双方 Conv 一致，连接器只保证本地就绪；客户端先发首包，监听器才能接受会话。CompleteSendAsync 等待已提交输出的 KCP 确认，输入继续可用；CloseAsync 不向远端提供 TCP 式 EOF。长期空闲时按应用协议配置心跳与 IdleTimeout。

既有 KcpClient / KcpService 属于配置型入口，使用方式与上述通用承载不同；按用户实际包选择，不混用生命周期。用户已有外部 KCP 实现时根据其边界接入，不擅自更换技术。

## 宿主

Generic Host 使用实际包提供的注册入口和生命周期；ASP.NET Core 使用该宿主的容器、日志及连接集成。开源引用 Hosting/AspNetCore 包，统一 Pro 用 TSP_HOSTING/TSP_ASPNETCORE，后者核实现代框架限制及 AspNetCore.App 引用。

