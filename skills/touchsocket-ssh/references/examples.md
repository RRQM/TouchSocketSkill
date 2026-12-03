# 内置完整示例

以下代码与工程随本技能分发，不需要框架源码或外部文档。安装 .NET 10 SDK 后，在本技能目录运行下列命令；第一次运行会还原正常的 NuGet 依赖。每个工程在项目配置中固定自己的包基线，不要求已有业务项目升级到此版本。

可通过 `-p:TouchSocketSampleVersion=目标版本` 修改样板包版本；先构建验证 API 差异。实际项目保留原目标框架和中央包管理；需要旧框架时调整不受支持的等待/流 API。

## SSH 只读命令

包基线：`5.0.0-beta.328`。编译与运行需有效 Pro 授权；首次构建生成 TouchSocketPro.props 后在本机填写许可证及要求的应用名，再重新构建。不要分发真实许可证；Debug 编译不等于允许无授权运行。

编译与运行均需有效 Pro 授权：首次构建会生成 TouchSocketPro.props，在本机填写许可证及要求的应用名后重新构建，不将真实许可证提交或分发。维护验证器默认将此项标记为未验证，可用 --pro-props FILE 提供本机配置进行构建；不自动连接。手动运行前提供 TOUCHSOCKET_SSH_HOST、TOUCHSOCKET_SSH_USER、TOUCHSOCKET_SSH_PASSWORD。需要主机指纹固定时按本包 SSH 信任策略说明核实支持范围。

```powershell
dotnet build assets/ssh-command/Demo.csproj -c Release
```

成功运行标记：`SSH_COMMAND_PASS`。构建通过只表示编译成功，不代表认证、授权或远端互通通过。

完整项目：[Demo.csproj](../assets/ssh-command/Demo.csproj)。依赖及编译配置：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TouchSocketSampleVersion Condition="'$(TouchSocketSampleVersion)' == ''">5.0.0-beta.328</TouchSocketSampleVersion>
    <LangVersion>14.0</LangVersion>
    <DefineConstants>$(DefineConstants);TSP_SSH</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="TouchSocketPro" Version="$(TouchSocketSampleVersion)" />
    <PackageReference Include="Microsoft.Bcl.Cryptography" Version="10.0.11" />
    <PackageReference Include="BouncyCastle.Cryptography" Version="2.7.0" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/ssh-command/Program.cs)；可复制到目标消费工程：

```csharp
using System.Text;
using TouchSocket.Core;
using TouchSocket.Ssh;
using TouchSocket.Sockets;

// 仅在已获得目标主机访问授权并具备 Pro 编译与运行授权时手动运行。
static string Required(string name) => Environment.GetEnvironmentVariable(name)
    ?? throw new InvalidOperationException($"Set {name} in your environment");

var host = Required("TOUCHSOCKET_SSH_HOST");
var user = Required("TOUCHSOCKET_SSH_USER");
var password = Required("TOUCHSOCKET_SSH_PASSWORD");
using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
using var client = new SshClient();
await client.SetupAsync(new TouchSocketConfig().SetRemoteIPHost(host)
    .SetSshClientOption(new SshClientOption { UserName = user, Password = password }));
await client.ConnectAsync(deadline.Token);
try
{
    var result = await client.ExecuteCommandAsync("echo TouchSocket");
    var output = Encoding.UTF8.GetString(result.StandardOutput.Span).Trim();
    if (result.ExitStatus != 0 || output != "TouchSocket")
        throw new IOException($"Command failed with exit status {result.ExitStatus}");
    Console.WriteLine("SSH_COMMAND_PASS");
}
finally { await client.CloseAsync("Demo completed"); }
```

### ServerRecipe.cs

[内置文件](../assets/ssh-command/ServerRecipe.cs)；可复制到目标消费工程：

```csharp
using System.Security.Cryptography;
using System.Text;
using TouchSocket.Core;
using TouchSocket.Ssh;
using TouchSocket.Sockets;

internal static class ServerRecipe
{
    // 此方法不由 Main 自动调用；目录、身份及主机私钥由调用者在本机配置。
    public static async Task ServeAsync(string rootDirectory, string userName, string password, string pemPath,
        CancellationToken cancellationToken)
    {
        using var hostKey = RSA.Create();
        hostKey.ImportFromPem(await File.ReadAllTextAsync(pemPath, cancellationToken));
        using var service = new SshService();
        await service.SetupAsync(new TouchSocketConfig().SetListenIPHosts("127.0.0.1:2222")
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
        try { await Task.Delay(Timeout.Infinite, cancellationToken); }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        finally { await service.StopAsync(); }
    }
}
```

### SftpRecipes.cs

[内置文件](../assets/ssh-command/SftpRecipes.cs)；可复制到目标消费工程：

```csharp
using TouchSocket.Ssh;

// 对已认证的客户端调用；只在用户指定的文件操作范围内移植这些方法。
internal static class SftpRecipes
{
    public static async Task UploadAsync(SshClient client, string localPath, string remotePath)
    {
        await using var source = File.OpenRead(localPath);
        var result = await client.UploadFileAsync(new SshFileOperator
        { Stream = source, Path = remotePath, Overwrite = false, Resume = false, MaxSpeed = 1024 * 1024 });
        if (!result.IsSuccess) throw new IOException(result.Message);
    }

    public static async Task DownloadAsync(SshClient client, string remotePath, string localPath)
    {
        await using var destination = new FileStream(localPath, FileMode.CreateNew, FileAccess.Write);
        var result = await client.DownloadFileAsync(new SshFileOperator
        { Stream = destination, Path = remotePath, Resume = false, MaxSpeed = 1024 * 1024 });
        if (!result.IsSuccess) throw new IOException(result.Message);
    }
}
```
