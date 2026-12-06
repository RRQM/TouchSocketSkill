# 5.0 API 迁移规则

## 版本、框架与编译工具

先识别目标版本，再选迁移规则。优先读取实际安装包的 Readme、nuspec、build/targets、生成器诊断与编译引用；迁移片段内置在下文，按用户项目实际编译结果验证。

| 核实项 | 迁移时的决策 |
| --- | --- |
| 目标包版本 | 沿用用户指定版本或项目可核实目标；不自动固定到本技能的验证基线 |
| 运行框架 | 查看实际包资产和模块约束，不沿用 4.3 的 net45 支持列表 |
| Pro 编译器 | 统一源码包需要支持 C# 14 的编译工具；低运行框架不代表可用旧编译器 |
| Pro 模块平台 | 当前统一包支持 Framework 4.6.2+、Standard 2.0/2.1、.NET 6+；ASP.NET Core/PixStream 要求 .NET 8+，按目标包重核 |
| 安装方式 | 支持的旧式 Framework 项目仍用 PackageReference；不把源码包当作旧 lib DLL 或 packages.config 安装包 |
| 报告结论 | `.270` 的 Debug 编译/运行结果不证明 `.286` 的 Release、授权或 AOT 发布通过 |

## 包迁移与类型归属

先从目标包的 `.nuspec`、build 文件、Readme 和编译产物确认分发方式。统一源码版 Pro 的旧 `TouchSocketPro.*` 包名不再与原程序集一一对应。

| 旧引用或用法 | 统一源码版迁移规则 |
| --- | --- |
| `TouchSocketPro.Dmtp`、`.Modbus`、`.Ssh`、`.AspNetCore`、`.PlcBridges`、`.Dmtp.PixStream` 等分包 | 每项目合并为一个 `TouchSocketPro` 引用，按功能设置 `TSP_*` |
| 同一 Pro 项目中的 `TouchSocket.Core` / `TouchSocket` / 其他开源运行时包 | 移除重复实现的 DLL 包引用，由 Pro 生成所需模块；保留其他项目需要的纯开源依赖 |
| `TouchSocket.Core.DependencyInjection` | 在已合并 DI 的版本移除旧包引用，保留 Core/TouchSocket；调用改为微软 DI |
| 已有中央包管理 | 保持中央管理，不在每个 csproj 添加 Version；检查 `VersionOverride` 及嵌套 props 是否仍覆盖目标值 |
| 开启的 `<Reference>` / `HintPath` | 核实并移除/迁移过期 DLL 引用；注释不算有效引用，条件项按实际目标评估 |

通信类型由一个共享项目持有，例如：

```text
Application → Contracts → Communication → TouchSocketPro
```

所有需要互相传递 `TouchSocketConfig`、客户端、RPC 契约等通信类型的分支，引用同一 Communication 项目。名称相同但程序集不同的类型不是同一类型。多个独立 owner 不是换个别名就能兼容。

通信 owner：

```xml
<PropertyGroup>
  <LangVersion>14.0</LangVersion>
  <DefineConstants>$(DefineConstants);TSP_DMTP</DefineConstants>
</PropertyGroup>
<ItemGroup>
  <!-- Version 在中央包管理中指定；非中央管理项目在此填写实际目标版本。 -->
  <PackageReference Include="TouchSocketPro"
                    PrivateAssets="analyzers;build;buildTransitive;contentFiles" />
</ItemGroup>
```

下游通常只需 ProjectReference。若还需要生成用户自己的 RPC 代理、插件等声明，再直接引用 Pro 并设置：

```xml
<PropertyGroup>
  <DefineConstants>$(DefineConstants);TSP_DISABLED</DefineConstants>
</PropertyGroup>
```

`TSP_DISABLED` 停止生成通信实现，仍保留用户代码生成。不要在所有项目直接引用包并全部生成实现。不要把 owner 的 `PrivateAssets` 默认设为 `all`，否则供下游使用的运行时依赖可能无法传递；最终应用的显式设置按发布需要保留。

### 模块与外部依赖

Core、TCP、UDP、SSL 默认包含。不要为了省事给所有项目启用 `TSP_ALL`。按原项目真正使用的功能选择，使用本技能内置的模块与依赖表。

