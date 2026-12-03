# 参考 Modbus 的 WaitPool

## 内置实现

本技能将 Modbus 的事务关联、pending 复用、并发门限、业务匹配、关闭取消与复用竞争规则提炼成完整命令通道，代码与验证入口已经随技能附带。发送前登记、按号完成及 finally 归还的片段直接见下文和内置示例，无需取得框架源码或另一个测试仓库。

## 带事务号的命令通道

1. 连接级创建 WaitHandlePool<TPending>，TPending 是实现 IWaitHandle 的引用类型，Sign 与线上的事务字段一致。配置有限在途数量和待处理对象池，不使用无限挂起请求。
2. **先登记再发送**：取得等待项及 Sign，记录站号、功能码、期待长度等，完成请求编码，再 await 发送。立即到达的响应也必须能匹配；发送失败同样释放等待项和并发名额。
3. 在真实接收路径解析并校验完整帧，再按 Sign 查找当前等待。比对站号、功能码、响应类型与必要字段。主动上报、未知或过期 Sign 不完成其他请求。
4. 如需要先检查 PendingData 再 Set，在同一同步边界内保护查找、完成与 Dispose/复用。Modbus 的细粒度实现还会重新确认字典仍指向同一个等待项且 Status 为 Default；不能拿缓存的旧等待项引用跨越回收。
5. await WaitAsync(cancellationToken)，检查状态（目标包可用 ThrowIfNotRunning）；只有成功后读取 CompletedData。ValueTask 只 await 一次，不为多个观察者反复等待同一个被复用的 source。
6. finally 归还等待项、清空 pending 对请求/响应的引用、归还对象池和门限。读取/复制消费者所需结果后才能回收 pending；不能把可复用对象返回后立即清空。

精确核实目标包 API。当前池等待项用 Dispose 移除登记并复用，不编造 Destroy/SetRun 等旧方法；不要因为 XML 注释说 Set 后移除就省略 finally。CancelAll 可取消并移除登记，但不证明所有等待项都走正常回池路径。

## 超时、断线与迟到

WaitAsync 的取消令牌负责截止/取消，目标 API 未提供 timeout 参数时不猜重载。已有操作截止令牌直接传递；只在确有独立截止语义时创建 CTS，不为每个请求再叠加多份 linked CTS。连接关闭取消等待池，排队请求醒来后检查已关闭状态。

序号范围与线上的位数一致；不能把 int 自动号截断为 ushort 后继续假设唯一。环绕时跳过仍在途编号只能避免在途冲突，无法识别任意迟到的已结束旧请求。按规约采用会话代际、隔离窗口或到上限重连；样板在一个连接代际内不复用序号。

无事务号或忽略事务号的协议，只允许一个在途请求，并按站号/功能码验证。请求发出后取消/超时，迟到回复可能看起来等于下一次请求：参考新 ModbusMaster 的 RTU/IgnoreTransactionId 路径，终止并重建通道，或使用协议能证明有效的重新同步方案。仅加 SemaphoreSlim 不能消除此风险。

断线关闭所有在途与排队调用。完成、取消、Dispose 和新请求登记的锁顺序一致；关闭后拒绝新登记，等待调用退出再释放门限等共享资源，不在请求的 finally 还要 Release 时先 Dispose 门限。

## 分配预算

WaitPool 复用 AsyncWaitData，PendingRequest 也可池化；它并不保证整个请求 0 B/op。字典节点、ConcurrentStack、取消注册、真正挂起的 async 状态、响应模型和转 Task 都可能分配。分开测量预热后同步完成、真实异步完成和错误路径，不把仅同步完成的数据当成网络往返结果。

用户已明确 WaitPool 要求时不使用 ConcurrentDictionary<int, TaskCompletionSource<...>> 重新实现等待。适配到已有框架 RPC/MQTT 调用体系时复用其等待关联，不再叠加第二层事务池。
