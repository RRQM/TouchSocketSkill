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
