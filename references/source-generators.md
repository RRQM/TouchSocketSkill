# 源生成器与消费契约

生成器随 NuGet 分发，不需要取得或构建生成器仓库。区分 RPC 代理等用户声明生成与统一 Pro 通信实现注入；普通接入从内置通信示例开始。

## 查看实际输出

在需要排查的消费项目中临时加入以下配置，然后重新构建。输出保留在该项目自己的 obj 中，不进入业务源码编译通配范围：

```xml
<PropertyGroup>
  <EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>
  <CompilerGeneratedFilesOutputPath>$(BaseIntermediateOutputPath)generated</CompilerGeneratedFilesOutputPath>
</PropertyGroup>
```

```powershell
dotnet restore $project
dotnet build $project --no-restore
```

`$project` 是用户正在处理的实际工程。检查 analyzer 资产是否被排除、声明可见性、协议特性、命名空间和首条生成器诊断；修改声明或项目配置后重建，不编辑生成结果。生成器成功、代理编译成功和 RPC 往返成功分别验证。

## RPC 契约

RPC 方法的协议属性和 InvokeKey 要与服务端一致。先运行 [内置 DMTP 双端工程](../skills/touchsocket-rpc/references/examples.md)，确认服务注册、插件与普通调用可用，再按项目需求引入代理；不要把找不到代理误判为网络问题。

## Pro 多项目

通信实现由一个项目生成，下游通过 ProjectReference 复用类型。下游只消费类型时无需重复引用 Pro；需要生成自己的代理或插件声明时，才直接引用 Pro 并保留其他符号追加：

```xml
<PropertyGroup>
  <DefineConstants>$(DefineConstants);TSP_DISABLED</DefineConstants>
</PropertyGroup>
```

`TSP_DISABLED` 停止通信实现注入，仍保留用户声明生成。检查实际 PrivateAssets，不为消除重复类型关闭所有运行时依赖传递。编译器支持、目标运行框架和模块要求分别核实；不要从相同类型名推断程序集身份相同。
