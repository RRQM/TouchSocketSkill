---
name: touchsocket-ssh
description: 使用 TouchSocketPro 实现 SSH 客户端或服务端、远程命令、交互 Shell 和 SFTP 文件操作。适用于应用中的远程访问功能，不用于无关的系统 SSH 配置或未授权的远程操作。
---

# SSH 与 SFTP

先确定用户要开发应用功能还是执行已有远程命令，识别远端、账号方式、主机信任要求和允许的文件操作。读 [SSH 实现](references/ssh.md)。技能本身不扩大远程操作授权。

统一 Pro 引用 TouchSocketPro，启用 TSP_SSH，按目标框架补 Microsoft.Bcl.Cryptography、BouncyCastle.Cryptography；命名空间仍是 TouchSocket.Ssh。不要安装旧 TouchSocketPro.Ssh 分包或引入同名开源 DLL。

按实际入口配置、认证、执行/传输并检查结果，设置超时、取消和关闭。可做本机模拟或编译验证时先完成；无凭据或有效授权时记录具体未运行范围，不猜密钥或绕过授权。

## 内置代码

按需读取 [完整代码与可运行工程](references/examples.md)。代码、项目文件、依赖和执行命令全部随包提供；无需下载框架源码或跳转外部文档。已有工程只移植当前需要的部分。
