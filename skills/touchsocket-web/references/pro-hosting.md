# Pro 接入现有 Web 宿主

启用 TSP_ASPNETCORE 和需要的协议模块，引用 Microsoft.AspNetCore.App，目标至少 .NET 8。宿主相关外部依赖按实际包补 Microsoft.Extensions.Hosting.Abstractions。依赖、RPC Store、鉴权和日志注册到 builder.Services，不创建另一套 provider 或同端口监听器。

以下为可放入现有 ASP.NET Core 程序的最小接入片段，需 using Microsoft.AspNetCore.Builder、Microsoft.Extensions.DependencyInjection、TouchSocket.Dmtp、TouchSocket.Mqtt。选择需要的协议即可：

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDmtpServer(server =>
{
    server.ServerName = "DeviceDmtp";
    server.VerifyToken = Environment.GetEnvironmentVariable("DEVICE_DMTP_TOKEN")
        ?? throw new InvalidOperationException("Configure DEVICE_DMTP_TOKEN");
});
builder.Services.AddMqttServer(server => server.ServerName = "TelemetryBroker");
var app = builder.Build();
app.UseWebSockets();
app.UseDmtp("/dmtp");
app.UseMqtt("/mqtt");
await app.RunAsync();
```

这段 MQTT 默认未增加业务认证；公网/业务使用按现有认证策略注册 MQTT 连接插件。ASP.NET Core HTTP 身份与 MQTT CONNECT/DMTP 握手各有校验，不因为用了中间件就假定两者自动等同。

DMTP 同一路径支持 WebSocket 和 HTTP/1.1 Upgrade，UseWebSockets 在 UseDmtp 之前；只用 HTTP Upgrade 可以不启用 WebSocket。MQTT WebSocket 要求 mqtt 子协议。Kestrel HTTPS 配置完成后对应使用 wss/https，不另起监听。

MCP 通过 AddMcpServer / UseMcp 接入，完整应用与客户端在 MCP 专项内置工程中。MCP Streamable HTTP 不需要 WebSocket，也不是 HTTP Upgrade，不能复用 DMTP 的升级请求。

## 服务接口与会话管理

IDmtpServer/DmtpServer、IMqttServer/MqttServer、IMcpServer/McpServer 在对应宿主注册中代表同一个实例。从应用容器注入接口访问状态，不手动重复启动、停止或释放容器拥有的服务。

HTTP 与 DMTP 可按 ID 查询、ResetIdAsync 和 CloseClientAsync。MQTT 的 ID 来自 ClientId；定向 PublishAsync(clientId, message, token) 发给指定在线会话，不进行 Broker 主题广播。GetIds/Clients 是调用时快照，不作为持续在线保证。

MCP 在独立监听时 Count 统计传输连接，在 Web 宿主下统计正在处理的请求；MCP 协议会话跨 HTTP 请求保留，使用会话限制/过期控制。不能把 Count 当作所有协议统一的用户在线数。
