# Pro HTTP、HTTP/2 与升级

完整 HttpServer / HttpTransportClient 双端见 [内置工程](examples.md)，启用 TSP_HTTP。它们接收可靠有序传输，没有 SetupAsync；Services 注册先于首次访问 PluginManager/ServiceProvider，外部容器由应用拥有。IHttpServer 可用于依赖注入和管理连接，避免把业务绑定到具体 TCP 会话。

## HTTP/2 和重定向

在内置 pro-http 工程的客户端构造处可选择 HTTP/2；其余服务、请求和释放流程相同：

```csharp
await using var client = new HttpTransportClient(listener.CreateConnector())
{
    Host = "localhost",
    Version = TouchSocket.Http.HttpVersion.Http2
};
await client.ConnectAsync(deadline.Token);
using var result = await client.RequestAsync(
    new HttpRequest().InitHeaders().AsGet().SetUrl("/hello"), deadline.Token);
var body = await result.Response.GetBodyAsync(deadline.Token);
```

HTTP/2 使用前言、SETTINGS 与流控，TCP/TLS 在现代框架配置 h2 ALPN。当前客户端仍保持一次一个未释放响应的请求顺序，不据此宣传并行多路复用 API。Host 为请求头，不改变连接器的目标；BaseAddress 用于相对地址。

自动跳转在连接前设置 AllowAutoRedirect、MaximumRedirects。TCP 按目标创建连接；其他承载需通过 RedirectConnectorFactory 明确目标，不能把跳转后的地址继续发给原内存监听器：

```csharp
await using var client = new HttpTransportClient(listener.CreateConnector())
{
    BaseAddress = new Uri("http://localhost/"),
    AllowAutoRedirect = true,
    MaximumRedirects = 5,
    // 演示仅允许重定向回同一个内存服务，实际应用按目标域选择连接器。
    RedirectConnectorFactory = uri => uri.Host == "localhost"
        ? listener.CreateConnector()
        : throw new InvalidOperationException("Unexpected redirect host")
};
```

301/302 的 POST 和 303（HEAD 除外）转 GET；307/308 保留方法和正文。流不可定位时可能无法重放，需向用户报告而非重试已消费正文。跨主机清除认证/Cookie，HTTPS 不自动降级到 HTTP。

## 正文与升级

RequestAsync 返回响应头，正文可 GetBodyAsync/GetContentAsync 或流式读取。每个结果 using 释放；正文未读完就释放会关闭连接，活动读写取消也会关闭传输，防止残留字节污染下一次请求。只取消排队中的请求不应误判为当前连接已取消。

UpgradeAsync 接受 Upgrade 或 CONNECT 请求，成功后返回 ITransport。升级后不再发送 HTTP 请求；响应头后预读的新协议字节保留在 Reader，使用 ReadLocker/WriteLocker 协调读写，连接生命周期仍由客户端拥有。

WebSocket 使用 UpgradeToWebSocketAsync，校验 Sec-WebSocket-Accept 后得到 IWebSocket，按完整消息/帧契约 ReadAsync、SendAsync、CloseAsync；不要并行启动框架回调和手工读取。内置 [升级闭环工程](examples.md) 包含服务端、客户端、回显与关闭流程。

## Socket.IO 服务端

专业版提供 AddSocketIoService / UseSocketIoServer，启用 TSP_SOCKETIO。在现有 HttpService 的配置中加入（using Microsoft.Extensions.DependencyInjection、TouchSocket.SocketIo）：

```csharp
await service.SetupAsync(new TouchSocketConfig()
    .SetListenIPHosts("127.0.0.1:7801")
    .ConfigureContainer(services => services.AddSocketIoService())
    .ConfigurePlugins(plugins =>
    {
        plugins.UseSocketIoServer(options => options.SetUrl("/socket.io/"));
        plugins.AddSocketIoReceivedPlugin(async (_, e) =>
        {
            if (e.CanAck) await e.AckAsync(["ack-ok"], CancellationToken.None);
            await e.InvokeNext();
        });
    }));
```

连接器式 HTTP、普通 HttpService 和 ASP.NET Core 是不同接入入口，保留原应用生命周期。Socket.IO 两端核对 EIO、路径、传输与 DTO 元数据，普通 WebSocket 回显不能证明 Socket.IO 兼容；新增 [Socket.IO 双端工程](examples.md) 展示实际事件及 Ack。
