# 内置完整示例

以下代码与工程随本技能分发，不需要框架源码或外部文档。安装 .NET 10 SDK 后，在本技能目录运行下列命令；第一次运行会还原正常的 NuGet 依赖。每个工程在项目配置中固定自己的包基线，不要求已有业务项目升级到此版本。

可通过 `-p:TouchSocketSampleVersion=目标版本` 修改样板包版本；先构建验证 API 差异。实际项目保留原目标框架和中央包管理；需要旧框架时调整不受支持的等待/流 API。

## Redis 服务端与客户端

包基线：`5.0.0-beta.310`。

使用唯一键验证 SET、GET、EXPIRE，并只清理自己创建的键。

```powershell
dotnet run --project assets/redis-loopback/Demo.csproj -c Release
```

成功标记：`REDIS_LOOPBACK_PASS`。

完整项目：[Demo.csproj](../assets/redis-loopback/Demo.csproj)。依赖及编译配置：

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TouchSocketSampleVersion Condition="'$(TouchSocketSampleVersion)' == ''">5.0.0-beta.310</TouchSocketSampleVersion>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="TouchSocket.Redis" Version="$(TouchSocketSampleVersion)" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/redis-loopback/Program.cs)；可复制到目标消费工程：

```csharp
using System.Net;
using TouchSocket.Core;
using TouchSocket.Redis;
using TouchSocket.Sockets;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
using var service = new RedisService();
await service.SetupAsync(new TouchSocketConfig().SetListenIPHosts("127.0.0.1:0"));
await service.StartAsync(deadline.Token);
try
{
    var port = ((IPEndPoint)service.Monitors.Single().Socket.LocalEndPoint!).Port;
    using var client = new RedisClient();
    await client.SetupAsync(new TouchSocketConfig().SetRemoteIPHost($"127.0.0.1:{port}"));
    await client.ConnectAsync(deadline.Token);
    var key = $"skill:{Guid.NewGuid():N}";
    try
    {
        if (!await client.StringSetAsync(key, "hello", deadline.Token)) throw new InvalidOperationException("SET failed");
        if (await client.StringGetAsync(key, deadline.Token) != "hello") throw new InvalidDataException("GET mismatch");
        if (!await client.ExpireAsync(key, 30, deadline.Token)) throw new InvalidOperationException("EXPIRE failed");
    }
    finally
    {
        // 只删除本次创建的键。
        await client.KeyDeleteAsync(key, CancellationToken.None);
        await client.CloseAsync("Demo completed");
    }
    Console.WriteLine("REDIS_LOOPBACK_PASS");
}
finally { await service.StopAsync(); }
```
