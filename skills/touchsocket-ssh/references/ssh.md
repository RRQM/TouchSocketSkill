# SSH 实现

## 连接与认证

普通入口 SshClient，使用 TouchSocketConfig.SetRemoteIPHost 与 SetSshClientOption(new SshClientOption ...) 配置，SetupAsync 后 ConnectAsync。常用选项 UserName、Password、PrivateKeyFilePath、PrivateKeyPassPhrase、ConnectionTimeout、TextEncoding，从实际包核实支持范围。

登录成功与服务器身份信任是不同检查。需要已知主机或指纹固定时先确认目标 API 真正支持的方式；不要编造 HostKeyReceived 回调或宣称仅算法协商就等于验证了预期服务器。所需信任策略缺少公开入口时明确实现缺口，不能添加“接受全部”的校验冒充支持。

凭据从既有配置/环境或用户本机输入读取，不写入样板、不打印，不把 SSH 标识软件字符串当作主机密钥。

## 命令与 Shell

ExecuteCommandAsync 返回 SshCommandResult，读取 StandardOutput、StandardError 和 ExitStatus；输出为字节时按约定 TextEncoding 解码。非零退出、标准错误和通道失败分别处理，不能只看客户端无异常。

OpenShellAsync 使用 SshShellOption，成功后取得 SshShellSession，按真实结果模型检查后读写。明确伪终端和编码，循环接收遵循取消，结束调用 CloseAsync 并释放。不能把一次读取视为完整命令输出。

最小验证先执行用户范围内的只读 echo 类命令，核对唯一输出及退出状态；业务涉及副作用命令时按原授权执行，不因为可连接就自动执行部署或删除。

## 文件与目录

SshFileOperator 的 Stream 在上传为源、下载为目标；Path 为远程目的/来源。明确 Overwrite、Resume、MaxSpeed、ProgressChanged 的实际语义，保留流到异步传输完成。目标文件已有内容时先按用户需求决定覆盖/续传，不从示例默认值推断。

目录操作 ListDirectoryAsync、CreateDirectoryAsync、RenameAsync 等按公开扩展核实。测试在约定临时目录上传、下载并比较长度/哈希，只清理本次创建的文件，不递归清理未确认范围。

## 服务端

SshService、SshServiceOption 配置监听、认证、持久 HostKey、命令执行器及所需 SFTP 子系统。不要每次启动生成新主机密钥导致客户端信任失效；不要将演示 CommandExecutor 误当成真实系统 shell。

以下片段接收用户确定的 rootDirectory、userName、password、pemPath，命名空间为 TouchSocket.Core、TouchSocket.Sockets、TouchSocket.Ssh、System.Security.Cryptography、System.Text。HostKey 从本机密钥配置读取，保持到服务释放后；命令只开放明确的只读演示，不执行任意系统 shell：

```csharp
using var hostKey = RSA.Create();
hostKey.ImportFromPem(await File.ReadAllTextAsync(pemPath, cancellationToken));
using var service = new SshService();
await service.SetupAsync(new TouchSocketConfig()
    .SetListenIPHosts("127.0.0.1:2222")
    .SetSshServiceOption(options =>
    {
        options.HostKey = hostKey;
        options.UserName = userName;
        options.Password = password;
        options.CommandExecutor = (command, token) => Task.FromResult(new SshCommandResult
        {
            Command = Encoding.UTF8.GetBytes(command),
            StandardOutput = command == "echo TouchSocket" ? Encoding.UTF8.GetBytes("TouchSocket") : Array.Empty<byte>(),
            ExitStatus = command == "echo TouchSocket" ? 0 : 1
        });
    })
    .ConfigurePlugins(plugins => plugins.UseSshSftp(rootDirectory)));
await service.StartAsync(cancellationToken);
// 应用停止时 await service.StopAsync()；SFTP 根目录由用户授权范围确定。
```

完整上传/下载方法随 [内置代码](examples.md) 分发，保持流到任务结束且默认不覆盖目标；命令工程 Main 仅执行只读 echo，不自动调用文件方法。

先验证正常/错误认证，再验证命令退出、流取消和文件完整性。与 OpenSSH 等外部实现的互通需实际运行，不能用自带两端回环代替。支持算法按包公开列表，不因协商失败无条件降级全部算法。

