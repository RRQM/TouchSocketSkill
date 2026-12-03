# 内置完整示例

以下代码与工程随本技能分发，不需要框架源码或外部文档。安装 .NET 10 SDK 后，在本技能目录运行下列命令；第一次运行会还原正常的 NuGet 依赖。每个工程在项目配置中固定自己的包基线，不要求已有业务项目升级到此版本。

可通过 `-p:TouchSocketSampleVersion=目标版本` 修改样板包版本；先构建验证 API 差异。实际项目保留原目标框架和中央包管理；需要旧框架时调整不受支持的等待/流 API。

## 配置、DI 与日志

包基线：`5.0.0-beta.310`。

在随机回环端口启动并停止服务；容器拥有其注册的日志提供器。

```powershell
dotnet run --project assets/configuration/Demo.csproj -c Release
```

成功标记：`CONFIGURATION_PASS`。

完整项目：[Demo.csproj](../assets/configuration/Demo.csproj)。依赖及编译配置：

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
    <PackageReference Include="TouchSocket" Version="$(TouchSocketSampleVersion)" />
  </ItemGroup>
</Project>
```

### Program.cs

[内置文件](../assets/configuration/Program.cs)；可复制到目标消费工程：

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TouchSocket.Core;
using TouchSocket.Sockets;

using var service = new TcpService();
await service.SetupAsync(new TouchSocketConfig()
    .SetListenIPHosts("127.0.0.1:0")
    .ConfigureContainer(services =>
    {
        services.AddConsoleLogger();
        services.AddSingleton<DeviceOptions>(new DeviceOptions("demo-device"));
    }));
using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
await service.StartAsync(deadline.Token);
service.Logger.LogInformation("Listening with project-owned configuration");
await service.StopAsync();
Console.WriteLine("CONFIGURATION_PASS");

public sealed record DeviceOptions(string Name);
```
