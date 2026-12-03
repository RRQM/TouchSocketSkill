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
