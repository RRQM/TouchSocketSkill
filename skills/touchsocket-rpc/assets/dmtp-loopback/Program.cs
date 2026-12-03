using System.Net;
using Microsoft.Extensions.DependencyInjection;
using TouchSocket.Core;
using TouchSocket.Dmtp;
using TouchSocket.Dmtp.Rpc;
using TouchSocket.Rpc;
using TouchSocket.Sockets;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
using var service = new TcpDmtpService();
await service.SetupAsync(new TouchSocketConfig().SetListenIPHosts("127.0.0.1:0")
    .ConfigureContainer(services => services.AddRpcStore(store => store.RegisterServer<Calculator>()))
    .ConfigurePlugins(plugins => plugins.UseDmtpRpc()));
await service.StartAsync(deadline.Token);
try
{
    var port = ((IPEndPoint)service.Monitors.Single().Socket.LocalEndPoint!).Port;
    using var client = new TcpDmtpClient();
    await client.SetupAsync(new TouchSocketConfig().SetRemoteIPHost($"127.0.0.1:{port}")
        .ConfigurePlugins(plugins => plugins.UseDmtpRpc()));
    await client.ConnectAsync(deadline.Token);
    var result = await client.GetDmtpRpcActor().InvokeTAsync<int>("Add", InvokeOption.WaitInvoke, 10, 20);
    if (result != 30) throw new InvalidDataException($"Unexpected RPC result: {result}");
    await client.CloseAsync("Demo completed");
    Console.WriteLine("DMTP_LOOPBACK_PASS");
}
finally { await service.StopAsync(); }

public sealed class Calculator : SingletonRpcServer
{
    [DmtpRpc(InvokeKey = "Add")]
    public int Add(int left, int right) => left + right;
}