| 功能 | 编译符号 | 常见额外依赖 |
| --- | --- | --- |
| DMTP、RPC、文件传输及 Pro 扩展 | `TSP_DMTP` | 老 Framework/Standard 的 DispatchProxy 按包说明补齐 |
| HTTP / RPC / JsonRpc / XmlRpc | `TSP_HTTP` / `TSP_RPC` / `TSP_JSONRPC` / `TSP_XMLRPC` | 核实目标模块的传递依赖 |
| WebApi / Swagger | `TSP_WEBAPI` / `TSP_WEBAPI_SWAGGER` | 源码包自带 Swagger 资源，仍需验证资源可用 |
| Modbus / PLC bridge / 串口 | `TSP_MODBUS` / `TSP_PLCBRIDGES` / `TSP_SERIALPORTS` | 现代 .NET 按模块补 `System.IO.Ports`；Framework 使用系统类型 |
| SSH / SFTP | `TSP_SSH` | `Microsoft.Bcl.Cryptography`、`BouncyCastle.Cryptography` |
| PixStream | `TSP_DMTP_PIXSTREAM` | `SkiaSharp` 和运行平台所需 native assets |
| ASP.NET Core | `TSP_ASPNETCORE` | `FrameworkReference`：`Microsoft.AspNetCore.App` |
| Hosting | `TSP_HOSTING` | `Microsoft.Extensions.Hosting.Abstractions` 或已有宿主依赖 |
| RPC 限流 | `TSP_RPC_RATELIMITING` | `System.Threading.RateLimiting` |
| MCP | `TSP_MCP` | `Microsoft.Extensions.AI.Abstractions`，按版本核实 |

`TSP_DMTP` 自动启用它依赖的 HTTP、NamedPipe、RPC 等模块，但不代表 MQTT、Modbus、串口全开。ASP.NET Core、PixStream 的平台限制要从目标包确认，`.270` 要求 .NET 8+。功能符号放在项目/props 的 `DefineConstants` 中，不能用某个 `.cs` 文件内的 `#define` 代替。

## 日志迁移

使用 `Microsoft.Extensions.Logging`；不要替换第三方自身的 `log4net.ILog` 或 `log4net.ILog.Info(...)`。

| 旧 API | 新 API / 处理 |
| --- | --- |
| TouchSocket `ILog` | `ILogger` 或 `ILogger<TCategory>` |
| `.Info(...)` / `.Warning(...)` | `.LogInformation(...)` / `.LogWarning(...)` |
| `.Error(message)` | `.LogError(message)`；有异常对象时优先保留异常 |
| `.Exception(ex)` | `.LogError(ex, "有意义的操作失败说明")` |
| `.Error(source, message)` | 不能直接变成 `.LogError(source, message)`；核实 source 语义，使用分类、Scope/结构化字段，有 ex 时 `.LogError(ex, ...)` |
| `ConsoleLogger.Default` | 用 `EasyLoggerProvider` 创建分类 ILogger，或使用 DI/宿主注入的 ILogger |
| `LoggerGroup` | 多个 `ILoggerProvider`；宿主下用 `AddLogging` 注册，独立使用可注册 Core 支持的提供器 |
| `FileLogger` | `FileLoggerProvider(new FileLoggerOptions { ... })`，正确释放以排空写入 |
| `FileLogger.MaxSize` | `FileLoggerOptions.FileSizeLimitBytes` |
| `CreateLogFolder` 回调 | 重新设计目录/级别路由；`DirectoryPath` 不是相同语义的逐条回调 |
| `LoggerBase` / 自定义旧 Log 方法 | 实现 `ILogger` / `ILoggerProvider`，处理 `IsEnabled`、formatter、exception 和 Scope |

`.270` 已验证的最小配置：

```csharp
using Microsoft.Extensions.Logging;
using TouchSocket.Core;

var config = new TouchSocketConfig()
    .ConfigureContainer(services => services.AddConsoleLogger());
// 完成 SetupAsync 后：
// service.Logger.LogInformation("Connected {Peer}", peer);
```

独立 logger 的 provider 由调用者释放，不能每条消息都新建 provider。依赖注入注册的 provider 交给容器释放，不能由适配器再次释放。异常对象、分类和结构化参数不应在迁移时丢失。

