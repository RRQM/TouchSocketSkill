using TouchSocket.Ssh;

// 对已认证的客户端调用；只在用户指定的文件操作范围内移植这些方法。
internal static class SftpRecipes
{
    public static async Task UploadAsync(SshClient client, string localPath, string remotePath)
    {
        await using var source = File.OpenRead(localPath);
        var result = await client.UploadFileAsync(new SshFileOperator
        { Stream = source, Path = remotePath, Overwrite = false, Resume = false, MaxSpeed = 1024 * 1024 });
        if (!result.IsSuccess) throw new IOException(result.Message);
    }

    public static async Task DownloadAsync(SshClient client, string remotePath, string localPath)
    {
        await using var destination = new FileStream(localPath, FileMode.CreateNew, FileAccess.Write);
        var result = await client.DownloadFileAsync(new SshFileOperator
        { Stream = destination, Path = remotePath, Resume = false, MaxSpeed = 1024 * 1024 });
        if (!result.IsSuccess) throw new IOException(result.Message);
    }
}
