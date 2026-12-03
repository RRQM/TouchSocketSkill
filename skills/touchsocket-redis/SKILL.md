---
name: touchsocket-redis
description: 使用 TouchSocket Redis 客户端访问 RESP 数据服务，或实现其支持范围内的兼容服务端。适用于命令、认证、键值和 TTL 操作；DMTP 缓存不属于 Redis 协议接入。
---

# Redis

先区分连接已有 Redis/Valkey，还是提供兼容服务端。读 [接入与命令](references/redis.md)，确定任务所需命令、认证和真实返回类型，不将 RESP 兼容理解为完整 Redis 产品替代。

开源引用 TouchSocket.Redis，命名空间 TouchSocket.Redis；统一 Pro 引用 TouchSocketPro 并启用 TSP_REDIS。按项目配置包版本，保留当前服务器与数据，不为了演示新建生产服务或清空数据库。

完成配置、连接、命令结果检查和关闭；使用唯一测试键验证写入/读回，需要时验证 TTL，最后仅清理本次测试键。服务端任务另验证外部客户端及实际命令范围。

## 内置代码

按需读取 [完整代码与可运行工程](references/examples.md)。代码、项目文件、依赖和执行命令全部随包提供；无需下载框架源码或跳转外部文档。已有工程只移植当前需要的部分。
