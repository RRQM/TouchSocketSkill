# 接入与命令

## 客户端

RedisClient 使用普通 TCP 配置型入口：TouchSocketConfig 设置远端，SetRedisClientOption 设置认证，SetupAsync 后 ConnectAsync。RedisClientOption 的 UserName/Password 分别对应 ACL 用户名与密码；旧式密码认证只设置 Password，无密码时不虚构用户名。

命名空间为 TouchSocket.Redis、TouchSocket.Core、TouchSocket.Sockets。读取现有环境/配置中的地址和凭据，不把真实密码写入样板或日志。校验目标服务的 TLS/代理需求及本包支持入口，不根据端口猜协议能力。

正常连接后可使用 StringSetAsync/StringGetAsync、MSetAsync/MGetAsync、IncrAsync 等公开命令扩展，具体重载从目标包核实。示例流程：生成测试键 → 写 hello → 读回并比较 → 若需要设置 ExpireAsync 并检查 TtlAsync → KeyDeleteAsync 清理该键 → CloseAsync。Get 返回的空值、字符串、整数与错误应按真实 RedisValue/扩展返回类型处理。

## 边界

ExecuteAsync 可以发送额外 RESP 命令，但它不使对端自动支持该命令。事务、集群重定向、脚本、发布订阅、RESP 版本和重连后的数据库/认证状态分别核对，不从普通 SET/GET 成功推断。

Redis 命令顺序、阻塞命令与并发响应关联按客户端实现确认。超时会影响待处理响应队列时不能继续用错误对齐状态发请求；按实际连接故障策略恢复，不将陈旧响应分配给下一个调用。

TTL 单位按方法签名，Redis 常见返回 -1 为无过期、-2 为不存在；不能当正数秒处理。二进制值不直接 UTF-8 解码。测试使用唯一键，禁止用 FlushDb/FlushAll/Keys 全库扫描代替自己的测试清理。

## 兼容服务端

RedisService 通过 SetListenIPHosts、SetRedisServerOption、SetupAsync、StartAsync 启动，认证配置按实际服务模型设置。明确已实现命令、数据类型、内存/持久化和并发语义。使用 redis-cli 或真实外部客户端验证所需命令、认证拒绝和返回格式，不能宣称完整 Redis 集群/持久化兼容。

DMTP Redis-like Actor 在 DMTP 连接上工作，不能作为 RESP RedisClient/RedisService 的替代。