已有宿主时继续使用宿主设施；需标准过滤、配置或官方 provider 时才显式依赖完整 `Microsoft.Extensions.Logging` 及相关扩展：

```csharp
services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
services.AddConsoleLogger(); // 继续使用宿主工厂与过滤
```

早期 beta 的 AddConsoleLogger 可能只注册 provider 而不连接工厂，导致静默无输出。核实版本；只改消费代码时可显式 AddLogging，授权改产品实现时可参考 `.270` 的适配：没有 ILoggerFactory 时连接已注册 provider，存在工厂时优先交给宿主，不注册会抢占宿主 AddLogging 的空工厂。保持 Core 仅依赖日志抽象，不将完整日志框架强加给所有消费项目。

## 依赖注入迁移

| 旧 API | 微软 DI |
| --- | --- |
| `Container` / `AspNetCoreContainer` | `ServiceCollection` 注册，`BuildServiceProvider()` 后解析 |
| `IRegistrator` / `IResolver` | `IServiceCollection` / `IServiceProvider` |
| `RegisterSingleton/Scoped/Transient` | `AddSingleton/Scoped/Transient`；保留原生命周期与工厂语义 |
| `Resolve<T>()` | `GetRequiredService<T>()`，确实允许不存在时才用 GetService |
| `Resolve<T>(key)` | `GetRequiredKeyedService<T>(key)`，对应 AddKeyed* 注册 |
| `ResolveWithoutRoot<T>()` | 核实是否为未注册类型的创建，使用 `ActivatorUtilities.CreateInstance<T>(provider)` |
| `CreateScopedResolver()` / `scope.Resolver` | `CreateScope()` / `scope.ServiceProvider` |
| 对象 `.Resolver` | 目标对象 `.ServiceProvider`，按真实类型确认 |
| `UseAspNetCoreContainer(services)` | `TouchSocketConfig.SetServiceCollection(services)` |
| `SetResolver(provider)` | `SetServiceProvider(provider)` |
| `services.ConfigureContainer(...)` 的旧宿主桥接 | 直接在宿主 services 上注册；TouchSocketConfig.ConfigureContainer 仍可用于配置服务集合 |
| `[DependencyInject]` | 使用 ActivatorUtilities 创建的类型可用 `[ActivatorUtilitiesConstructor]`；标准 DI 自己的构造选择仍须验证 |

不要把可变容器的“注册后立即解析”逐行替换。先完成注册，再构建 provider：

```csharp
var services = new ServiceCollection();
services.AddScoped<MyService>();
using var provider = services.BuildServiceProvider(validateScopes: true);
using var scope = provider.CreateScope();
var service = scope.ServiceProvider.GetRequiredService<MyService>();
```

`SetServiceCollection` 由 TouchSocket 构建并管理内部 provider/作用域；`SetServiceProvider` 使用调用者提供的 provider，调用者负责其生命周期。核实目标版本实现，避免提前释放或泄漏。不要每次解析都 BuildServiceProvider，也不要从 root 强行获取有作用域语义的服务。

## 接收器与请求响应

删除旧接收器的版本不再提供通用会话的 `CreateReceiver`、`ClearReceiver`、`IReceiverClient`、`IReceiverResult` 与旧 `CreateWaitingClient` 流程。先区分业务目标，再选择替代方式：

| 旧使用目的 | 5.0 迁移方向 |
| --- | --- |
| 持续接收、推送、解析业务帧 | `Received` 或对应接收插件，配合适配器处理分包/粘包 |
| TCP 客户端发请求等响应 | `WaitingTcpClient.SendThenResponseAsync` |
| TCP 服务器主动请求某会话 | `WaitingTcpService` / `WaitingTcpSessionClient` |
| 命名管道请求响应 | `WaitingNamedPipeClient` / `WaitingNamedPipeService` / `WaitingNamedPipeSessionClient` |
| 串口请求响应 | `WaitingSerialPortClient` |
| UDP 请求响应 | 对应 `WaitingUdpSession`，按目标版本配置远程端点与筛选 |
| WebSocket / DMTP Channel / Stream 的读取 | 保留各自协议的读取能力，核实专用接口，不能因名称相同而一并删除 |

