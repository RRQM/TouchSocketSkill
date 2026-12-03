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
