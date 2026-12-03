using System.Net;
using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using TouchSocket.Core;
using TouchSocket.Http;
using TouchSocket.SocketIo;
using TouchSocket.Sockets;

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
var messages = Channel.CreateBounded<string>(1);
using var service = new HttpService();
await service.SetupAsync(new TouchSocketConfig().SetListenIPHosts("127.0.0.1:0")
    .ConfigureContainer(services => services.AddSocketIoService())
    .ConfigurePlugins(plugins =>
    {
        plugins.UseSocketIoServer(options => options.SetUrl("/socket.io/"));
        plugins.AddSocketIoReceivedPlugin(async (_, e) =>
        {
            if (e.Event == "hello")
            {
                if (!messages.Writer.TryWrite(e.GetValue<string>(0))) throw new IOException("Extra event");
                if (e.CanAck) await e.AckAsync(["ack-ok"], deadline.Token);
            }
            await e.InvokeNext();
        });
    }));
await service.StartAsync(deadline.Token);
try
{
    var port = ((IPEndPoint)service.Monitors.Single().Socket.LocalEndPoint!).Port;
    using var client = new SocketIoClient();
    await client.SetupAsync(new TouchSocketConfig().SetRemoteIPHost($"http://127.0.0.1:{port}/socket.io/")
        .SetSocketIoOption(options =>
        {
            options.EIO = EngineIoVersion.V4;
            options.Transport = EngineIoTransportType.Polling;
            options.AutoUpgrade = false;
        }));
    await client.ConnectAsync(deadline.Token);
    await client.EmitAsync("hello", ["TouchSocket"], deadline.Token);
    if (await messages.Reader.ReadAsync(deadline.Token) != "TouchSocket") throw new InvalidDataException("Socket.IO event mismatch");
    await client.CloseAsync("Demo complete", deadline.Token);
    Console.WriteLine("PRO_SOCKETIO_PASS");
}
finally { await service.StopAsync(); }