`SendThenResponseAsync` 返回的 `ResponsedData` 通过 `using` 释放；返回的 Memory 不可越过响应有效期长期持有，需保留时复制。设置超时或取消，分别处理 `TimeoutException`、`OperationCanceledException` 和连接结束。不要把等待接口错误迁移到普通客户端上，再通过强转掩盖类型不匹配。

当前 `.286` 源码中每客户端串行处理并发等待；过滤匹配的消息作为响应返回，不再进入常规接收，不匹配的消息继续进入事件/插件。过滤器抛异常会使等待失败，数据仍走正常接收路径。不能沿用旧“筛选返回 false 也吞掉消息”的描述，也不要手动重新触发插件造成双重处理。UDP 地址过滤及默认超时从目标接口/扩展确认，不把某个示例的值写成所有重载的默认值。

不要在同一连接的接收链中等待必须由该接收链处理的下一条响应；需要时在回调外调度业务请求，并管理取消、异常和通信对象生命周期。验证匹配/不匹配消息、超时、取消、断开和并发请求顺序。

## 字节读写与包接口

当前 `IPackage` / `PackageBase` 的打包约束为 `TWriter : IBytesWriter`，解包约束为 `TReader : IBytesReader`；`ISerializationSelector` 同样区分读取器与写入器。泛型实现应通过 ref 扩展读写，不能继续假定对象具有完整 `IByteBlock` 能力或复制值类型 writer：

```csharp
public override void Package<TWriter>(ref TWriter writer)
{
    WriterExtension.WriteValue(ref writer, this.Id);
    WriterExtension.WriteString(ref writer, this.Name);
}

public override void Unpackage<TReader>(ref TReader reader)
{
    this.Id = ReaderExtension.ReadValue<TReader, int>(ref reader);
    this.Name = ReaderExtension.ReadString(ref reader);
}
```

上例为 `PackageBase` 派生类成员，假定 `Id` 为 int、`Name` 为 string，约束由 override 继承。直接实现接口时需显式写出约束。具体引用类型可能另有实例扩展，不能仅凭实例调用能编译就推断泛型/值类型写入正确。

继承包先处理基类字段，保持两端字段顺序、长度、空值与字节序一致。按目标版本重生成源码，不手工修 obj；验证连续字段读完、null、扩容与实际序列化往返。此变化不意味着把全部 `ByteBlock` 使用替换成 `byte[]`。

## 生成源码与宿主名称冲突

源码注入受消费项目的 global using 影响。定位诊断是否在本项目的 `obj/.../TouchSocketPro/...g.cs`，检查消费项目声明、生成输出及实际包诊断；不要求取得框架原始文件或生成器仓库。

- WinForms Timer 对比 `System.Threading.Timer`：在生成文件内明确使用线程 Timer。
- ASP.NET Core HttpContext/HttpRequest/HttpResponse 对比 TouchSocket HTTP 类型：按实际模块限定，不给所有模块一律指向同一命名空间。
- `ResultCode` 等应用自身名称冲突：在相应应用文件设置明确别名，保留已经存在的正确用户别名。
- 不编辑 obj；不把框架类型重命名；不批量屏蔽 CS0104、CS0433、TSP0002。
- 增加带冲突 global using 的真实消费编译测试。多项目测试同时覆盖共享类型身份与用户 RPC 代理生成。

## PixStream 与图像

目标版本不再使用 ImageSharp 时，不通过重新加 SixLabors 包掩盖 API 迁移：

```csharp
provider.UpdateFrame(pixels, width, height, stride);
// pixels: ReadOnlyMemory<byte>，BGR24；stride=0 表示 width * 3 紧密排列。
```

DXGI BGRA32 转 BGR24 时保留 B/G/R、跳过 alpha，逐行尊重 RowPitch。GDI 24bpp DIB 的行有四字节对齐，不可按 width*3 直接跨行读取。回调复用的采集缓冲区只在回调期间有效，异步保存需要明确所有权；UpdateFrame 在 `.270` 会复制像素到自己的缓冲区。SkiaSharp native assets 需验证发布平台，而非只看编译是否通过。

## 通用传输的直接属性配置

以下是 `5.0.0-beta.349` 样板使用的 API，不能套用到缺少这些成员的早期 beta。它只改变通用监听器和连接器的配置入口，普通 TcpClient、UdpSession、SerialPortClient 仍使用其既有 SetupAsync 流程。

