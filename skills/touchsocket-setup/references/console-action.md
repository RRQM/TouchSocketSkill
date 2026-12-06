# ConsoleAction 与命令参数

`TouchSocket.Core.ConsoleAction` 可让启动参数和交互输入共用命令注册。以下带参 API 已在 `5.0.0-beta.435` 验证；这只是验证基线，不表示公共包源已发布或要求现有项目升级。先核实消费项目实际解析的包；开源使用 `TouchSocket.Core`，统一源码包使用 `TouchSocketPro`，不同时引入两套同名类型。包选择与模块配置沿用 [NuGet 与分发方式](packages.md) 和 [模块与共享类型](pro.md)。

## 共用入口

下面可作为控制台项目的完整 `Program.cs`。有启动参数时执行一次后退出，无参数时显示菜单并读取交互命令。

```csharp
using System;
using System.Threading.Tasks;
using TouchSocket.Core;

internal static class Program
{
    private static async Task Main(string[] args)
    {
        var commands = new ConsoleAction();
        commands.OnException += exception =>
        {
            Console.Error.WriteLine(exception);
            Environment.ExitCode = 1;
        };

        commands.Add("echo|e", "输出参数", (string[] commandArgs) =>
        {
            Console.WriteLine($"收到 {commandArgs.Length} 个参数：");
            for (var i = 0; i < commandArgs.Length; i++)
            {
                Console.WriteLine($"[{i}]: \"{commandArgs[i]}\"");
            }
        });

        if (args.Length > 0)
        {
            if (!await commands.RunAsync(args))
            {
                Console.Error.WriteLine($"未知命令：{args[0]}");
                Environment.ExitCode = 1;
            }
            return;
        }

        commands.ShowAll();
        await commands.RunCommandLineAsync();
    }
}
```

```powershell
dotnet run -- echo --name "My Server" ""
dotnet run
```

也可在交互模式输入 `echo --name "My Server" ""`。回调依次收到 `--name`、`My Server`、空字符串，不包含 `echo`；别名 `e` 和默认帮助命令 `h|help|?` 忽略大小写。交互模式读到输入流结束时退出；终端可使用自身的 EOF 操作，Windows 通常为 Ctrl+Z 后回车。

## API 与兼容性

- `Add(string, string, Action<string[]>)` 注册同步带参回调，`Add(string, string, Func<string[], Task>)` 注册异步带参回调。异步回调会被等待；需要异步时使用返回 `Task` 的回调，避免 `async void`。
- 原有 `Action`、`Func<Task>` 注册方式继续可用，传入的额外参数被忽略。已注册的完整命令优先匹配，保留包含空白的旧命令行为。
- `RunAsync(string[])` 把第一个元素作为命令，其余元素复制后原样传给回调。直接使用运行时提供的 `args`，不 `string.Join`、不再剥离引号、不自行按空格拆分；调用方数组不会被回调修改。
- `RunAsync(string)` 接受一整行命令并解析参数，适用于交互输入或代码主动构造的命令行。启动参数用数组重载，避免丢失运行时已确定的边界。
- `ConsoleActionInfo.ActionWithArguments` 可直接执行带参动作；保留的 `Action` 对带参动作传入空数组。直接调用这些委托不经过 `ConsoleAction` 的异常处理。

`RunAsync` 的 `bool` **只表示命令是否存在**。回调抛出异常时仍返回 `true`，异常经 `OnException` 报告；自动化脚本应在事件或业务回调中显式设置失败退出码。空数组、空白命令行和未知命令返回 `false`。数组或命令行为 null 抛出 `ArgumentNullException`，数组含 null 元素抛出 `ArgumentException`。

旧包没有带参重载时，只能通过 `RunAsync(args[0])` 选择无参命令，额外参数需由应用显式处理；不要向旧包生成新 API 调用或悄悄升级全部依赖。

## 交互解析规则

这些规则用于 `RunAsync(string)`；启动参数数组已经由运行时处理，不重复应用。

- 空白分隔参数，单引号或双引号包围的文本作为一个参数；`''` 和 `""` 保留为空字符串。`--name="My Server"` 作为一个 `--name=My Server` 参数。
- 单引号内的内容原样保留，例如 `'C:\Program Files\'` 保留末尾反斜杠。普通路径中的反斜杠不作为通用转义符。
- 双引号前的连续反斜杠按成对保留；奇数个反斜杠剩余的一个转义双引号，偶数个则让双引号切换引用状态。例如 `"C:\Program Files\\"` 解析为末尾一个反斜杠的路径，`"a\"b"` 解析为 `a"b`。
- 未闭合的引号抛出 `FormatException`，不会执行命令。`RunCommandLineAsync()` 会通过 `OnException` 报告这个格式错误并继续读取下一行；直接调用字符串重载时由调用方处理格式异常。

`--port` 等选项在这里只是普通字符串，不会自动绑定为属性、整数或配置对象；业务回调按需要检查选项和值。字符串解析不执行 Shell 命令、变量替换或管道。
