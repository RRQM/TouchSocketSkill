# 入门项目准备

检查 csproj、Directory.Packages.props、SDK 和现有包源。已有工程沿用框架和包管理，新工程选择已安装且组件支持的 SDK，不把教程示例版本当成升级要求。

普通项目先确定实际可用的 `$touchSocketVersion`，再执行 `dotnet add package TouchSocket --version $touchSocketVersion`。中央管理则在中央文件写 PackageVersion，项目仅写不带 Version 的 PackageReference。HTTP、MQTT、串口安装自己的组件包，不安装全部框架。

Pro 引用 TouchSocketPro，Core/TCP/UDP/TLS/基础管道默认包含。在首次正常构建生成的 TouchSocketPro.props 中追加所需 TSP_*，如 TSP_SERIALPORTS、TSP_HTTP。现代串口补 System.IO.Ports。运行框架与编译工具不同，源码包的语言要求按实际 Readme 核实。

同一项目图由一个通信基础项目生成类型，下游 ProjectReference 复用。下游确需生成用户代理时才直接引用 Pro 并定义 TSP_DISABLED。保留已有 PrivateAssets 配置。

许可证由用户在本机配置。Debug 构建不代表普通终端免授权；不能调用旧试用 API。初次练习可用开源 TCP 闭环。完整说明：安装、Pro。
