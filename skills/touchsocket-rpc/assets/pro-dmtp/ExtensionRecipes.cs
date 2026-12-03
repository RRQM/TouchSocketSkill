using TouchSocket.Core;
using TouchSocket.Dmtp;
using TouchSocket.Dmtp.FileTransfer;
using TouchSocket.Dmtp.RemoteAccess;
using TouchSocket.Dmtp.RemoteStream;
using TouchSocket.Dmtp.RouterPackages;

// 可按业务移植的扩展片段；示例 Main 不自动暴露远程文件或路径访问。
internal static class ExtensionRecipes
{
    public static void RegisterFeatures(IPluginManager plugins)
    {
        plugins.UseDmtpFileTransfer();
        plugins.UseDmtpRemoteStream();
        plugins.UseDmtpRemoteAccess();
        plugins.UseDmtpRouterPackage();
    }

    public static async Task PullAsync(DmtpClient client, string remotePath, string localPath, CancellationToken token)
    {
        var result = await client.GetDmtpFileTransferActor().PullFileAsync(new FileOperator
        { ResourcePath = remotePath, SavePath = localPath, Token = token, TryCount = 0 });
        if (!result.IsSuccess) throw new IOException(result.Message);
    }

    public static async Task<int> ReadRemoteAsync(DmtpClient client, Memory<byte> destination, CancellationToken token)
    {
        using var stream = await client.GetDmtpRemoteStreamActor().LoadRemoteStreamAsync(new Metadata(), token);
        return await stream.ReadAsync(destination, token);
    }
}
