# Pro 管道与传输

完整 Pipeline、UDP、KCP 与 Unix Domain Socket 回显均在 [内置工程](examples.md)。直接属性与 KCP 样板基线为 `5.0.0-beta.349`，已有业务按实际解析版本调整。通用传输和协议宿主没有 SetupAsync。

| 连接器 / 监听器 | 模块、适用边界 |
| --- | --- |
| TcpTransportConnector / TcpTransportListener | 默认包含；TCP/TLS；监听器可接收 IPEndPoint，端口 0 交系统分配 |
| UdpTransportConnector / UdpTransportListener | 默认包含；数据报；管道每段保留数据报边界，不能当可靠有序流 |
| KcpTransportConnector / KcpTransportListener | 默认包含；可靠有序字节流；双方 Conv 相同，客户端先发首包 |
| MemoryTransportListener.CreateConnector() | 默认包含；同进程双端闭环 |
| SharedMemoryTransportConnector / SharedMemoryTransportListener | 默认包含；本机进程间共享内存，名称和系统能力需匹配 |
| UnixSocketTransportConnector / UnixSocketTransportListener | 新增，默认包含；可靠有序本机流，操作系统与运行时需支持 |
| NamedPipeTransportConnector / NamedPipeTransportListener | TSP_NAMEDPIPE；同一个管道名 |
| SerialPortTransportConnector / SerialPortTransportListener | TSP_SERIALPORTS；现代框架补 System.IO.Ports，端口参数匹配设备 |

协议已有通用宿主时，直接把匹配的连接器/监听器交给它；例如 HTTP/MCP 需要可靠有序流，Modbus 另外选择 Mbap/Rtu。不要为替换传输自行重新实现握手或请求等待。

## 直接属性与版本迁移

必需地址、名称和依赖保留在构造函数。非必需配置已有默认值，直接作为属性设置；不要要求用户创建 KcpTransportOption、UdpTransportOption、嵌套 UdpOption 或自定义包装类。已有 PipeOptions 与 TLS 证书对象保持框架类型。

| 入口 | 启动或连接前设置的属性 |
| --- | --- |
| TCP 监听器 | ServiceSslOption、HandshakeTimeout（默认 10 秒）；TLS 地址在启动前须提供证书配置 |
| UDP 监听器 | ReceiveQueueCapacity=32、MaxConnections=1024、IdleTimeout=1 分钟 |
| UDP 连接器 | BindIPHost、ReceiveQueueCapacity=32；没有监听器的连接数与清理配置 |
| KCP 双端 | Conv=1、Mtu=1200、NoDelay=true、Interval=10、FastResend=2、NoCongestionControl=false、SendWindow=128、ReceiveWindow=128、MaxPendingSegments=256、ReceiveQueueCapacity=256、IdleTimeout=1 分钟 |
| KCP 监听器 / 连接器专有 | 监听器 MaxConnections=1024；连接器 BindIPHost |
| 内存监听器 | PipeOptions=PipeOptions.Default，首次启动采集 |
| 串口双端 | 无参构造；直接设置 PortName=COM1、BaudRate=9600、DataBits=8、Parity=None、StopBits=One、Handshake=None、ReadBufferSize=4096、WriteBufferSize=2048、DtrEnable/RtsEnable/StreamAsync=false |
| WebSocket 连接器 | ConfigureOptions 回调、KeepAliveInterval、Proxy、ClientSslOption；构造只接收地址 |
| HTTP Upgrade 连接器 | 构造接收地址和 protocol；Method 属性默认 GET，DMTP 使用 Method="DMTP" |
| ASP.NET Core 监听器 | 无参构造；PendingCapacity=128，首次启动采集；WebSocket 的 SubProtocol 默认 null，可按对端约定配置 |

TCP、UDP、KCP 在首次 StartAsync 时校验配置并绑定；端口 0 的实际结果必须在启动后读取 LocalEndPoint。连接器每次 ConnectAsync 采集本次配置，修改属性不改变已建立连接。停止后创建新监听器；不靠再次 StartAsync 热更新配置。

