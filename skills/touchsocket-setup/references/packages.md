# NuGet 与分发方式

## 现有工程

读取 TargetFramework(s)、PackageReference、ProjectReference、Directory.Packages.props、VersionOverride、有效 DLL HintPath 和 NuGet.Config。用 `dotnet list package --include-transitive` 或 obj/project.assets.json 核实解析结果，注释中的 DLL 不算依赖。

已有项目沿用兼容包系列。用户指定版本时核实可还原性；新项目从实际包源选择符合需求的包，不把技能维护时的 beta 当推荐版本。不默默降级或把源码、文档示例、已安装包当成同一版本证据。

## 组件包

逐组件包与用途见 [组件目录](components.md)，由维护目录统一生成。下表是常用安装组合。

| 功能 | 开源 NuGet | 统一 Pro 模块 |
| --- | --- | --- |
| TCP/UDP/TLS、Core | TouchSocket、TouchSocket.Core | 默认包含 |
| 管道、串口 | TouchSocket.NamedPipe、TouchSocket.SerialPorts | TSP_NAMEDPIPE、TSP_SERIALPORTS |
| HTTP/WebSocket | TouchSocket.Http | TSP_HTTP |
| RPC、DMTP | TouchSocket.Rpc、TouchSocket.Dmtp | TSP_RPC、TSP_DMTP |
| WebAPI、Swagger | TouchSocket.WebApi、TouchSocket.WebApi.Swagger | TSP_WEBAPI、TSP_WEBAPI_SWAGGER |
| JSON/XML RPC | TouchSocket.JsonRpc、TouchSocket.XmlRpc | TSP_JSONRPC、TSP_XMLRPC |
| MQTT、MQTT RPC | TouchSocket.Mqtt、TouchSocket.Mqtt.Rpc | TSP_MQTT、TSP_MQTT_RPC |
| Modbus 主站、HSMS | TouchSocket.Modbus、TouchSocket.Semi | TSP_MODBUS、TSP_SEMI |
| CoAP、Socket.IO | TouchSocket.CoAP、TouchSocket.SocketIo | TSP_COAP、TSP_SOCKETIO |
| Redis、MCP | TouchSocket.Redis、TouchSocket.Mcp | TSP_REDIS、TSP_MCP |
| Hosting、ASP.NET Core | TouchSocket.Hosting、TouchSocket.AspNetCore | TSP_HOSTING、TSP_ASPNETCORE |
| RPC 限流 | TouchSocket.Rpc.RateLimiting | TSP_RPC_RATELIMITING |
| Modbus 从站、PLC Bridge、S7、SSH/SFTP、SMB、专业扩展 | 按公开包实际能力核实 | 按 Pro 模块表 |

右列均安装一个 TouchSocketPro，不能安装旧 TouchSocketPro.Modbus、TouchSocketPro.Ssh 等分包。Pipeline 也不能按历史程序集名猜独立 NuGet。开源与源码注入不能在同一通信类型图中重复定义同名类型。

## 引用与还原

普通项目在目标项目目录执行，变量先按任务确定，交付给用户时填写真实值：

```powershell
dotnet add package TouchSocket --version $touchSocketVersion
dotnet restore
dotnet build --no-restore
```

替换为选定包名。中央管理项目在现有中央文件写 PackageVersion，项目只写不带 Version 的 PackageReference；不新建覆盖上层配置的中央文件。第三方依赖按组件及框架约束选择，不要求编号与 TouchSocket 相同。

SDK 风格与传统 Framework 项目分别处理。传统 Framework 的源码包用 PackageReference 与支持所需语言的 MSBuild，不能换成 packages.config。生成器可被宿主加载，不等于旧编译器能编译生成结果。

离线环境检查目标包及依赖真实存在。缺包时明确还原阻塞，不用旧缓存、占位包、关闭校验或降级冒充成功。
