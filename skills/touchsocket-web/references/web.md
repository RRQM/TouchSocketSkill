# Web 入口与实现

## HTTP 与通用服务端

普通 HttpService/HttpClient 按 TouchSocketConfig 配置，用相应插件处理路由与响应。先确定方法、路径、状态码和内容类型；未匹配请求返回明确结果，不让请求悬挂。静态服务规范化根目录和访问路径，SSE 检查内容类型、持续输出、断线取消及代理缓冲。

统一 Pro 的 HttpServer 构造时接收 ITransportListener，启动前配置 Services、PluginManager 和属性；没有 SetupAsync。HTTP 需要可靠有序承载，不能仅因连接接口相同接入 UDP。会话接口不保证底层 TCP，需要 IP/Port 时先核实传输能力，不能强转伪造端点。

先用本机动态端口请求一个确定路由，验证 200 和正文，再验证未知路径 404。文件、上传或大响应按流处理并遵循取消，不默认整文件读进内存。

## WebAPI

将业务服务注册到实际 RpcStore/容器，按目标包用 WebApiAttribute 和路由/参数声明暴露方法。确认 URL、HTTP 方法、query/path/header/form/body 的来源，缺参及无效模型按明确的错误契约返回。

DTO 的 JSON 元数据来自目标项目的源生成上下文或已配置类型解析器。代理、Swagger 页面和服务启动各自检查；Swagger 存在不证明鉴权或实际调用成功。测试包含真实 HTTP 调用和一次缺参/拒绝用例。

新增服务使用宿主 provider，不能中途 BuildServiceProvider。过滤器中区分业务鉴权和错误处理，避免用“未抛异常”作为授权通过依据。开放哪些接口以用户需求为准。

## WebSocket

设备/上位机二进制消息可复用 BytesPool 载荷编解码与适配器专项。先取得完整 WebSocket 消息再解析业务帧；业务命令等待使用已有调用关联或参考 Modbus 的 WaitPool，不同时维护两套响应等待。

使用 WebSocketClient 或 HttpService 对应升级/插件路径，核实 URL、协议、文本/二进制、帧与完整消息的区别。不要把一个帧必然看成完整业务消息；大消息和流式接口按公开读取契约处理。

持续接收和调用位置 ReadAsync 的所有权需统一，不能并行消费同一接收流。回调内存不跨生命周期保存，关闭处理取消挂起接收。TLS 按真实信任链验证。验证双向消息、主动关闭和取消。

## Socket.IO

客户端入口 SocketIoClient，选项 SocketIoOption，配置扩展 SetSocketIoOption。区分 Engine.IO 版本、Socket.IO 命名空间和 HTTP 路径；轮询、WebSocket 和自动升级按对端配置。事件参数、二进制附件和 Ack 与普通 WebSocket 文本协议不同。

Pro 服务端按目标包核实 AddSocketIoService/UseSocketIoServer，先注册服务再接入 HTTP。自定义 DTO 为 SystemTextJsonSerializer 提供 JSON 元数据。用真实 Socket.IO 对端完成 emit/Ack 往返，记录对端实现和启用的传输方式。

## Hosting 与资料

开源集成使用 Hosting/AspNetCore 组件；统一 Pro 用 TSP_HOSTING/TSP_ASPNETCORE 并补宿主依赖。Generic Host 复用生命周期，ASP.NET Core 复用中间件管道和身份系统。测试宿主启动/停止时通信对象只启动和释放一次。

