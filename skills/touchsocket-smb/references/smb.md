# SMB 操作与共享服务端

客户端完整工程见 [内置代码](examples.md)，统一 TouchSocketPro / TSP_SMB。域、用户、密码、共享名与路径各自明确；共享连接不是操作系统挂载盘，也不需要先映射盘符。

## 文件操作

在已经连接指定共享的 SmbClient 上，流的拥有者保留到异步任务完成。以下方法可直接放进项目，变量由调用方传入；using TouchSocket.Smb：

```csharp
static async Task UploadAsync(SmbClient client, string localPath, string remotePath)
{
    await using var source = File.OpenRead(localPath);
    var result = await client.UploadFileAsync(new SmbFileOperator
    {
        Stream = source,
        Path = remotePath,
        Overwrite = false
    });
    if (!result.IsSuccess) throw new IOException(result.Message);
}

static async Task DownloadAsync(SmbClient client, string remotePath, string localPath)
{
    // CreateNew 避免覆盖本地已有文件；续传应另行确定偏移和语义。
    await using var destination = new FileStream(localPath, FileMode.CreateNew, FileAccess.Write);
    var result = await client.DownloadFileAsync(new SmbFileOperator
    {
        Stream = destination,
        Path = remotePath
    });
    if (!result.IsSuccess) throw new IOException(result.Message);
}
```

ListSharesAsync 适用于服务器共享枚举；已有指定共享时直接连接，不强制先枚举 IPC$。切换共享使用 ConnectShareAsync；目录使用 ListDirectoryAsync，存在性与重命名分别使用 ExistsAsync/RenameAsync。写入范围来自任务，不从演示扩展到其他共享或递归删除。

## 服务端

SmbService 使用普通 TouchSocketConfig，SetSmbServiceOption、认证插件与 AddShare。以下片段接收调用者确定的 existingRoot、userName、password；目录事先存在，服务只绑定回环且禁写：

```csharp
using var service = new SmbService();
await service.SetupAsync(new TouchSocketConfig()
    .SetListenIPHosts("127.0.0.1:1445")
    .SetSmbServiceOption(new SmbServiceOption
    {
        ServerName = "AppFileShare", EnableWrite = false
    })
    .ConfigurePlugins(plugins => plugins.AddSmbConnectingPlugin((_, e) =>
    {
        e.IsPermitOperation = string.Equals(e.UserName, userName, StringComparison.OrdinalIgnoreCase)
            && e.VerifyPassword(password);
        return e.InvokeNext();
    })));
var added = service.AddShare("documents", existingRoot);
if (!added.IsSuccess) throw new IOException(added.Message);
await service.StartAsync(cancellationToken);
// 保持服务存活至应用停止，退出时 await service.StopAsync()。
```

使用 TouchSocket.Core、TouchSocket.Sockets、TouchSocket.Smb 命名空间。共享根目录限定在用户授权目录；真实网络部署复用应用的认证与访问策略。协议协商、认证、共享连接、目录访问、文件完整性分别验证；不为兼容未知对端无条件启用 SMB1，不从本地双端推断所有 SMB 方言、签名及加密能力。
