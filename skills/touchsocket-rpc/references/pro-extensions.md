# DMTP 专业扩展

统一 TouchSocketPro 启用 TSP_DMTP；先运行本专项 [通用 DMTP 双端工程](examples.md) 验证握手和双向 RPC。双方连接前注册对应扩展，Actor 绑定当前连接，重连后重新获取；模块可用不等于所有业务访问都已授权。

## 文件、远程流、路由包

以下片段可加入内置 pro-dmtp 工程；方法只注册需要的功能，远端业务审批另行按场景配置：

```csharp
using TouchSocket.Core;
using TouchSocket.Dmtp;
using TouchSocket.Dmtp.FileTransfer;
using TouchSocket.Dmtp.RemoteAccess;
using TouchSocket.Dmtp.RemoteStream;
using TouchSocket.Dmtp.RouterPackages;

static void RegisterFeatures(IPluginManager plugins)
{
    plugins.UseDmtpFileTransfer();
    plugins.UseDmtpRemoteStream();
    plugins.UseDmtpRemoteAccess();
    plugins.UseDmtpRouterPackage();
}
// 在 StartAsync/ConnectAsync 前对 server.PluginManager、client.PluginManager 调用。

static async Task PullAsync(DmtpClient client, string remotePath, string localPath,
    CancellationToken cancellationToken)
{
    var result = await client.GetDmtpFileTransferActor().PullFileAsync(new FileOperator
    {
        ResourcePath = remotePath,
        SavePath = localPath,
        Token = cancellationToken,
        TryCount = 0
    });
    if (!result.IsSuccess) throw new IOException(result.Message);
}

static async Task<int> ReadRemoteAsync(DmtpClient client, Memory<byte> destination,
    CancellationToken cancellationToken)
{
    using var stream = await client.GetDmtpRemoteStreamActor()
        .LoadRemoteStreamAsync(new Metadata(), cancellationToken);
    return await stream.ReadAsync(destination, cancellationToken);
}
```

FileOperator 的 ResourcePath 为来源、SavePath 为保存目的。拉取时来源在远端，推送时来源在本地。远端审批限制授权目录，完成时检查结果及文件长度/哈希。ResourceInfo 非空可能续传，须确认两端文件未变化。MultithreadingFileOperator 配合 DmtpClientFactory 的文件扩展完成多连接分块，不是给单 Actor 设置线程数就自动并行；同时限制连接与块并发。

远程流服务端实现 IDmtpRemoteStreamPlugin.OnLoadingStream，审批后通过 WaitingLoadStreamAsync 映射真实 Stream，映射期间保留流并在退出后释放。只注册插件不代表已经提供远程流；不要将对端路径直接作为本机任意文件路径。RemoteAccess 使用 GetRemoteAccessActor().GetDirectoryInfoAsync 等真实入口；RouterPackage 使用 GetDmtpRouterPackageActor().RequestAsync，并定义两端一致的 DmtpRouterPackage 派生模型和回包逻辑。

## Channel 与中继

DMTP Channel 适合应用分块传输，明确创建、订阅、单读取者、超时和终态。Complete/Cancel 不代替业务“暂停/下一阶段”消息；已有文件协议优先使用文件 Actor。

中继使用 TouchSocket.Dmtp.Relay 的 AddDmtpRelayService、UseDmtpRelay、GetDmtpRelayActor；真实部署中配置目标、路由授权与两端身份。OpenP2PChannelAsync 接收 DmtpPeerChannelRequest；内部 PeerKcpStream 不等于独立公共 KCP 组件。远程管理按用户授权范围暴露，通道和文件路径分别校验。

历史缓存、EventBus/消息队列名称不作为当前公共 API 已可用的证据，不编造 GetDmtpCacheActor 等模板。RESP 数据服务使用 Redis 专项。

## 像素流

启用 TSP_DMTP_PIXSTREAM，目标 .NET 8+，补 SkiaSharp 和实际平台 native assets。PixStreamProvider 接收 BGR24 原始内存，采集来源由应用实现：

```csharp
using TouchSocket.Dmtp.PixStream;

using var provider = new PixStreamProvider();
var width = 2;
var height = 2;
var bgr24 = new byte[width * height * 3];
provider.UpdateFrame(bgr24, width, height, stride: width * 3);
// 服务端连接前：server.PluginManager.UseDmtpPixStream(o => o.Provider = provider);
// 客户端连接前：client.PluginManager.UseDmtpPixStream();
```

GetDmtpPixStreamActor().CreatePixStreamSessionAsync 接收 PixStreamRequest，指定尺寸、偏移、Quality、EnableDeltaTransfer。配置会话 OnReceived/FrameRate 后 Start，结束 Stop/CloseAsync。PixFrame/块持有池资源，按契约释放；跨回调持有需取得自己的内存。BGRA、倒置扫描行和带填充 stride 先转换，差分帧按块位置合成。没有实际运行的桌面采集、JPG 本机库、显示和设备/网络互通不报告通过。
