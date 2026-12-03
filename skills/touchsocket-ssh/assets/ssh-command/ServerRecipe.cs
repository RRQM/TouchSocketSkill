using System.Security.Cryptography;
using System.Text;
using TouchSocket.Core;
using TouchSocket.Ssh;
using TouchSocket.Sockets;

internal static class ServerRecipe
{
    // 此方法不由 Main 自动调用；目录、身份及主机私钥由调用者在本机配置。
    public static async Task ServeAsync(string rootDirectory, string userName, string password, string pemPath,
        CancellationToken cancellationToken)
    {
        using var hostKey = RSA.Create();
        hostKey.ImportFromPem(await File.ReadAllTextAsync(pemPath, cancellationToken));
        using var service = new SshService();
        await service.SetupAsync(new TouchSocketConfig().SetListenIPHosts("127.0.0.1:2222")
            .SetSshServiceOption(options =>
            {
                options.HostKey = hostKey;
                options.UserName = userName;
                options.Password = password;
                options.CommandExecutor = (command, token) => Task.FromResult(new SshCommandResult
                {
                    Command = Encoding.UTF8.GetBytes(command),
                    StandardOutput = command == "echo TouchSocket" ? Encoding.UTF8.GetBytes("TouchSocket") : Array.Empty<byte>(),
                    ExitStatus = command == "echo TouchSocket" ? 0 : 1
                });
            })
            .ConfigurePlugins(plugins => plugins.UseSshSftp(rootDirectory)));
        await service.StartAsync(cancellationToken);
        try { await Task.Delay(Timeout.Infinite, cancellationToken); }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        finally { await service.StopAsync(); }
    }
}
