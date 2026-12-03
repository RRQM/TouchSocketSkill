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
