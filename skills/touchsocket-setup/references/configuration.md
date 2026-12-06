# 配置与宿主

| 入口 | 配置与生命周期 |
| --- | --- |
| TcpClient/TcpService、UdpSession、SerialPortClient、NamedPipe、普通协议组件 | TouchSocketConfig、SetupAsync，再 ConnectAsync/StartAsync |
| Pipeline、DmtpClient/DmtpServer、HttpServer、MqttClient/MqttServer 等新宿主 | 构造参数给连接器/监听器，启动前配置直接属性、Services、PluginManager |
| TransportConnection、连接器/监听器 | 必需地址或依赖用构造参数，可选配置直接属性；StartAsync 时绑定、ConnectAsync/AcceptAsync 与释放，不伪造 SetupAsync 或 KCP/UDP 选项对象 |
| Generic Host / ASP.NET Core | 注册服务并由宿主管理生命周期，不额外启动同端口服务 |

先核对具体类型签名。同一命名空间的不同入口也可能采用不同配置模型，不机械替换类名。

## 普通组件

地址使用入口对应的 SetListenIPHosts/SetRemoteIPHost；适配器工厂为连接建立独立解析状态。ConfigureContainer 注册依赖，ConfigurePlugins 注册插件，协议 option 仅放协议行为。

自定义配置可用 DependencyProperty<T> 和 GeneratorProperty 生成扩展，不手写重复 Get/Set；新宿主使用其直接属性，不为统一风格绕回 TouchSocketConfig。

## 日志和 DI

公共设施基于 Microsoft.Extensions。日志扩展通常需 using Microsoft.Extensions.Logging，容器扩展需 using Microsoft.Extensions.DependencyInjection。先核实扩展命名空间和依赖，不因缺少 using 引入整个日志框架。

独立程序可按实际包直接注册 AddConsoleLogger/AddFileLogger/AddEasyLogger；已有宿主复用其 ILoggerFactory、过滤、配置与 scope。外部 provider 由宿主拥有，通信对象不重复构建或释放它。先注册 RPC 契约与服务，再构建 provider，避免中途 BuildServiceProvider 产生第二套单例。

插件按真实调用链约定传递，明确中断时才停止；连接前完成配置，运行时属性按公开契约修改。

## 应用集成

开源选 TouchSocket.Hosting / TouchSocket.AspNetCore；统一 Pro 选 TSP_HOSTING/TSP_ASPNETCORE 及外部依赖。在现有应用增量注册，保留用户鉴权、日志和后台任务。

结束时取消业务、停止接入、等待处理退出并释放资源。明确连接、后台轮询和外部 provider 的拥有者；断线和取消应结束挂起请求。单文件、裁剪、AOT 只有真实发布并运行后才算验证通过。
