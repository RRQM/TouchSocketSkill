# MQTT 实现流程

## 安装和连接

开源为 TouchSocket.Mqtt，命名空间 TouchSocket.Mqtt；统一 Pro 为 TSP_MQTT。沿用项目包管理，现代客户端普通入口为 MqttTcpClient，配置远端与 SetMqttConnectOptions。ClientId、用户名/密码、CleanStart/会话参数和协议版本按目标公开选项核实，不能凭 MQTTnet API 猜 TouchSocket 成员。

普通 MqttTcpService 通过配置监听地址启动 Broker。Pro 新 MqttClient/MqttServer 接收连接器/监听器并直接配置选项，不机械替换普通组件名。WebSocket 接入先确认目标包的插件与端点路径。

Pro 完整双端工程见 [内置代码](examples.md)。MqttClient 在 ConnectAsync 前设置 ConnectOptions 与 PluginManager，MqttServer 在启动前设置 MqttBroker、Services 与插件。IMqttServer 提供状态、Count/Clients、GetIds、TryGetClient 和 CloseClientAsync；PublishAsync(clientId, message, token) 定向发送给一个会话，不经过 Broker 主题订阅广播。ASP.NET Core 使用 AddMqttServer/UseMqtt，UseWebSockets 在前，mqtt 子协议必须匹配；宿主拥有服务生命周期。

完成 MQTT 握手后检查连接返回结果/拒绝原因，才开始订阅或发布。TLS、认证失败和协议不匹配分别定位。

## 收发闭环

自定义设备二进制 payload 可用 BytesPool writer/reader 编解码及 touchsocket-data-adapters 专项，保留 MQTT 自身分帧、主题和 QoS。业务命令确需等待时参考 Modbus 的 WaitPool，不与已有 MQTT RPC 调用关联重复。

1. 注册目标包的消息回调/主题处理器。回调内读取有效主题、载荷及元数据；二进制载荷不默认 UTF-8。
2. 按真实模型构造订阅消息，调用 SubscribeAsync 并检查 SubAck 对各项的结果，不把“调用未抛异常”看成全部主题获授权。
3. 订阅完成后发布到唯一测试主题，使用目标包的发布模型与 PublishAsync。消息包含关联 ID，校验主题、内容和接收数量。
4. MQTT Ack 只按对应 QoS 的协议语义判断，不证明下游业务完成。需要业务确认时另定义响应主题、超时、关联与幂等。
5. 结束时取消等待，按所选策略取消订阅/关闭客户端，停止自建 Broker 并释放资源。

不使用别人的保留主题做演示，不为测试清空现有 Broker。保留、离线队列、遗嘱和持久会话按任务配置，演示程序不要无意留下保留消息。

## 会话与可靠性

会话保留条件取决于 ClientId、清理/过期设置和 Broker 行为。重连后按实际会话恢复状态决定是否重订阅；订阅重复注册不能造成回调重复执行。QoS 重传可能带重复消息，业务去重与幂等独立实现。

Topic 通配符的订阅规则与发布主题不同，逐项校验。主题处理器中保持异步，不阻塞接收路径等待同连接下一条消息。限制待处理量与有效载荷，断线/取消结束挂起业务请求。

Broker 任务同时核对连接认证和主题发布/订阅权限。按需求实现会话、保留、遗嘱和持久化，不能默认内存 Broker 具备分布式集群或所有持久化特性。

## 验证

最小闭环包含订阅成功、发布和内容匹配。会话或 QoS 改动另测重连、重复消息、拒绝主题与取消。第三方互通记录实际 Broker/客户端和启用参数，不用同库回环宣称所有 Broker 兼容。

