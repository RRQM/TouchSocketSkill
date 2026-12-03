---
name: touchsocket-web
description: 使用 TouchSocket 实现 HTTP、WebSocket、WebAPI、Socket.IO 及 Web 宿主集成。适用于路由、参数绑定、实时推送、事件与鉴权；跨协议远程调用契约使用 RPC 专项。
---

# Web 通信

先确定用户需要普通 HTTP、业务方法映射、WebSocket 消息还是 Socket.IO 事件；浏览器要求和现有服务协议优先。读 [入口与实现](references/web.md)，按目标包签名选择普通配置型组件或通用 HttpServer，不能混用生命周期。

开源分别使用 TouchSocket.Http、TouchSocket.WebApi、TouchSocket.WebApi.Swagger、TouchSocket.SocketIo；统一 Pro 只引用 TouchSocketPro 并开启 TSP_HTTP、TSP_WEBAPI、TSP_WEBAPI_SWAGGER、TSP_SOCKETIO 等所需模块。独立 Socket.IO 服务端能力按分发核实，不推断所有客户端包都带完整服务端。

交付必要安装、配置、处理器、启动和测试调用。既有 ASP.NET Core 项目复用其 DI、日志、鉴权和监听端口，按已有宿主扩展；不自动换成独立 HttpService。

验证实际状态码、正文/DTO、消息或 Ack，而非仅验证连接；检查当前改动涉及的拒绝访问、未匹配路由、取消和停机。生成代理或改 RPC 契约时再核实相应生成规则。

## 内置代码

按需读取 [完整代码与可运行工程](references/examples.md)。代码、项目文件、依赖和执行命令全部随包提供；无需下载框架源码或跳转外部文档。已有工程只移植当前需要的部分。

## Pro 专业组件

[Pro HTTP 与 Socket.IO](references/pro-http.md)、[ASP.NET Core 协议宿主](references/pro-hosting.md) 随技能提供。新通用宿主使用构造参数及直接属性；普通配置型组件沿用 SetupAsync。统一引用 TouchSocketPro、启用需要的 TSP_*，不能混装重复定义同名通信类型的开源 DLL。
