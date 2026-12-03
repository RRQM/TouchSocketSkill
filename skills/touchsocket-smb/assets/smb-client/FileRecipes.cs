using TouchSocket.Smb;

internal static class FileRecipes
{
    public static async Task UploadAsync(SmbClient client, string localPath, string remotePath)
    {
        await using var source = File.OpenRead(localPath);
        var result = await client.UploadFileAsync(new SmbFileOperator { Stream = source, Path = remotePath, Overwrite = false });
        if (!result.IsSuccess) throw new IOException(result.Message);
    }

    public static async Task DownloadAsync(SmbClient client, string remotePath, string localPath)
    {
        await using var destination = new FileStream(localPath, FileMode.CreateNew, FileAccess.Write);
        var result = await client.DownloadFileAsync(new SmbFileOperator { Stream = destination, Path = remotePath });
        if (!result.IsSuccess) throw new IOException(result.Message);
    }
}