## KCP 的首包、排空与关闭

```csharp
var listener = new KcpTransportListener(new IPEndPoint(IPAddress.Loopback, 0))
{
    Conv = 42,
    Mtu = 1200,
    MaxPendingSegments = 64
};
// 交给协议服务端启动，再从 listener.LocalEndPoint 取得实际端口。
var connector = new KcpTransportConnector(remoteIPHost) { Conv = 42, Mtu = 1200 };
```

KCP 的 ConnectAsync 返回表示本地 UDP/KCP 已就绪，不能据此判断对端在线或认证成功。客户端先发送应用首包，服务端 AcceptAsync 才能交付连接；不要先等待 Accept 再启动第一次发送。Conv 是会话标识，不代替上层认证。

KCP 是流，不能依赖发送边界、每段长度或一次 ReadAsync 得到完整业务消息。业务分帧统一走 `CustomDataHandlingAdapter` + `TryParseRequest`（见数据处理适配器），不在回调里手写长度判断与拼接缓存；`AdvanceTo` 之前完成消费，大数据双向流程同时推进发送与接收，避免背压互相阻塞。

CompleteSendAsync 停止新输出并等待已提交数据被确认，返回后仍可接收响应，不等待对端关闭。CloseAsync / Abort 终止本地连接，远端通过空闲或死链检测回收，不发送 TCP 式 FIN。用长度或协议标记确定响应完整；长期空闲时按应用协议配置心跳与 IdleTimeout。停止 KCP 监听器会关闭共享 UDP Socket 及其管理的连接。

UDP 则不提供可靠性或顺序：每个段是一份数据报，空段也是数据报，一次 FlushAsync 发送一份；回显逐段刷新，不能把一批合并发送。直接设置资源属性不会改变 UDP 的交付语义。

## 端点与 UnixSocket

以下声明可放进实际组件启动代码，使用 TouchSocket.Sockets、System.Net、System.Net.Sockets 命名空间：

```csharp
using var tcp = new TcpTransportListener(new IPEndPoint(IPAddress.Loopback, 0));
await tcp.StartAsync(cancellationToken);
var endpoint = (IPEndPoint)tcp.LocalEndPoint;
var connector = new TcpTransportConnector(endpoint.ToString());
// 将 connector 交给 PipelineClient/DmtpClient/HttpTransportClient 等匹配宿主。
```

UnixSocket 的 EndPoint 构造要求 AddressFamily.Unix；现代 .NET 还可直接传路径。父目录事先存在，监听时不会覆盖已有文件/套接字。Linux 抽象地址以空字符开头；不要将其当磁盘路径清理。停止监听不会自动关闭已经交付给调用者的连接；使用协议宿主时由宿主清理会话。

## 管道消费与释放

PipelineClient 手动读 Input 时，每次 ReadAsync 后按实际消费位置 AdvanceTo；ReadOnlySequence 只在该次读取有效，不能 AdvanceTo 后保存其中内存。ReadLocker/WriteLocker 用于与其他管道操作协调；同一输入只保留一个消费者。

自定义协议只在 `PipelineServer/Client`（新包更名为 `PipelineTransportServer/Client`）上分帧：读取循环复用 `PooledBytesReader`，用适配器 `TryParseRequest(ref reader, out packet)` 逐帧取出，再 `AdvanceTo(Buffer.GetPosition(reader.BytesRead), Buffer.End)` 保留未消费半帧；不要在 `Received` 回调或框架接收循环旁另起解码。`PipelineEventServer/Client` 的回调返回后按 End 推进，未消费的半帧直接丢失，只适合整包业务事件与回显。自定义 IoT/PLC 报文采用 BytesPool 泛型编解码及 WaitPool；管道本身不替代协议分帧。

TLS 配置证书、主机名、信任链和需要的 ALPN，不使用无条件通过校验。连接器由创建者管理，协议客户端拥有每次建立的连接；先取消业务并等待退出，再释放持有的连接/监听器。
