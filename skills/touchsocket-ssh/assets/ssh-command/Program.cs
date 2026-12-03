using System.Text;
using TouchSocket.Core;
using TouchSocket.Ssh;
using TouchSocket.Sockets;

// 仅在已获得目标主机访问授权并具备 Pro 编译与运行授权时手动运行。
static string Required(string name) => Environment.GetEnvironmentVariable(name)
    ?? throw new InvalidOperationException($"Set {name} in your environment");

var host = Required("TOUCHSOCKET_SSH_HOST");
var user = Required("TOUCHSOCKET_SSH_USER");
var password = Required("TOUCHSOCKET_SSH_PASSWORD");
using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
using var client = new SshClient();
await client.SetupAsync(new TouchSocketConfig().SetRemoteIPHost(host)
    .SetSshClientOption(new SshClientOption { UserName = user, Password = password }));
await client.ConnectAsync(deadline.Token);
try
{
    var result = await client.ExecuteCommandAsync("echo TouchSocket");
    var output = Encoding.UTF8.GetString(result.StandardOutput.Span).Trim();
    if (result.ExitStatus != 0 || output != "TouchSocket")
        throw new IOException($"Command failed with exit status {result.ExitStatus}");
    Console.WriteLine("SSH_COMMAND_PASS");
}
finally { await client.CloseAsync("Demo completed"); }
