# TouchSocket Skills

面向 TouchSocket / TouchSocketPro 用户的 15 个技能，覆盖组件选择、NuGet 引用、配置、实际通信、自定义协议、排错与迁移。总入口 `$touchsocket` 根据任务读取内置专项；专项也可以独立安装与调用。

## 技能划分

| 技能 | 负责的任务 |
| --- | --- |
| `touchsocket` | 总入口，识别任务并按需组合专项 |
| `touchsocket-start` | 入门、组件选择、第一次收发，包含完整 TCP 双端模板 |
| `touchsocket-setup` | NuGet、开源/Pro、模块、日志/DI、宿主、多项目类型共享 |
| `touchsocket-networking` | TCP/UDP/KCP/TLS、串口、NamedPipe、Pipeline、直接属性、分帧与请求响应 |
| `touchsocket-data-adapters` | BytesPool、低分配构建解析、适配器、IoT/PLC/上位机、Modbus 风格 WaitPool |
| `touchsocket-web` | HTTP、WebSocket、WebAPI、Socket.IO、Web 应用集成 |
| `touchsocket-rpc` | RPC、DMTP、JSON/XML/MQTT RPC、代理、序列化、通道和文件 |
| `touchsocket-mqtt` | MQTT 客户端、Broker、主题、订阅发布、会话 |
| `touchsocket-industrial` | Modbus、S7、PLC Bridge、HSMS/SECS-II |
| `touchsocket-redis` | RESP 客户端、命令、认证和实现范围内的兼容服务端 |
| `touchsocket-ssh` | SSH 命令、Shell、SFTP 文件与服务端 |
| `touchsocket-smb` | Pro SMB 共享、认证、目录、文件与共享服务端 |
| `touchsocket-mcp` | MCP 工具、资源、提示模板、客户端与服务端 |
| `touchsocket-troubleshoot` | 复现、定位、修复并验证已有问题 |
| `touchsocket-upgrade-5` | 现有项目的包、类型、配置及 API 迁移 |

专项的 SKILL.md 给出工作流程，references 按需提供实际入口、依赖、配置及验证。内置代码片段和可运行工程，不依赖官网、框架源码检出或开发者本机目录；不会为简单任务加载全部技能。

## Pro 组件

专业功能按用途分配到各专项，覆盖 27 个模块、49 项组件入口，详见 [Pro 组件覆盖表](references/pro-components.md)。新增 UnixSocket、HttpTransportClient、通用 McpClient/McpServer、ASP.NET Core MCP，以及 DMTP/MQTT/HTTP 服务接口均提供包内使用入口。

补入 Pro Pipeline、DMTP 双向 RPC、MQTT、Modbus 主从站、S7 服务端、PLC Bridge、SMB、HTTP/2、WebSocket 升级和 Socket.IO 服务端的完整样板；SSH/SFTP 与 DMTP 专业扩展提供可移植方法。新样板使用独立包基线，不要求现有项目统一升级。

## 安装

在工作目录克隆仓库，使用 Node.js 18 或更新版本执行安装脚本：

```powershell
git clone https://github.com/RRQM/TouchSocketSkill.git
cd TouchSocketSkill
node scripts/install-skills.mjs --list
node scripts/install-skills.mjs --all
```

默认安装到 CODEX_HOME 下的 skills，未设置时使用用户目录 `.codex/skills`。也可以指定位置：

```powershell
node scripts/install-skills.mjs --all --dest D:/MyCodex/skills
```

只安装总入口时，它自带全部专项文件供按需读取，无需另外安装才能读取。只安装某个专项时，它包含自己的资料，不依赖总入口或邻近技能：

```powershell
node scripts/install-skills.mjs --skill touchsocket
node scripts/install-skills.mjs --skill touchsocket-redis --skill touchsocket-mcp
```

`--all` 会安装总入口及 14 个可独立发现的专项。嵌套文件供总入口读取，不等于平台已单独注册该专项；需要 `$touchsocket-redis` 等独立调用时安装对应目录。

安装会先检查所有目标目录，已有目录时整次拒绝覆盖，保留本地定制。更新已有安装时先查看 Git/本地差异，可在临时目录生成新包后合并。不要将安装目标放进当前源码检出目录。安装不修改产品项目、NuGet 源或机器全局配置。

## 使用

```text
使用 $touchsocket，我要连接串口仪表，帮我选择组件、配置项目并完成一次实际读取。
```

```text
使用 $touchsocket-setup，检查现有解决方案，为 Pro 配置所需模块和共享通信类型。
```

```text
使用 $touchsocket-rpc，基于现有工程实现双向调用，检查超时、取消和重连后的 Actor。
```