| 旧配置形状 | 当前通用入口 |
| --- | --- |
| KcpTransportOption / UdpTransportOption、Option / UdpOption | 直接设置监听器或连接器的 Conv、Mtu、ReceiveQueueCapacity 等实际属性，不新建替代包装类 |
| TcpTransportListener(address, sslOption, handshakeTimeout) | 构造只保留 address；ServiceSslOption、HandshakeTimeout 作为属性 |
| MemoryTransportListener(pipeOptions) | 无参构造；PipeOptions 属性 |
| SerialPortTransportConnector/Listener(serialOption) | 无参构造；PortName、BaudRate、Parity、StopBits、缓冲区等直接属性 |
| WebSocketTransportConnector(address, configure) | 构造只保留 address；ConfigureOptions 回调属性 |
| HttpUpgradeTransportConnector(address, protocol, method) | 保留 address、protocol；Method 属性默认 GET，DMTP 设为 DMTP |
| ASP.NET Core 监听器构造参数 pendingCapacity | 无参构造；PendingCapacity 属性，默认 128 |

TCP、UDP、KCP 监听器均在首次 StartAsync 校验、采集属性并绑定，端口 0 的结果在启动后读取 LocalEndPoint。运行后修改属性不改变当前监听器或连接；重启创建新监听器，连接器重连时才采集新值。

KCP 通用承载是可靠有序字节流。ConnectAsync 只表示本地就绪，客户端必须先发应用首包，服务端才能 Accept；双方 Conv 相同。CompleteSendAsync 等待已提交数据得到确认且不关闭输入；CloseAsync / Abort 不给远端发送 TCP 式 EOF。迁移消息边界或响应结束条件时保留长度/协议标记，不能只替换类型名。

## HTTP 会话与传输能力

`.270` 的 `IHttpSession` / `IHttpSessionClient` 表达 HTTP 会话，不保证 TCP。`IP`、`Port`、`RemoteEndPoint` 属于 `ITcpSession` 能力，不应把所有 HTTP 会话强转为 TCP。

```csharp
if (callContext.Caller is ITcpSession tcpSession)
{
    logger.LogInformation("Peer {IP}:{Port}", tcpSession.IP, tcpSession.Port);
}
```

需要同时保留 HTTP 会话信息时，分别检查 `IHttpSessionClient` 与 `ITcpSession`。通用诊断可用 `(session as ITcpSession)?.IP` / `?.Port`；非 TCP 时明确缺失，不伪造端口 0。用于鉴权、路由等业务决策时要定义非 TCP 分支，不能仅靠展示字符串兜底。不要为补回两个属性而降低 HTTP 抽象层级。

端到端验证必须确认会话分支真实执行。此次 `.270` HTTP JsonRpc 请求返回成功，但 `Caller` 未进入任何会话分支；检查当前产品源码发现 `HttpJsonRpcCallContext` 构造器误用 `base(cancellationToken, cancellationToken)`。这是独立的产品缺陷线索，不能通过强转或伪造地址掩盖，也不能据此否定 `ITcpSession` 的属性迁移。WebSocket JsonRpc 同一方法已验证能获取实际 TCP 端点。

## DMTP Channel

`.270` 不再提供 `HoldOnAsync` / `ChannelStatus.HoldOn`。不要机械替换为 `CompleteAsync` 或 `CancelAsync`：二者会终止传输。

- 同一通道多阶段传输：在应用协议中编码数据消息和阶段结束消息，保留通道，最后调用 `CompleteAsync`。本次示例以 Metadata 标识 staged 模式，消息首字节 0 表示数据，单字节 1 表示阶段结束；这是示例自定义协议，需要两端共同迁移。
- 阶段需要独立生命周期时，可按业务选择每阶段新建通道；不是 HoldOn 的同义 API。
- `ReadAsync` 后先判断终止状态，再处理数据；`.270` 正常数据时为 `ChannelStatus.Default`，完成时为 `Completed`。空内存本身不能承担阶段结束语义。
- 读取内存按目标接口的所有权规则使用，不能未经复制就跨后续读取长期保存。写入、读取、完成和取消均设置适当超时/清理。

验证接收端实际字节数、阶段数和最终状态。阶段结束消息不得计入业务数据；不要只验证发送端没有抛异常。

