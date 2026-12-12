# 5.0 API 迁移规则

## 按现象定位

| 现象 | 先读 |
| --- | --- |
| `NU1102` 找不到 `TouchSocketPro.*`、`TouchSocket.Core.DependencyInjection` | [包迁移与类型归属](#包迁移与类型归属) |
| `TSP0002`，随后大量 `CS0111`/`CS0579`/`CS0102` 重定义 | [包迁移与类型归属](#包迁移与类型归属) |
| `CS0246` 找不到 `Feature`、`XxlFeature` 一类模块类型 | [模块与外部依赖](#模块与外部依赖) |
| `CS0103` 找不到 `AddConsoleLogger` / `ILog` / `ConsoleLogger` | [日志迁移](#日志迁移) |
| `CS1503` 无法从 `Container` 转 `IServiceProvider`、`Obsolete` 提示 | [依赖注入迁移](#依赖注入迁移) |
| `CS1061` 找不到 `CreateReceiver` / `CreateWaitingClient` | [接收器与请求响应](#接收器与请求响应) |
| `CS0738` / `CS0407`，插件或 override 返回类型不匹配 | [异步签名变化](#异步签名变化) |
| `CS1061` 找不到 `IP` / `Port` / `RemoteEndPoint` | [HTTP 会话与传输能力](#http-会话与传输能力) |
| `CS7036` 通用传输监听器构造参数个数不对 | [通用传输的直接属性配置](#通用传输的直接属性配置) |
| `CS1501`/`CS1503` 出现在 `Package` / `Unpackage` | [字节读写与包接口](#字节读写与包接口) |
| `TSP0006` + `CS0103 AuthorizedHelper`，只有 Release 报 | [授权接入](#授权接入) |
| 运行时超时、`ClientNotConnectedException`，等待接口不返回 | [接收器与请求响应](#接收器与请求响应) |

## 版本、框架与编译工具

先识别目标版本，再选迁移规则。优先读取实际安装包的 Readme、nuspec、build/targets、生成器诊断与编译引用；迁移片段内置在下文，按用户项目实际编译结果验证。

| 核实项 | 迁移时的决策 |
| --- | --- |
| 目标包版本 | 沿用用户指定版本或项目可核实目标；不自动固定到本技能的验证基线 |
| 运行框架 | 查看实际包资产和模块约束，不沿用 4.3 的 net45 支持列表 |
| Pro 编译器 | 统一源码包需要支持 C# 14 的编译工具；低运行框架不代表可用旧编译器 |
| Pro 模块平台 | 当前统一包支持 Framework 4.6.2+、Standard 2.0/2.1、.NET 6+；ASP.NET Core 要求 .NET 8+，PixStream 在 `5.0.0-beta.500` 已要求 .NET 10+，按目标包重核 |
| 安装方式 | 支持的旧式 Framework 项目仍用 PackageReference；不把源码包当作旧 lib DLL 或 packages.config 安装包 |
| 报告结论 | `.270` 的 Debug 编译/运行结果不证明 `.500` 的 Release、授权或 AOT 发布通过 |

`LangVersion` 至少设为 14.0；老 csproj 写死的 `7.3`、`latestMajor` 在部分 SDK 上会让源码包生成代码编译失败，报的是包内部语法错误而非用户代码错误。

## 包迁移与类型归属

先从目标包的 `.nuspec`、build 文件、Readme 和编译产物确认分发方式。统一源码版 Pro 的旧 `TouchSocketPro.*` 包名不再与原程序集一一对应；这些分包停在 4.3.x / `beta.229` 一带，不再跟随 5.0 主线，继续留着会强制降级整套依赖。

| 旧引用或用法 | 统一源码版迁移规则 |
| --- | --- |
| `TouchSocketPro.Dmtp`、`.Modbus`、`.Ssh`、`.AspNetCore`、`.PlcBridges`、`.Dmtp.PixStream`、`.SocketIo` 等分包 | 每项目合并为一个 `TouchSocketPro` 引用，按功能设置 `TSP_*` |
| 同一 Pro 项目中的 `TouchSocket.Core` / `TouchSocket` / `TouchSocket.Rpc` / `TouchSocket.Http` / `TouchSocket.JsonRpc` / `TouchSocket.WebApi` / `TouchSocket.XmlRpc` / `TouchSocket.AspNetCore` 等开源运行时包 | 全部移除，由 Pro 生成所需模块。留着会先报 `TSP0002`，随后是成千上万条 `CS0111`/`CS0579`/`CS0102`/`CS0717` 重定义 |
| `TouchSocket.Core.DependencyInjection` | 该包在新版本基本不再发布；DI 已并入 Core。移除引用，`Container` 只是过时占位类型，调用改为微软 DI |
| 已有中央包管理 | 保持中央管理，不在每个 csproj 添加 Version；检查 `VersionOverride` 及嵌套 props 是否仍覆盖目标值。只保留一条 `TouchSocketPro` 的 `PackageVersion` |
| 开启的 `<Reference>` / `HintPath` | 核实并移除/迁移过期 DLL 引用；注释不算有效引用，条件项按实际目标评估 |

`TSP0002` 是可以直接照做的诊断：它表示“项目里已经存在开源实现，不能再叠加 Pro 源码”。处理方式是删除该项目的开源包引用；只有当该项目必须自己生成通信类型（例如它是被别人引用的契约/通信库）时才改用 `TSP_DISABLED` 保留用户代码生成。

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

Core、TCP、UDP、SSL 默认包含。不要为了省事给所有项目启用 `TSP_ALL`。按原项目真正使用的功能选择。

| 功能 | 编译符号 | 常见额外依赖与平台约束 |
| --- | --- | --- |
| DMTP、文件传输及 Pro 扩展 | `TSP_DMTP` | 老 Framework/Standard 的 DispatchProxy 按包说明补齐 |
| PixStream | `TSP_DMTP_PIXSTREAM` | `SkiaSharp` 及运行平台 native assets；`beta.500` 要求 .NET 10+ |
| ASP.NET Core 宿主 | `TSP_ASPNETCORE` | `FrameworkReference` 到 `Microsoft.AspNetCore.App`；要求 .NET 8+ |
| Hosting 通用宿主 | `TSP_HOSTING` | `Microsoft.Extensions.Hosting.Abstractions` 或已有宿主依赖 |
| HTTP | `TSP_HTTP` | 由 DMTP/WebApi/JsonRpc/MCP/MQTT 等自动带入 |
| RPC / WebApi / Swagger | `TSP_RPC` / `TSP_WEBAPI` / `TSP_WEBAPI_SWAGGER` | 源码包自带 Swagger 资源，仍需验证资源可用 |
| JsonRpc / XmlRpc | `TSP_JSONRPC` / `TSP_XMLRPC` | 会同时带入 HTTP、RPC、WebApi |
| MCP | `TSP_MCP` | `Microsoft.Extensions.AI.Abstractions`，按版本核实 |
| MQTT / MQTT RPC | `TSP_MQTT` / `TSP_MQTT_RPC` | 核实目标模块的传递依赖 |
| Modbus / PLC bridge / 串口 | `TSP_MODBUS` / `TSP_PLCBRIDGES` / `TSP_SERIALPORTS` | 现代 .NET 按模块补 `System.IO.Ports`；Framework 使用系统类型 |
| S7 / SMB / SEMI / CoAP | `TSP_S7` / `TSP_SMB` / `TSP_SEMI` / `TSP_COAP` | 按包说明核实 |
| SSH / SFTP | `TSP_SSH` | `Microsoft.Bcl.Cryptography`、`BouncyCastle.Cryptography` |
| Redis / SocketIO | `TSP_REDIS` / `TSP_SOCKETIO` | 按包说明核实 |
| RPC 限流 | `TSP_RPC_RATELIMITING` | `System.Threading.RateLimiting` |

依赖是自动闭合的，不用手工把上游符号全写上：`TSP_DMTP` 会带入 HTTP、NamedPipe、RPC、Hosting；`TSP_MODBUS` 会带入 SerialPorts 和 PlcBridges；`TSP_MQTT_RPC` 会带入 MQTT；`TSP_ASPNETCORE` 会带入 DMTP、HTTP、NamedPipe、RPC、Hosting。反过来，启用 MQTT 不会顺带打开 Modbus、SSH 或 PixStream。

功能符号放在项目或 props 的 `DefineConstants` 中，不能用某个 `.cs` 文件内的 `#define` 代替。命名管道、串口、SocketIO 模块会自动补上 `TouchSocket.Sockets` 的 global using；但包内每个共享源文件是独立编译的，只带固定文件头和模块 global using，所以不要通过删改包内 `using` 来消解冲突——冲突要在自己的项目里用文件级别名处理。

`FrameworkReference` 只加在非 Web SDK 的工程上（类库、控制台、Worker）。`Microsoft.NET.Sdk.Web` 已经隐式引用 `Microsoft.AspNetCore.App`，再加一次只会得到 `NETSDK1086` 警告。SSH 依赖的 `Microsoft.Bcl.Cryptography` 要用当前补丁版本，旧版本会被 `NU1903` 标为已知漏洞。

## 日志迁移

使用 `Microsoft.Extensions.Logging`；不要替换第三方自身的 `log4net.ILog` 或 `log4net.ILog.Info(...)`。

| 旧 API | 新 API / 处理 |
| --- | --- |
| TouchSocket `ILog` | `ILogger` 或 `ILogger<TCategory>` |
| `.Info(...)` / `.Warning(...)` / `.Debug(...)` | `.LogInformation(...)` / `.LogWarning(...)` / `.LogDebug(...)` |
| `.Error(message)` | `.LogError(message)`；有异常对象时优先保留异常 |
| `.Exception(ex)` | `.LogError(ex, "有意义的操作失败说明")` |
| `.Error(source, message)` | 不能直接变成 `.LogError(source, message)`；核实 source 语义，使用分类、Scope/结构化字段，有 ex 时 `.LogError(ex, ...)` |
| `ConsoleLogger.Default` | 用 `EasyLoggerProvider` 创建分类 ILogger，或使用 DI/宿主注入的 ILogger |
| `LoggerGroup` | 多个 `ILoggerProvider`；宿主下用 `AddLogging` 注册，独立使用可注册 Core 支持的提供器 |
| `FileLogger` | `FileLoggerProvider(new FileLoggerOptions { ... })`，正确释放以排空写入 |
| `FileLogger.MaxSize` | `FileLoggerOptions.FileSizeLimitBytes` |
| `CreateLogFolder` 回调 | 重新设计目录/级别路由；`DirectoryPath` 不是相同语义的逐条回调 |
| `LoggerBase` / 自定义旧 Log 方法 | 实现 `ILogger` / `ILoggerProvider`，处理 `IsEnabled`、formatter、exception 和 Scope |

`.500` 已验证的最小配置（`TouchSocket.Core` 命名空间下的扩展）：

```csharp
using Microsoft.Extensions.Logging;
using TouchSocket.Core;

var config = new TouchSocketConfig();
config.ConfigureContainer(services => services.AddConsoleLogger());
await service.SetupAsync(config);
// 完成 SetupAsync 后：
service.Logger.LogInformation("Connected {Peer}", peer);
```

同一组扩展还有 `AddFileLogger(Action<FileLoggerOptions>)`、`AddEasyLogger(Action<string>)`，都能直接注册到 `IServiceCollection`。独立 logger 的 provider 由调用者释放，不能每条消息都新建 provider。依赖注入注册的 provider 交给容器释放，不能由适配器再次释放。异常对象、分类和结构化参数不应在迁移时丢失。

已有宿主时继续使用宿主设施：

```csharp
builder.Services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
builder.Services.AddConsoleLogger(); // 继续使用宿主工厂与过滤
```

旧宿主桥接 `services.ConfigureContainer(a => a.AddConsoleLogger())` 已经没有意义，直接在上面写 `services.AddConsoleLogger()`。早期 beta 的 AddConsoleLogger 可能只注册 provider 而不连接工厂，导致静默无输出；只改消费代码时可显式 `AddLogging`。

## 依赖注入迁移

| 旧 API | 微软 DI |
| --- | --- |
| `Container` / `AspNetCoreContainer` | 已降级为过时占位类型，不能再当容器用；`new ServiceCollection().BuildServiceProvider()` 后解析 |
| `IRegistrator` / `IResolver` | `IServiceCollection` / `IServiceProvider` |
| `RegisterSingleton/Scoped/Transient` | `AddSingleton/Scoped/Transient`；保留原生命周期与工厂语义 |
| `RegisterSingleton<T>(key, ...)` | `AddKeyedSingleton<T>(key, ...)` |
| `Resolve<T>()` | `GetRequiredService<T>()`，确实允许不存在时才用 GetService |
| `Resolve<T>(key)` | `GetRequiredKeyedService<T>(key)` |
| `ResolveWithoutRoot<T>()` | 核实是否为未注册类型的创建，使用 `ActivatorUtilities.CreateInstance<T>(provider)` |
| `CreateScopedResolver()` / `scope.Resolver` | `CreateScope()` / `scope.ServiceProvider` |
| 对象 `.Resolver` | 目标对象 `.ServiceProvider`，按真实类型确认 |
| `UseAspNetCoreContainer(services)` | `TouchSocketConfig.SetServiceCollection(services)` |
| `SetResolver(provider)` | `SetServiceProvider(provider)` |
| `[DependencyInject]` | 使用 ActivatorUtilities 创建的类型可用 `[ActivatorUtilitiesConstructor]`；标准 DI 自己的构造选择仍须验证 |
| 接受容器的构造函数（如 `RpcStore(container)`） | 改为接受 `IServiceCollection` 或 `IServiceProvider`，按目标类型实际签名确认 |

不要把可变容器的“注册后立即解析”逐行替换。先完成注册，再构建 provider：

```csharp
var services = new ServiceCollection();
services.AddScoped<MyService>();
services.AddKeyedSingleton<ICache>("fast", (provider, key) => new MemoryCache());
using var provider = services.BuildServiceProvider(validateScopes: true);
using var scope = provider.CreateScope();
var service = scope.ServiceProvider.GetRequiredService<MyService>();
```

`SetServiceCollection` 由 TouchSocket 构建并管理内部 provider/作用域；`SetServiceProvider` 使用调用者提供的 provider，调用者负责其生命周期。核实目标版本实现，避免提前释放或泄漏。不要每次解析都 BuildServiceProvider，也不要从 root 强行获取有作用域语义的服务。

## 接收器与请求响应

5.0 删除了通用会话的 `CreateReceiver`、`ClearReceiver`、`IReceiverClient`、`IReceiverResult` 与旧 `CreateWaitingClient` 流程。先区分业务目标，再选择替代方式：

| 旧使用目的 | 5.0 迁移方向 |
| --- | --- |
| 持续接收、推送、解析业务帧 | `Received` 或对应接收插件，配合适配器处理分包/粘包 |
| TCP 客户端发请求等响应 | `WaitingTcpClient.SendThenResponseAsync` |
| TCP 服务器主动请求某会话 | `WaitingTcpService` + `WaitingTcpSessionClient` |
| 命名管道请求响应 | `WaitingNamedPipeClient` / `WaitingNamedPipeService` + `WaitingNamedPipeSessionClient` |
| 串口请求响应 | `WaitingSerialPortClient` |
| UDP 请求响应 | `WaitingUdpSession`，远程地址由 `WaitingOptions.RemoteIPHost` 指定 |
| WebSocket / DMTP Channel / Stream 的读取 | 保留各自协议的读取能力，核实专用接口，不能因名称相同而一并删除 |

等待方都实现 `IWaitingResponseClient`，核心方法：

```csharp
ValueTask<ResponsedData> SendThenResponseAsync(ReadOnlyMemory<byte> memory, WaitingOptions waitingOptions = default, CancellationToken cancellationToken = default);
ValueTask<ResponsedData> SendThenResponseAsync(IRequestInfo requestInfo, WaitingOptions waitingOptions = default, CancellationToken cancellationToken = default);
// 扩展方法额外提供 string 重载，默认 5000ms 超时
ValueTask<ResponsedData> SendThenResponseAsync(this IWaitingResponseClient client, string value, int millisecondsTimeout = 5000, WaitingOptions waitingOptions = default);
```

`ResponsedData` 是 `readonly struct : IDisposable`，用 `using` 释放内部缓冲；`Memory` 只在响应有效期内可用，需要长期保留时复制。分别处理 `TimeoutException`、`OperationCanceledException` 和连接结束（连接关闭时等待会以 `ClientNotConnectedException` 失败）。

`WaitingOptions` 三个成员：

| 成员 | 说明 |
| --- | --- |
| `FilterFunc`（只写属性） | `Func<ResponsedData, bool>`，内部包装成异步筛选 |
| `FilterFuncAsync` | `Func<ResponsedData, Task<bool>>`，真正被读取的成员 |
| `RemoteIPHost` | 仅 UDP 模式生效 |

筛选语义（`beta.500` 已核对实现）：匹配的数据作为响应返回并标记 `Handled`，**不再进入** `Received` 与插件；不匹配的数据照常走正常接收路径。所以旧示例里“筛选返回 false 时手动 `PluginManager.RaiseAsync(typeof(ITcpReceivedPlugin), ...)`”的写法在 5.0 会导致重复处理，必须删掉。过滤器抛异常会使本次等待失败。

最重要的运行时约束：**不要在同一条连接的接收回调里调用 `SendThenResponseAsync` 等待下一条响应**。等待依赖这条连接的接收链，而接收链正卡在回调里，结果是超时并连带后续调用报 `ClientNotConnectedException`。要在回调外发起：

```csharp
// 接收回调只登记会话，不在里面等待
var sessionSource = new TaskCompletionSource<WaitingTcpSessionClient>();
service.Received = (client, e) =>
{
    sessionSource.TrySetResult(client);
    return Task.CompletedTask;
};

await service.StartAsync();

// 主流程拿到会话后再发起等待
var sessionClient = await sessionSource.Task.WaitAsync(TimeSpan.FromSeconds(5));
using (var responsed = await sessionClient.SendThenResponseAsync("server-request"))
{
    Console.WriteLine(responsed.Memory.Span.ToString(Encoding.UTF8));
}
```

`WaitingTcpClient` 这类客户端本身没有 `Id`。需要定位服务端会话时用 `service.Clients.GetIds()` 配合 `TryGetClient(id, out var sessionClient)`，不要指望从客户端对象反查会话标识。迁移后要实测主动下发、并发关联、不匹配数据、超时、取消和断线，验证不等于编译通过。

## 异步签名变化

5.0 把大量可覆写方法的返回类型从 `Task` 改成 `ValueTask`，但**接口没变**。这是最容易因为批量替换而炸掉的地方：错误地把插件方法改成 `ValueTask`，会得到 `CS0738`（未实现接口成员）或 `CS0407`（返回类型错误）。

| 位置 | 返回类型 |
| --- | --- |
| 插件接口 `ITcpReceivedPlugin.OnTcpReceived(ITcpSession, ReceivedDataEventArgs)` | 仍然是 `Task` |
| 插件接口 `INamedPipeReceivedPlugin` / `ISerialReceivedPlugin` / `IWebSocketReceivedPlugin` | 仍然是 `Task` |
| 可覆写基类方法 `TcpClientBase.OnTcpReceived`、`TcpSessionClient.OnTcpReceived`、`WebSocketClient.OnWebSocketReceived` | `ValueTask` / `ValueTask` 系列 |
| 适配器 `SingleStreamDataHandlingAdapter.PreviewReceivedAsync` | `ValueTask` |
| DMTP `IActor.InputReceivedData(DmtpMessage)` | `ValueTask<bool>` |
| Modbus `IModbusMaster.SendModbusRequestAsync(request, token)` | `ValueTask<IModbusResponse>` |
| `IWaitingResponseClient.SendThenResponseAsync` | `ValueTask<ResponsedData>` |

处理顺序：先只改编译器指到的那一处，再重编；`CS0738`/`CS0407` 出现时优先怀疑自己把接口方法改成了 `ValueTask`。不要用正则把整个项目的 `Task` 替换成 `ValueTask`。`await` 使用不变，`ValueTask` 不能重复 `await` 或并发使用。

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

`UpdateFrame` 接收原始像素内存，不再接收图像对象：

```csharp
// pixels: ReadOnlyMemory<byte>，BGR24；stride = 0 表示 width * 3 紧密排列
provider.UpdateFrame(pixels, width, height, stride);
```

把 `Bitmap`/`Mat`/采集缓冲转过去时要先自己拷出 BGR24 字节；例如 WPF `WriteableBitmap` 用 `CopyPixelDataTo(byte[])` 得到 BGRA，再按 BGR24 重排。DXGI BGRA32 转 BGR24 时保留 B/G/R、跳过 alpha，逐行尊重 RowPitch。GDI 24bpp DIB 的行有四字节对齐，不可按 `width*3` 直接跨行读取。回调复用的采集缓冲区只在回调期间有效，异步保存需要明确所有权；`UpdateFrame` 会复制像素到自己的缓冲区。SkiaSharp native assets 需验证发布平台，而非只看编译是否通过。

用户自己的解码/编码代码若仍使用 ImageSharp 类型，需要自己引 `SixLabors.ImageSharp`——这是用户代码的依赖，不是“用旧库掩盖 API 迁移”。仅仅为了让 `UpdateFrame` 能编译而回加图像库才是错误方向。注意 ImageSharp 4.x 在 Release 构建时要求 SixLabors 授权，Debug 只给出警告；升级到 5.0 后 Release 突然出现 SixLabors 授权提示，来源是这条用户依赖而不是 Pro。

## 通用传输的直接属性配置

以下是 `5.0.0-beta.349` 及之后样板使用的 API，不能套用到缺少这些成员的早期 beta。它只改变通用监听器和连接器的配置入口，普通 TcpClient、UdpSession、SerialPortClient 仍使用其既有 SetupAsync 流程。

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

`IHttpSession` / `IHttpSessionClient` 表达 HTTP 会话，不保证 TCP。`IP`、`Port`、`RemoteEndPoint` 属于 `ITcpSession` 能力，不应把所有 HTTP 会话强转为 TCP。

```csharp
if (callContext.Caller is ITcpSession tcpSession)
{
    logger.LogInformation("Peer {IP}:{Port}", tcpSession.IP, tcpSession.Port);
}
```

需要同时保留 HTTP 会话信息时，分别检查 `IHttpSessionClient` 与 `ITcpSession`。通用诊断可用 `(session as ITcpSession)?.IP` / `?.Port`；非 TCP 时明确缺失，不伪造端口 0。用于鉴权、路由等业务决策时要定义非 TCP 分支，不能仅靠展示字符串兜底。不要为补回两个属性而降低 HTTP 抽象层级。端到端验证必须确认会话分支真实执行。

## DMTP Channel

5.0 不再提供 `HoldOnAsync` / `ChannelStatus.HoldOn`；状态只剩 `Default`、`Cancel`、`Completed`。不要机械替换为 `CompleteAsync` 或 `CancelAsync`：二者会终止传输。

- 同一通道多阶段传输：在应用协议中编码数据消息和阶段结束消息，保留通道，最后调用 `CompleteAsync`。示例以 Metadata 标识 staged 模式，消息首字节 0 表示数据，单字节 1 表示阶段结束；这是示例自定义协议，需要两端共同迁移。
- 阶段需要独立生命周期时，可按业务选择每阶段新建通道；不是 HoldOn 的同义 API。
- `ReadAsync` 后先判断终止状态，再处理数据；正常数据时为 `ChannelStatus.Default`，完成时为 `Completed`。空内存本身不能承担阶段结束语义。
- 读取内存按目标接口的所有权规则使用，不能未经复制就跨后续读取长期保存。写入、读取、完成和取消均设置适当超时/清理。

验证接收端实际字节数、阶段数和最终状态。阶段结束消息不得计入业务数据；不要只验证发送端没有抛异常。

## MemoryPack 自定义序列化

当 `ISerializationSelector` 改为通过 `ref TWriter : IBytesWriter` 写入时，不能再依赖旧 ByteBlock 的写入行为。以下写法在 MemoryPack 1.21.4 与 5.0 上用于非 null 负载：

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

`parameter` 为 null 时无法从对象得到声明类型，不能以 `typeof(object)` 兜底：默认 MemoryPack provider 未注册 System.Object。示例选择长度前缀 -1 表示 null，读端先识别 -1，其他长度继续读取负载；所有对应实现都要同步。该标记是自定义帧约定，部署时需评估与旧客户端的兼容性，不是 MemoryPack 标准格式。

继承 `DefaultSerializationSelector` 时，自定义类型分支处理完立即 return，其余类型才调用 base。否则一个参数会被写入两遍。验证实际 RPC 往返，以及小缓冲区触发增长、大对象、连续参数、null 和默认类型回退；消费代码能够编译不足以证明帧边界正确。

## 授权接入

许可证只在**编译期**确定，运行期不能替换。配置入口是 MSBuild 属性，不是代码：

| 属性 | 用途 |
| --- | --- |
| `TouchSocketProLicense` | 许可证字符串本体 |
| `TouchSocketProApplicationNames` | 个人许可证限定的入口程序集简单名称，分号分隔、区分大小写、不带 `.dll`/`.exe`、不支持通配符；企业许可证不要求 |

```powershell
dotnet build MyApp.csproj -c Release -p:TouchSocketProLicense=<许可证>
```

第一次正常构建会生成并自动导入 `TouchSocketPro.props`，之后不再覆盖，所以后续只需在该文件里填值。这条链路已实测：同一条命令下 `SshConsoleApp`、`ModbusSlaveConsoleApp` 的 Release 构建由“报 `TSP0006` + 级联 `CS0103 AuthorizedHelper`”变为成功。

诊断对应关系：

| 诊断 | 含义 |
| --- | --- |
| `TSP0002` | 项目里已有开源实现，不能叠加 Pro 源码 |
| `TSP0006` | Release 下许可证缺失或无效（错误） |
| `TSP0007` | 个人许可证的应用名列表不合法（错误） |
| `TSP0008` | 有效许可证摘要，Info 级，默认构建不显示，需 `-v:detailed` 才看得到；不含密钥全文 |
| `TSP0009` | Debug 下许可证缺失或无效（警告） |
| `TSP0010` | Release 下许可证已过期（错误），消息里带到期时间 |
| `TSP0011` | Debug 下许可证已过期（警告），消息里带到期时间 |

`TSP0010`/`TSP0011` 是最容易误判的一条：密钥本身格式合法、编译曾经成功，一到到期时间就变成上面两条。用公开测试授权或短期正式授权时尤其要注意，别把它当成代码迁移留下的问题去修。

Debug 允许暂缺有效配置，但只有**目标产物定义 DEBUG 且运行时 `Debugger.IsAttached`** 才豁免运行检查；直接双击运行 Debug 程序仍需授权，Release 即使附加调试器也不豁免。因此“Debug 编译通过”不能当作发布通过。

运行时不再通过 `Enterprise.LicenceKey` 替换许可证（属性已标 `Obsolete`，运行期报 “The license is fixed at compile time”），也不能靠 `Enterprise.ForTest()` 激活未授权功能。不要生成或转换许可证、输出密钥、提交真实密钥，或给 Release 追加 DEBUG 绕过检查。

多层项目以最终入口程序集判断应用范围；不能用通信 DLL 名称或 dotnet/w3pp 进程名冒充入口。IIS/原生宿主等无法识别入口的场景按实际包说明处理并记录限制，不伪造入口。

何时需要重新签发、当前可用的公开测试授权、以及密钥格式的版本事实，见 [授权与测试密钥](pro-test-license.md)。没有所需授权时保留对应编译/运行阻塞，并继续独立可执行的工作。
