# 内置完整示例

以下代码与工程随本技能分发，不需要框架源码或外部文档。安装 .NET 10 SDK 后，在本技能目录运行下列命令；第一次运行会还原正常的 NuGet 依赖。每个工程在项目配置中固定自己的包基线，不要求已有业务项目升级到此版本。

可通过 `-p:TouchSocketSampleVersion=目标版本` 修改样板包版本；先构建验证 API 差异。实际项目保留原目标框架和中央包管理；需要旧框架时调整不受支持的等待/流 API。

## Pro SMB 共享目录客户端

包基线：`5.0.0-beta.328`。编译与运行需有效 Pro 授权；首次构建生成 TouchSocketPro.props 后在本机填写许可证及要求的应用名，再重新构建。不要分发真实许可证；Debug 编译不等于允许无授权运行。

手动设置 TOUCHSOCKET_SMB_HOST、USER、PASSWORD、SHARE（均带 TOUCHSOCKET_SMB_ 前缀），可选 DOMAIN、DIRECTORY。只读列目录，不连接默认远端。

```powershell
dotnet build assets/smb-client/Demo.csproj -c Release
```

成功运行标记：`PRO_SMB_PASS`。构建通过只表示编译成功，不代表认证、授权或远端互通通过。

完整项目：[Demo.csproj](../assets/smb-client/Demo.csproj)。依赖及编译配置：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TouchSocketSampleVersion Condition="'$(TouchSocketSampleVersion)' == ''">5.0.0-beta.328</TouchSocketSampleVersion>
    <LangVersion>14.0</LangVersion>
    <DefineConstants>$(DefineConstants);TSP_SMB</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="TouchSocketPro" Version="$(TouchSocketSampleVersion)" />
  </ItemGroup>
</Project>
```

### FileRecipes.cs

[内置文件](../assets/smb-client/FileRecipes.cs)；可复制到目标消费工程：

```csharp
using TouchSocket.Smb;

internal static class FileRecipes
{
    public static async Task UploadAsync(SmbClient client, string localPath, string remotePath)
    {
        await using var source = File.OpenRead(localPath);
        var result = await client.UploadFileAsync(new SmbFileOperator { Stream = source, Path = remotePath, Overwrite = false });
        if (!result.IsSuccess) throw new IOException(result.Message);
    }

    public static async Task DownloadAsync(SmbClient client, string remotePath, string localPath)
    {
        await using var destination = new FileStream(localPath, FileMode.CreateNew, FileAccess.Write);
        var result = await client.DownloadFileAsync(new SmbFileOperator { Stream = destination, Path = remotePath });
        if (!result.IsSuccess) throw new IOException(result.Message);
    }
}
```

### Program.cs

[内置文件](../assets/smb-client/Program.cs)；可复制到目标消费工程：

```csharp
using TouchSocket.Core;
using TouchSocket.Smb;
using TouchSocket.Sockets;

// 手动运行，需要目标共享的访问授权和合法 Pro 授权；不自动写远端文件。
static string Required(string name) => Environment.GetEnvironmentVariable(name)
    ?? throw new InvalidOperationException($"Set {name}");
using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
using var client = new SmbClient();
await client.SetupAsync(new TouchSocketConfig().SetRemoteIPHost(Required("TOUCHSOCKET_SMB_HOST"))
    .SetSmbClientOption(options =>
    {
        options.DomainName = Environment.GetEnvironmentVariable("TOUCHSOCKET_SMB_DOMAIN") ?? "";
        options.UserName = Required("TOUCHSOCKET_SMB_USER");
        options.Password = Required("TOUCHSOCKET_SMB_PASSWORD");
        options.ShareName = Required("TOUCHSOCKET_SMB_SHARE");
    }));
await client.ConnectAsync(deadline.Token);
try
{
    var directory = Environment.GetEnvironmentVariable("TOUCHSOCKET_SMB_DIRECTORY") ?? "";
    var result = await client.ListDirectoryAsync(directory);
    if (!result.IsSuccess) throw new IOException(result.Message);
    foreach (var entry in result.Value) Console.WriteLine(entry.Name);
    Console.WriteLine("PRO_SMB_PASS");
}
finally { await client.CloseAsync("Demo complete", CancellationToken.None); }
```

## Pro SMB 只读共享双端

包基线：`5.0.0-beta.328`。编译与运行需有效 Pro 授权；首次构建生成 TouchSocketPro.props 后在本机填写许可证及要求的应用名，再重新构建。不要分发真实许可证；Debug 编译不等于允许无授权运行。

唯一临时空目录与随机回环凭据，服务端禁写，客户端验证目录访问，退出只删除自己的空目录。

```powershell
dotnet run --project assets/smb-loopback/Demo.csproj -c Release
```

成功标记：`PRO_SMB_LOOPBACK_PASS`。

完整项目：[Demo.csproj](../assets/smb-loopback/Demo.csproj)。依赖及编译配置：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TouchSocketSampleVersion Condition="'$(TouchSocketSampleVersion)' == ''">5.0.0-beta.328</TouchSocketSampleVersion>
    <LangVersion>14.0</LangVersion>
    <DefineConstants>$(DefineConstants);TSP_SMB</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="TouchSocketPro" Version="$(TouchSocketSampleVersion)" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/smb-loopback/Program.cs)；可复制到目标消费工程：

```csharp
using System.Net;
using System.Security.Cryptography;
using TouchSocket.Core;
using TouchSocket.Smb;
using TouchSocket.Sockets;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
var root = Path.Combine(Path.GetTempPath(), $"tsp-smb-{Guid.NewGuid():N}");
Directory.CreateDirectory(root);
// 独立回环身份，不连接外部共享，不把演示凭据当生产认证。
var user = "skill-demo";
var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
using var service = new SmbService();
try
{
    await service.SetupAsync(new TouchSocketConfig().SetListenIPHosts("127.0.0.1:0")
        .SetSmbServiceOption(new SmbServiceOption { ServerName = "SkillSmb", EnableWrite = false })
        .ConfigurePlugins(plugins => plugins.AddSmbConnectingPlugin((_, e) =>
        {
            e.IsPermitOperation = e.UserName == user && e.VerifyPassword(password);
            return e.InvokeNext();
        })));
    if (!service.AddShare("demo", root).IsSuccess) throw new IOException("Share registration failed");
    await service.StartAsync(deadline.Token);
    var port = ((IPEndPoint)service.Monitors.Single().Socket.LocalEndPoint!).Port;
    using var client = new SmbClient();
    await client.SetupAsync(new TouchSocketConfig().SetRemoteIPHost($"127.0.0.1:{port}")
        .SetSmbClientOption(options =>
        { options.UserName = user; options.Password = password; options.ShareName = "demo"; }));
    await client.ConnectAsync(deadline.Token);
    var entries = await client.ListDirectoryAsync("");
    if (!entries.IsSuccess) throw new IOException(entries.Message);
    await client.CloseAsync("Demo complete", CancellationToken.None);
    Console.WriteLine("PRO_SMB_LOOPBACK_PASS");
}
finally
{
    await service.StopAsync();
    // 仅删自己创建的空目录，非递归；有残留时保留现场并报告。
    Directory.Delete(root, false);
}
```
