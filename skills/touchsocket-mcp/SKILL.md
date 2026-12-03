---
name: touchsocket-mcp
description: 使用 TouchSocket 开发 MCP 客户端或服务端，提供工具、资源、提示模板，接入 Stdio、Streamable HTTP 或包支持的其他连接方式。用于应用代码开发，不用于配置 Codex 本身的连接器。
---

# MCP 应用开发

1. 确定客户端/服务端、对端 MCP 实现、部署和需要暴露的业务能力。读 [MCP 实现流程](references/mcp.md)。
2. 开源引用 TouchSocket.Mcp；统一 Pro 用 TouchSocketPro / TSP_MCP 并显式补 Microsoft.Extensions.AI.Abstractions。ASP.NET Core 场景再核实 TSP_ASPNETCORE、AspNetCore.App 和宿主要求。
3. 按目标包选择配置型 Stdio/HTTP 插件或直接属性 McpServer，不能混用 SetupAsync 与新宿主入口。
4. 注册工具/资源/提示模板、DI、JSON 元数据和业务访问范围，启动真实服务并完成初始化、发现、调用。
5. 验证方法结果、输入校验、取消/断线及停机清理。仅返回 HTTP 200 或能启动进程不算 MCP 调用成功。

用户只需调用已有 MCP 服务时实现相应客户端，不额外创建服务端或修改全局 AI 工具配置。本技能内置完整服务、客户端及工具定义代码。

## 内置代码

按需读取 [完整代码与可运行工程](references/examples.md)。代码、项目文件、依赖和执行命令全部随包提供；无需下载框架源码或跳转外部文档。已有工程只移植当前需要的部分。

## Pro 专业组件

[Pro McpClient/McpServer 与 ASP.NET Core 完整工程](references/examples.md) 随技能提供。新通用宿主使用构造参数及直接属性；普通配置型组件沿用 SetupAsync。统一引用 TouchSocketPro、启用需要的 TSP_*，不能混装重复定义同名通信类型的开源 DLL。
