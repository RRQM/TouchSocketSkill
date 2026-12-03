# 完整 TCP 回显

使用 [服务端模板](../assets/tcp-echo/server/Program.cs) 与 [客户端模板](../assets/tcp-echo/client/Program.cs)。面向支持 Task.WaitAsync、ReadLineAsync(CancellationToken) 的现代 .NET；旧框架按实际 API 调整等待方式，保留超时和释放。

在用户指定位置创建两个控制台，选择本机可用的 `$targetFramework`，安装已确定的同一个 `$touchSocketVersion`。覆盖 Program.cs 前确认它仍是新建空样板；已有业务工程只加入需要的代码。

```powershell
dotnet new console -n EchoServer --framework $targetFramework
dotnet new console -n EchoClient --framework $targetFramework
dotnet add EchoServer package TouchSocket --version $touchSocketVersion
dotnet add EchoClient package TouchSocket --version $touchSocketVersion
```

中央包管理项目用中央版本文件，不能照抄带版本命令。复制两个模板并分别构建工程。模板不依赖私有源码或许可证。

先运行 `dotnet run --project EchoServer -- 7789`，看到 TCP_READY 7789 后在另一终端执行 `dotnet run --project EchoClient -- 7789`。成功打印 ECHO 你好，TouchSocket 和 TCP_PASS，客户端退出。服务端按 Enter 停止，打印 TCP_STOPPED，最多运行五分钟。

自动测试可给服务端传端口 0，再从 READY 读取实际端口交给客户端，避免端口冲突。双方使用换行终止符适配器，业务发送不再拼换行；检查实际 UTF-8 正文，不能把一次接收长度当成消息边界。连不上先查 READY/地址/端口，超时再查适配器和发送内容。
