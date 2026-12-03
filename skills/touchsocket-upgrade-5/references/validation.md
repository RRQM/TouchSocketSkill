# 升级验证与问题记录

## 消费项目

使用用户当前解决方案与测试工程，先确定实际路径，再执行：

```powershell
dotnet restore $solution
dotnet build $solution -c Debug --no-restore -bl:upgrade.binlog
dotnet test $testProject -c Debug --no-build
```

不假定存在框架开发仓库或其专用测试目录。已有项目缺少自动测试时，用内置迁移片段改动后运行真实业务入口；不能临时删除失败项目以获得成功结果。只在用户任务确实修改其产品代码时按该项目的构建规则扩大范围。

还原失败与编译失败分别记录；已有可解析依赖时可 build --no-restore 继续收集能进入编译的项目结果。Debug 编译用于诊断，不代表正式授权或 Release 已验证。版本保持用户指定目标，不以清空全局缓存、占位包或降级绕过缺包。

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

请求响应验证真实内容、并发关联、主动上报、不匹配、取消和断线。自定义协议用内置 WaitPool 样板，避免逐请求 TaskCompletionSource；现有协议的调用关联直接复用。普通会话、WebSocket、DMTP Channel 和 Stream 的读取语义分别处理。

共享类型验证“通信基础库 → 业务类库 → 应用”的实际赋值和生成代理调用，不能只搜索同名类型。检查中央版本、项目引用、启用模块与 TSP_DISABLED 的分工。

HTTP 通过真实请求验证状态码、正文与调用上下文；通道验证完成、取消和最终字节数。自定义序列化验证连续参数、null、截断、扩容及双方配置一致。数据处理适配器和业务载荷代码已随对应技能附带，无需外部工程。

## 诊断记录

在用户项目合适位置保存原始日志和可评审清单，记录命令、SDK、目标框架、实际包、退出码与失败阶段。根因与级联错误分开；去除构建汇总重复信息，不丢原始错误。

编译、业务通信、授权、设备与发布分别记录。只完成编译就交付编译结果及剩余条件；历史包的旧报告不代替本轮执行。用户只授权局部修复时，无关问题记录后保留其代码。
