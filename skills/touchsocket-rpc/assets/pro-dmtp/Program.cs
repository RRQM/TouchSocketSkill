using Microsoft.Extensions.DependencyInjection;
using TouchSocket.Core;
using TouchSocket.Dmtp;
using TouchSocket.Dmtp.Rpc;
using TouchSocket.Rpc;
using TouchSocket.Sockets;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
using var listener = new MemoryTransportListener();
var token = Guid.NewGuid().ToString("N");
await using var server = new DmtpServer(listener) { VerifyToken = token };
server.Services.AddRpcStore(store => store.RegisterServer<Calculator>());
server.PluginManager.UseDmtpRpc();
await using var client = new DmtpClient(listener.CreateConnector()) { VerifyToken = token };
client.Services.AddRpcStore(store => store.RegisterServer<Calculator>());
client.PluginManager.UseDmtpRpc();
await server.StartAsync(deadline.Token);
try
{
    await client.ConnectAsync(deadline.Token);
    DmtpSessionClient session;
    while (!server.TryGetClient(client.Id, out session)) await Task.Delay(10, deadline.Token);
    var option = new InvokeOption { Token = deadline.Token };
    var forward = await client.GetDmtpRpcActor().InvokeAsync("Add", typeof(int), option, 40, 2);
    var reverse = await session.GetDmtpRpcActor().InvokeAsync("Add", typeof(int), option, 10, 20);
    if (!Equals(forward, 42) || !Equals(reverse, 30)) throw new InvalidDataException("Bidirectional RPC mismatch");
    await client.CloseAsync("Demo complete", deadline.Token);
    Console.WriteLine("PRO_DMTP_PASS");
}
finally { await server.StopAsync(); }

public sealed class Calculator : SingletonRpcServer
{
    [DmtpRpc(MethodInvoke = true)]
    public int Add(int left, int right) => left + right;
}