```text
使用 $touchsocket-mcp，向现有 Web 应用增加一个只读 MCP 工具，复用原来的 DI 和鉴权。
```

```text
使用 $touchsocket-data-adapters，为物联网设备或 PLC 上位机实现自定义协议。
使用 BytesPool 完成低分配构建解析；命令等待参考 Modbus 使用 WaitPool，并报告实测 B/op。
```

```text
使用 $touchsocket-upgrade-5，将指定解决方案迁移到我要求的目标包，保留业务行为并记录验证结果。
```

下载后即可从内置代码起步。各专项的 `references/examples.md` 包含完整 C# 与项目配置，`assets/` 保存可直接构建的同一份工程；无需访问外部文档或提供框架源码。运行工程需要 .NET 10 SDK、正常 NuGet 还原；SSH 的编译与运行另需有效 Pro 授权，连接时还需主机凭据。示例使用已验证的包版本作为复现基线，不改变已有工程的目标版本。

例如进入已安装的 `touchsocket-redis` 目录执行：

```powershell
dotnet run --project assets/redis-loopback/Demo.csproj -c Release
```

它会自动启动本地服务、读写唯一测试键并清理退出，成功输出 `REDIS_LOOPBACK_PASS`。修改样板版本可追加 `-p:TouchSocketSampleVersion=目标版本`。

## 核心规则

- 开源组件 DLL 与统一 TouchSocketPro 源码包分别处理；后者按 TSP_* 启用模块，不沿用旧专业版分包安装清单。
- 普通组件使用 TouchSocketConfig/SetupAsync；通用传输入口只在构造时接收必需地址或依赖，可选配置直接属性，不添加 KCP/UDP 选项包装。直接属性与 KCP/UDP 样板使用 .349，其他样板保留各自基线。
- Pro 多项目确定唯一通信类型归属，下游通过项目引用共享；需要用户代理生成时再核实 TSP_DISABLED。
- 优先使用适配器、会话、插件、等待匹配和代理，解释框架如何完成用户任务，避免通用协议科普。
- 区分还原、编译、连接、消息、业务及授权结果；设备、第三方互通、AOT 和发布只报告实际验证范围。

## 维护与验证

`catalog/skills.json` 维护技能列表与 UI 元数据，`catalog/components.json` 维护组件、包与 Pro 模块，`catalog/pro-modules.json` 登记全部 Pro 模块的依赖和内置指导入口。修改后同步生成资料；现有 UI 文件中的其他字段会保留。

```powershell
node scripts/sync-catalog.mjs
node scripts/sync-catalog.mjs --check
node scripts/sync-examples.mjs
node scripts/sync-examples.mjs --check
node scripts/validate-skills.mjs
node --test tests/install-skills.test.mjs
```

结构校验检查总入口路由、专项独立性、包内资料链接和组件归属，并拒绝官网跳转、外部指导链接及框架源码目录依赖。技能 frontmatter 另使用 Codex skill-creator 的 quick_validate.py 检查。安装测试使用临时目录验证实际产物、单独安装、已有定制保护及非法输入。

入门模板运行验证使用本机实际可还原的包与 SDK：

```powershell
node scripts/verify-examples.mjs
node scripts/verify-first-message.mjs --version $touchSocketVersion --framework net10.0
node scripts/verify-data-adapters.mjs --version $touchSocketVersion --framework net10.0
```

必要时添加 `--nuget-config` 指定已有配置。验证器在临时目录创建两个消费工程，运行真实服务端/客户端、校验 UTF-8 回显及停止后端口释放，不修改当前业务项目。具体执行结果见 [验证记录](docs/validation.md)。

数据适配器验证器单独创建 Core 消费工程，检查多种 writer、分帧与 WaitPool 竞争，分别测量连续 typed pull、复用跨段 reader、接口装箱及同步/挂起等待。构建解析以实测稳态 0 B/op 为目标，完整异步通信不按数组池名称推断零分配。

`catalog/examples.json` 登记样板项目及基线；`sync-examples.mjs` 从内置 C# 生成代码片段和项目配置，校验模式防止两份代码漂移。`verify-examples.mjs` 先独立安装到临时目录，再构建并运行自动示例。Pro 工程默认缺授权时标记为未验证；可追加 `--pro-props FILE` 使用本机授权配置构建并运行闭环；远程 SSH/SMB 凭据示例只构建，不自动连接。也可用 `--configuration Debug --build-only` 检查 API 编译，明确不运行、不代表授权通过。安装器排除 bin/obj 等产物和本机 TouchSocketPro.props 授权配置。

目录布局保持根目录可安装为 touchsocket，专项位于 skills/，生成器与项目核对资料由总入口按需读取。遵循本仓库 [许可证](LICENSE)。