## MemoryPack 自定义序列化

当 `ISerializationSelector` 改为通过 `ref TWriter : IBytesWriter` 写入时，不能再依赖旧 ByteBlock 的写入行为。以下写法在 MemoryPack 1.21.4 与 `.270` 上用于非 null 负载：

```csharp
var anchor = new WriterAnchor<TWriter>(ref writer, 4);
using var state = MemoryPackWriterOptionalStatePool.Rent(MemoryPackSerializerOptions.Default);
var packWriter = new MemoryPackWriter<TWriter>(ref writer, state);
MemoryPackSerializer.Serialize(parameter.GetType(), ref packWriter, parameter);
packWriter.Flush();
var prefix = anchor.Rewind(ref writer, out var length);
prefix.WriteValue(length);
```

状态不能传 null；必须先 `Flush()`，再回填实际长度。缓冲区可能扩容，不保存扩容前的 Span 作为长度位置。读取时按长度取完整负载，再用声明的 `parameterType` 反序列化。

`parameter` 为 null 时无法从对象得到声明类型，不能以 `typeof(object)` 兜底：默认 MemoryPack provider 未注册 System.Object。本次示例选择长度前缀 -1 表示 null，读端先识别 -1，其他长度继续读取负载；所有对应实现都要同步。该标记是自定义帧约定，部署时需评估与旧客户端的兼容性，不是 MemoryPack 标准格式。

继承 `DefaultSerializationSelector` 时，自定义类型分支处理完立即 return，其余类型才调用 base。否则一个参数会被写入两遍。验证实际 RPC 往返，以及小缓冲区触发增长、大对象、连续参数、null 和默认类型回退；消费代码能够编译不足以证明帧边界正确。

## 授权版本差异

先核实目标包的 Readme、build 配置、自动生成模板和生成器诊断，再修改授权接入。2026-12-02 已核对的版本状态如下；它们不是对所有 beta 的统一承诺：

| 证据 | 可得结论 |
| --- | --- |
| `.270` 消费报告 | 有当次 Debug 运行结果；不覆盖后续签名格式和调试器规则 |
| 较早 `.275` 源码核对 | 曾采用 TSP2 签名方案；不能作为当前许可证格式的模板 |
| `.286` 当前源码 Readme | 无前缀、全大写 Base32 签名许可证；拒绝旧 DES、明文、`TSP2.` 与 `TSP2-` 格式 |

当前源码中，首次正常构建会生成并自动导入 `TouchSocketPro.props`，之后不覆盖已有文件。`TouchSocketProLicense` 为许可证值；个人许可证通过 `TouchSocketProApplicationNames` 配置最终入口程序集简单名称，以分号分隔、区分大小写、不带 .dll/.exe、路径或通配符，数量受签名上限限制；企业许可证不要求名称列表。通信基础库固化运行期授权，下游 `TSP_DISABLED` 不能扩大它的许可范围。

当前非 DEBUG 构建的无效/缺失许可证报告 `TSP0006`，个人应用范围错误报告 `TSP0007`；有效许可证摘要诊断 `TSP0008` 不含密钥全文。Debug 允许暂缺有效配置，但生成器通过 `TSP0009` 提醒，只有**目标产物定义 DEBUG 且运行时 Debugger.IsAttached** 才豁免运行检查；直接启动 Debug 程序仍需授权，Release 即使附加调试器也不豁免。

运行时不再通过 `Enterprise.LicenceKey` 替换许可证，也不能靠 `Enterprise.ForTest()` 激活未授权功能。不要生成或转换许可证、输出密钥、提交真实密钥、复制仓库受限测试许可证给用户，或给 Release 追加 DEBUG。旧格式需要由授权方针对目标版本重新签发。

多层项目以最终入口程序集判断应用范围；不能用通信 DLL 名称或 dotnet/w3wp 进程名冒充入口。IIS/原生宿主等无法识别入口的场景按实际包说明处理并记录限制，不伪造入口。

没有所需授权时保留对应编译/运行阻塞，并继续独立可执行的工作。报告实际配置与是否附加调试器，不能以 Debug 编译或调试器下运行代替正式发布验证。上述细节仅代表源码核对，安装其他版本仍须重新核实。
