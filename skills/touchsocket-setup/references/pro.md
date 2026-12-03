# 统一 Pro 源码包

## 模块与依赖

安装 TouchSocketPro 后首次正常构建，检查自动生成并导入的 TouchSocketPro.props。设计时构建不保证生成该文件。项目级保留已有符号并追加：

```xml
<DefineConstants>$(DefineConstants);TSP_DMTP;TSP_SERIALPORTS</DefineConstants>
```

单个文件的 #define 不能启用整个模块。Core/TCP/UDP/TLS/基础管道默认包含；其他符号按实际包配置模板核对。

| 场景 | 符号 / 外部依赖 |
| --- | --- |
| NamedPipe、串口 | TSP_NAMEDPIPE、TSP_SERIALPORTS；现代 .NET 串口补 System.IO.Ports |
| HTTP/WebSocket、RPC | TSP_HTTP、TSP_RPC |
| DMTP、MQTT、MQTT RPC | TSP_DMTP、TSP_MQTT、TSP_MQTT_RPC |
| JSON/XML RPC、WebAPI/Swagger | TSP_JSONRPC、TSP_XMLRPC、TSP_WEBAPI、TSP_WEBAPI_SWAGGER |
| Modbus、S7、PLC Bridge、HSMS | TSP_MODBUS、TSP_S7、TSP_PLCBRIDGES、TSP_SEMI |
| CoAP、Socket.IO、Redis | TSP_COAP、TSP_SOCKETIO、TSP_REDIS |
| SSH/SFTP、SMB | TSP_SSH、TSP_SMB；SSH 补 Microsoft.Bcl.Cryptography、BouncyCastle.Cryptography |
| MCP | TSP_MCP；Microsoft.Extensions.AI.Abstractions |
| Hosting、RPC 限流 | TSP_HOSTING、TSP_RPC_RATELIMITING；核实 Hosting.Abstractions、System.Threading.RateLimiting |
| ASP.NET Core、像素流 | TSP_ASPNETCORE、TSP_DMTP_PIXSTREAM；按包核实现代框架限制，分别补 AspNetCore.App、SkiaSharp 及本机资源 |
| 全部兼容模块 / 仅用户生成 | TSP_ALL / TSP_DISABLED |

TSP_DMTP 包含 HTTP、NamedPipe、RPC，不表示包含 MQTT、Modbus、串口。TSP_ALL 不自动安装所有外部依赖。旧 Framework/Standard 的 DispatchProxy 功能按包说明补 System.Reflection.DispatchProxy。

TSP_MODBUS 还包含 PLC Bridge 与串口模块，即使使用内存/TCP 主从站样板，现代 .NET 仍要满足 System.IO.Ports 依赖；启用 TSP_MCP 包含 HTTP、NamedPipe、RPC，仍需显式补 AI.Abstractions。不能只从当前使用的一个类推断整个生成模块的依赖。

## 复用内置开源样板

Redis、HTTP、MQTT、HSMS、CoAP 等已有开源 API 在统一 Pro 中按相应模块保留命名空间。已有内置样板迁入 Pro 工程时，移除定义相同通信类型的开源 PackageReference，改为一个统一包引用并启用模块；不要同时保留两套实现。例如 Redis：

```xml
<PropertyGroup>
  <LangVersion>14.0</LangVersion>
  <DefineConstants>$(DefineConstants);TSP_REDIS</DefineConstants>
</PropertyGroup>
<ItemGroup>
  <PackageReference Include="TouchSocketPro" Version="5.0.0-beta.328"
    PrivateAssets="analyzers;build;buildTransitive;contentFiles" />
</ItemGroup>
```

这里的版本只是本包新 Pro 样板的编译基线；用户已有工程沿用实际目标版本和中央管理。RedisService/RedisClient 的普通 SetupAsync 流程继续使用，不能为了统一名字改成不存在的通用宿主。Pipeline、HttpTransportClient、McpClient/McpServer、DmtpClient/DmtpServer、MqttClient/MqttServer 则各有内置直接属性样板。

当前统一源码包使用支持 C# 14 的编译工具，实际要求按目标 Readme 核实。运行在旧框架不意味着可用旧编译器。

## 类型唯一归属

推荐：应用 → 业务类库 → 通信基础库 → TouchSocketPro。仅通信基础库生成实现，下游 ProjectReference 复用；不能按协议各生成一套公共 Core 类型。

通信类库通常使用以下分项配置，保留已有自定义值，不一律改成 all：

```xml
<PackageReference Update="TouchSocketPro"
  PrivateAssets="analyzers;build;buildTransitive;contentFiles" />
```

下游确需生成 RPC 代理时才直接引用 Pro 并定义 TSP_DISABLED，只生成用户声明，仍需满足编译期要求。只消费通信类型无需直接再引用 Pro。检查真实程序集身份，不用强转、别名、屏蔽 TSP0002 或改 obj 文件处理同名异程序集类型。

## 授权

许可证由用户在本机 props 填写，个人授权应用名对应真实入口程序集。不能生成密钥、调用旧 Enterprise.ForTest 或给 Release 追加 DEBUG 绕过授权。

采用当前调试规则的包需要目标定义 DEBUG 且实际附加调试器；仅 dotnet run -c Debug 不等于调试豁免。分别验证编译、IDE 调试、普通终端、Release 发布。无有效授权时可交付编译结果及明确阻塞，不能将授权拒绝算作通信通过。按实际包 Readme 核对规则，旧报告不代替证据。
