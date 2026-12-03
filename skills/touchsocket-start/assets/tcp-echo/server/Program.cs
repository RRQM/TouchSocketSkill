using System.Net;
using System.Text;
using TouchSocket.Core;
using TouchSocket.Sockets;

try
{
    var port = args.Length > 0 ? int.Parse(args[0]) : 7789;
    using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(5));
    using var service = new TcpService();
    service.Received = async (session, e) =>
    {
        Console.WriteLine($"RECEIVED {Encoding.UTF8.GetString(e.Memory.Span)}");
        await session.SendAsync(e.Memory, deadline.Token);
    };
    await service.SetupAsync(new TouchSocketConfig()
        .SetListenIPHosts($"127.0.0.1:{port}")
        .SetSingleStreamDataHandlingAdapter(() => new TerminatorPackageAdapter("\n")));
    await service.StartAsync(deadline.Token);
    var actualPort = ((IPEndPoint)service.Monitors.Single().Socket.LocalEndPoint!).Port;
    Console.WriteLine($"TCP_READY {actualPort}");
    try { await Console.In.ReadLineAsync(deadline.Token); }
    catch (OperationCanceledException) when (deadline.IsCancellationRequested) { }
    finally
    {
        await service.StopAsync();
        Console.WriteLine("TCP_STOPPED");
    }
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"TCP_SERVER_ERROR {ex.Message}");
    return 1;
}
