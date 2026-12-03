# Pro 管道与传输

完整 Pipeline 内存回显与新增 Unix Domain Socket 回显均在 [内置工程](examples.md)。配置由协议宿主直接属性和构造参数完成，没有 SetupAsync。

| 连接器 / 监听器 | 模块、适用边界 |
| --- | --- |
| TcpTransportConnector / TcpTransportListener | 默认包含；TCP/TLS；监听器可接收 IPEndPoint，端口 0 交系统分配 |
| UdpTransportConnector / UdpTransportListener | 默认包含；数据报；管道每段保留数据报边界，不能当可靠有序流 |
| MemoryTransportListener.CreateConnector() | 默认包含；同进程双端闭环 |
| SharedMemoryTransportConnector / SharedMemoryTransportListener | 默认包含；本机进程间共享内存，名称和系统能力需匹配 |
| UnixSocketTransportConnector / UnixSocketTransportListener | 新增，默认包含；可靠有序本机流，操作系统与运行时需支持 |
| NamedPipeTransportConnector / NamedPipeTransportListener | TSP_NAMEDPIPE；同一个管道名 |
| SerialPortTransportConnector / SerialPortTransportListener | TSP_SERIALPORTS；现代框架补 System.IO.Ports，端口参数匹配设备 |

协议已有通用宿主时，直接把匹配的连接器/监听器交给它；例如 HTTP/MCP 需要可靠有序流，Modbus 另外选择 Mbap/Rtu。不要为替换传输自行重新实现握手或请求等待。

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

PipelineEventClient/Server 的 Received 回调适合业务事件；不要在事件回调之外再读同一条输入。回显示例会分段写回并等待 FlushAsync，未假定一次读取等于一帧。自定义 IoT/PLC 报文采用 BytesPool 泛型编解码及 WaitPool；管道本身不替代协议分帧。

TLS 配置证书、主机名、信任链和需要的 ALPN，不使用无条件通过校验。连接器由创建者管理，协议客户端拥有每次建立的连接；先取消业务并等待退出，再释放持有的连接/监听器。
