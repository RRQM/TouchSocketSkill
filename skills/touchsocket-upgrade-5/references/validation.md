# 升级验证与问题记录

## 消费项目

使用用户当前解决方案与测试工程，先确定实际路径，再执行：

```powershell
dotnet restore $solution
dotnet build $solution -c Debug --no-restore -bl:upgrade.binlog
dotnet test $testProject -c Debug --no-build
```

`.slnx` 与 `.sln` 同样可以直接传给 `dotnet build`，不要因为解决方案用了新格式就逐个工程手工编。

不假定存在框架开发仓库或其专用测试目录。已有项目缺少自动测试时，用内置迁移片段改动后运行真实业务入口；不能临时删除失败项目以获得成功结果。只在用户任务确实修改其产品代码时按该项目的构建规则扩大范围。

还原失败与编译失败分别记录；已有可解析依赖时可 `build --no-restore` 继续收集能进入编译的项目结果。Debug 编译用于诊断，不代表正式授权或 Release 已验证。版本保持用户指定目标，不以清空全局缓存、占位包或降级绕过缺包。

### 大解决方案的收敛顺序

一次性构建几百个工程时，错误数量本身没有意义，关键是先让清单收敛。按下面顺序读结果：

1. **先看 `NU*`**：`NU1102`（找不到目标版本包）、`NU1605`（降级）、`NU1202`（框架不兼容）。这类必须先解决，否则后面看到的错全是它的下游。
2. **再看 `TSP0002` / `TSP0006` / `TSP0007`**：这几条是根因级诊断，一条能抵几千条 `CS0111`/`CS0103`。`TSP0002` 就地删开源引用，不要 `NoWarn`。
3. **再按工程聚合同类 `CS`**：同一个错误码出现在几十个工程里，通常只是一处共用写法，改一处重编看数量是否塌下来。
4. **禁止批量文本替换猜测语义**：把 `Task` 全改 `ValueTask`、把 `.Info(` 全改 `.LogInformation(` 这类操作会额外制造一批 `CS0738`/`CS0407`/`CS1503`，把真实问题埋在噪音里。每批改动后立刻重编。

可用一个简单统计把噪音压缩成可读清单：按错误码分组计数，只保留前 10 个错误码的首条示例信息。当总数从五位数降到两位数时再逐条看。

## 迁移后的最小行为

日志应保留真实级别、分类、结构化参数和异常：

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

var services = new ServiceCollection();
services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Information));
using var provider = services.BuildServiceProvider();
var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("Migration");
logger.LogInformation("Connected {Device}", "sensor-01");
```

独立 TouchSocket 控制台的提供器可通过内置配置片段注册。已有宿主复用其工厂和过滤，不重新构建第二套 provider。scope 服务在 scope 内解析，释放归实际拥有者。

请求响应验证真实内容、并发关联、主动上报、不匹配、取消和断线。**特别要跑一次“服务端主动下发并等待”**：这是最容易踩死锁的地方，必须确认等待发生在接收回调之外。普通会话、WebSocket、DMTP Channel 和 Stream 的读取语义分别处理。

共享类型验证“通信基础库 → 业务类库 → 应用”的实际赋值和生成代理调用，不能只搜索同名类型。检查中央版本、项目引用、启用模块与 `TSP_DISABLED` 的分工。

HTTP 通过真实请求验证状态码、正文与调用上下文；通道验证完成、取消和最终字节数。自定义序列化验证连续参数、null、截断、扩容及双方配置一致。

### 授权相关的两种验证要分开

```powershell
# 1. 迁移是否成功：Debug 编译即可，不看授权
dotnet build $solution -c Debug

# 2. 发布是否可行：Release + 有效许可证
dotnet build $appProject -c Release -p:TouchSocketProLicense=<许可证>
```

第 1 步的绿不代表第 2 步通过。第 2 步报 `TSP0006` 时先确许可证本身，不要顺着 `CS0103 AuthorizedHelper` 去改代码；报 `TSP0010` 是密钥已过期，换新密钥即可。公开测试授权见 [授权与测试密钥](pro-test-license.md)。

## 诊断记录

在用户项目合适位置保存原始日志和可评审清单，记录命令、SDK、目标框架、实际包、退出码与失败阶段。根因与级联错误分开；去除构建汇总重复信息，不丢原始错误。

编译、业务通信、授权、设备与发布分别记录。只完成编译就交付编译结果及剩余条件；历史包的旧报告不代替本轮执行。用户只授权局部修复时，无关问题记录后保留其代码。

交付时至少给出：实际解析到的包版本、解决方案整体构建的退出码与错误数、仍失败的项目及原因分类（缺包 / 授权 / 平台不兼容 / 用户代码未迁移）、已实测通过的运行时场景清单。
