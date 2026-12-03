# MCP 实现流程

## 入口选择

| 场景 | 入口与关键约束 |
| --- | --- |
| 本地进程 | McpStdioServer/McpStdioClient；stdout 专用于协议，日志写 stderr |
| 普通 HTTP 服务 | HttpService 注册 RpcStore 并 UseMcpHttpPlugin，按选项设置 Path 与 ServerOptions |
| 通用 Pro 客户端 | McpClient(ITransportConnector)，直接配置 Path、ClientInfo、RequestTimeout；ConnectAsync 后 InitializeAsync |
| 统一 Pro 直接宿主 | 目标包支持的 McpServer(ITransportListener)，直接属性、Services、StartAsync，不需要 SetupAsync |
| ASP.NET Core | 目标包支持的 AddMcpServer / UseMcp，复用容器、日志、中间件及生命周期 |
| 命名管道或其他 | 先核实公开组件及对端支持，MCP 客户端不能凭名称自动兼容任意传输 |

MCP、HTTP、Socket.IO 都可基于网络连接，但协议握手和消息行为不能互换。普通 HTTP 成功不代表对端完成 initialize。

支持该入口的统一 Pro 包中，McpServer 是继承 HttpServer 的 Streamable HTTP 宿主；其 Path、ServerInfo、AllowedOrigins、AuthorizeRequest、MaximumRequestBytes、MaximumSessions 等在启动前配置。ASP.NET Core 的托管对象交给宿主启动停止，不再手动创建第二份监听器。按实际包核实，不能把新入口复制到缺少该类型的旧包。

## 定义业务能力

新 McpClient/McpServer 与 ASP.NET Core 完整工程均见 [内置代码](examples.md)。启用 TSP_MCP 并补 AI.Abstractions，Web 宿主再启 TSP_ASPNETCORE。新客户端无需 SetupAsync；ListAllToolsAsync 处理分页，结果检查 IsError 与 StructuredContent。当前使用 JSON 响应，不消费 SSE/服务端推送，服务端 GET SSE 返回 405；HTTP/2 在连接前设置 Version。CloseAsync 通过 DELETE 清理会话，重连后重新初始化，不保留旧 SessionId 当新会话。

服务使用目标 RPC 生命周期，声明 McpTool、McpResource、McpPrompt。通过 Description 给方法及参数提供准确用途，资源用明确 URI/模板；不能仅依赖方法名自动开放整个业务对象。

将服务注册到真正运行的 RpcStore/Services，配置 DTO 所需 JsonSerializerContext/类型解析器。工具入参、返回结构、可空值、缺参、错误及取消均按实际模型处理，不假设反射总能在裁剪/AOT 下补齐元数据。

工具只暴露用户需要的业务操作，参数路径、设备或租户范围在业务层检查。HTTP 入口鉴权与工具级权限各自明确；不能因为工具来自服务发现就当成获得执行所有业务动作的授权。

## 客户端与协议验证

HTTP 客户端如 McpHttpClient、Stdio 客户端如 McpStdioClient 按实际构造/配置方式创建。完成协议初始化和能力协商后，发现工具并调用一个确定的只读工具；再按任务读取资源或获取提示模板。检查结构化结果和协议错误，不只打印原始 JSON。

Stdio 需要精确的启动命令、参数、工作目录和环境；日志不能混入 stdout，退出时终止并回收由自己启动的子进程。HTTP 检查路径、协议版本、Accept/Content-Type、会话标识、Origin 和鉴权；SSE/GET 行为按目标实现确认，不假设所有 Streamable HTTP 服务都支持 GET SSE。

验证初始化 → 发现 → 实际工具结果；有分页时继续读取，取消应结束业务任务，断线/停机清理会话。对端未具备资源/提示能力时按能力处理，不伪造成功。

