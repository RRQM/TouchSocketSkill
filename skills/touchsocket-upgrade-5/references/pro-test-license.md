# 授权与测试密钥

## 现状：4.x 密钥整体失效

5.0 换成了新的签名许可证方案，**此前所有为 4.x 签发的 Pro 密钥都不再有效**。老项目里硬编码的 `Enterprise.LicenceKey`、配置文件里的密钥串、历史邮件里的授权码，都不能继续用于 5.0。

迁移时按下面顺序处理：

1. 先确认用户是否有 5.0 可用的密钥。没有就明确告知：需联系作者**若汝棋茗**重新签发，并保留 `TSP0006` 这个阻塞，不要用降级、跳过项目或伪造配置来“修好”构建。
2. 只想验证迁移本身是否成功（编译、日志、DI、等待型客户端、端到端通信）时，用下面的公开测试授权即可，不必等正式签发。
3. 正式发布前换成用户自己的、覆盖其入口程序集的正式许可证。

## 公开测试授权

官方安装文档公开提供“一个月测试授权”，任何人都可以取用。当前公布位置是 TouchSocket 官网文档的 Pro 安装页（`docs/current/getting-started/pro/installation`）；站点导航改版时按“入门 → Pro → 安装”逐级找同一页面，页面里那段长 Base32 串就是当前有效的测试密钥。

性质与限制：

- 可公开传播，写进代码仓库、示例工程、迁移脚本都不违规；但它不是用户自己的正式授权。
- 有效期以**自然月**为单位（签发后约一个月），过期后页面会换新的一条。
- 企业授权，不限定入口程序集名称，因此不需要配 `TouchSocketProApplicationNames`。
- 到期后构建会改报 `TSP0010`（Release）/ `TSP0011`（Debug），回同一个页面取当前有效的一条即可。

### 当前可用的一条

以下密钥于 2026-12-12 取得，有效期至 2027-01-12；过期后按上一节重新获取，不要在本文件里改写或拼接密钥。

```text
AQAQCY3BMBQOAC6JF5G44CGOJ7HE4LIJFDFFOSBUGGYDANRQJQBRCJWJS2UYSSMJA2LIMSMGNGTETKMJY3DCNCTI5KPU2237WZYPDM5N3UX5MT35HZS4LM4O5V7E6W6XHTO5GAARPLLNP4LMN3Z7WPJ5Z7THIPU33LYWZTX4E45RVHXMLD22E7OV6OLG3T7GOS6N7U7TPTFIUJ537KPO42LY3I77DSMOX2TV3427GTXX3MN64XEZ4DMPDONLQXHTJJJIWCUKGKFVGGIYDAMA57F43QKBO4M74OAOLIVFXMFO44ZQAAAE4LWSSCI2CX2YOK6GSN7U5MWSBQIZ66PN42PQ25YA4O7SULH2RLKX2KL6GOQX5QQRKGSUKUVDFELOQYHPTMGX6KO4SOPAS4LL7LHECJY52XBQMRZRQGED5RMSLYRODZSIENATXZIJ72UMCYAF4M7IQM2WGSO2GXWYVNROTIEFMAYO2SOYVCMTEUIHVIQYCVJGHM6PKLKOI6X2K5YYBVY2XFOO4IUQLCEQ4IF6FMUEKPYXQ5LZB4YDJ7QGSBE6TY5GS45K4VO56OAXAW2XZBFZOGOS4ZLUARK37WORC7JN7JKYTXZZJKVYIDNM6HU6Q4KK3CZNUVRZ2KXAIHWOE67IDCDMUV2UVV3CTFTLFUHRVL2RQHL6MH6CREXSZCDI3KQWHPJOVK2XVL53BJY7I7NFXYI5EHAIEUEOLQVJI7WKTSIBCZNZYDADP6IPCQTGDSKHLBQEHLNOQGJ7DXNMONNBL2HUEUNI5DYQOWW6WXNWRFXLNT2SA4W6UXOMVNUET64IJE2FK75CB5PHKE2D4RDMFPC4Z33RTI5F7ENX72TLKBGGJ3E4WVASCGMATG55FUTAUYOHZ6DLVYX5TEGYJ46MS4TJW7JCM3KGZAUSRE
```

该密钥解码后为：产品 `TouchSocketPro`，签发对象“TouchSocketPro 文档测试用户”，种类 Enterprise，`maxAppNames = 0`，签发时间 2026-12-12T14:45:05Z，到期 2027-01-12T14:45:05Z。RSA 签名已用包内公钥核对通过。

## 两种填法

命令行临时传入，适合验证一次 Release 构建是否解锁：

```powershell
dotnet build MyApp.sln -c Release -p:TouchSocketProLicense=<许可证>
```

写入配置文件，适合长期使用。第一次正常构建会生成 `TouchSocketPro.props` 并自动导入，之后不再覆盖，所以把值填进去即可：

```xml
<Project>
  <PropertyGroup>
    <TouchSocketProLicense>此处填许可证</TouchSocketProLicense>
  </PropertyGroup>
</Project>
```

个人许可证还需要入口程序集名：

```xml
<TouchSocketProApplicationNames>MyApp;MyApp.Host</TouchSocketProApplicationNames>
```

不要提交真实正式密钥到公共仓库，不要把它写进 `.cs` 常量或用运行时赋值代替——运行期报 “The license is fixed at compile time”。

## 校验与排错

- 用 `-p:` 传入并构建成功，即表示该密钥被该次构建接受。想确认摘要内容（签发对象、种类、到期时间、License ID、应用名上限）要加详细日志：

  ```powershell
  dotnet build MyApp.csproj -c Release -p:TouchSocketProLicense=<许可证> -v:detailed
  ```

  日志里会出现 `info TSP0008: TouchSocketPro Owner: ... | Expires: ... | App name limit: ...`。`TSP0008` 是 Info 级，默认详细度不显示，看不到它不代表失败。
- 只有 `TSP0009` 是警告：Debug 下缺许可证仍能编译，但只有在**定义了 DEBUG 且附加调试器**时才跳过运行检查。
- `TSP0010`（Release）/ `TSP0011`（Debug）表示密钥**已过期**，消息里直接给出到期时间。这是用长期项目配短期密钥时最常见的“昨天还能编译”。换新密钥即可，不要去改代码。
- 出现 `TSP0006` 且伴随 `CS0103 AuthorizedHelper` 一类级联错误，说明许可证没生效，问题在密钥本身或属性没传进去，不要去修那些 `CS0103`。
- 出现 `TSP0007` 是个人的应用名列表问题：名称区分大小写、不带后缀、不能为空或重复、数量受签名上限限制。
- 出现 `TSP0002` 与本主题无关，是同时引用了开源实现，按包迁移章节删掉开源引用。

## 格式事实（仅供识别，不要据此生成）

当前格式：无前缀，全大写 Base32（字母 A–Z 与数字 2–7），内部是 deflate 压缩的 schema v4 负载加 RSA-SHA256 PKCS#1 签名，签名固定 384 字节。更早的方案（`TSP2.` / `TSP2-` 前缀、DES、明文）会被直接拒绝。

因此：不要解析后修改有效期、不要拼接两条密钥、不要自签、不要把它转成其他格式。需要新授权时只有两条路——向作者若汝棋茗申请正式签发，或取官方文档页当前公布的公开测试授权。
