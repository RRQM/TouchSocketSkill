# 自定义组件、插件与配置

可复用设备客户端应公开业务命令/结果，优先沿用合适的基类与会话模型。普通 TCP 组件可基于 TcpClientBase，确需完整 ITcpClient 面时用 TcpClient；不要为了遵循风格强制改写用户现有简单客户端。

普通服务可使用 TcpService<TSessionClient> 及自定义会话；连接级状态属于会话。新协议宿主则沿用 TransportServerBase 等对应扩展点，不把普通 SetupAsync 基类约定套到新宿主。

现有 I*ReceivedPlugin、连接/断开插件按实际接口实现，通过插件管理器注册；先确认拦截、调用链和释放责任，避免重复继续执行。插件方法签名与生成器要求从目标包核实，不凭老教程手写调用桥。

配置型组件的 option 只放协议行为，基础地址、日志、容器仍走 TouchSocketConfig。使用 DependencyProperty<T> 与 GeneratorProperty 前查看对应 partial/生成方法约定，生成器已有的 Get/Set 不再手写。新宿主的直接属性遵循其停止状态配置约束。

出站报文可实现 IBytesBuilder，通过 IBytesWriter 写入；长度、端序与接收模型一致。不要默认采用额外返回 byte[] 的 Build 方法增加分配。改源生成输入时同时构建消费工程，检查生成输出而不修改 obj。编解码和等待匹配从本包内置片段起步，按消费项目的真实引用和编译诊断适配。
