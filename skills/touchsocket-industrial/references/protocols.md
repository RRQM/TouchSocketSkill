# 协议与读写

## 包和模块

| 功能 | 分发 |
| --- | --- |
| Modbus 主站 | 开源 TouchSocket.Modbus；Pro TSP_MODBUS |
| Modbus 从站 | 按 Pro 能力核实，统一 TouchSocketPro / TSP_MODBUS |
| PLC Bridge | TouchSocketPro / TSP_PLCBRIDGES |
| S7 | TouchSocketPro / TSP_S7 |
| HSMS/SECS-II | 开源 TouchSocket.Semi；Pro TSP_SEMI |

现代串口型依赖 System.IO.Ports。启用模块不自动完成第三方依赖、硬件和授权；不要安装旧 Pro.Modbus/PlcBridges 独立包。

## Modbus

扩展功能码或自定义设备协议时，构建参考 ModbusTcpRequest 的 IBytesBuilder、BytesWriter、WriterAnchor，解析参考泛型 reader 的边界检查。新请求通道参考 ModbusMaster 的 WaitHandlePool、pending 复用与关闭处理，不逐请求创建 TaskCompletionSource。当前解析器仍可能 ToArray，需要按拥有权重新优化并测量。

先选 ModbusTcpMaster、ModbusUdpMaster、RTU 及 RTU-over-TCP/UDP 的正确入口，TCP 承载不意味着报文必然是 Modbus TCP。普通入口使用 TouchSocketConfig；Pro 通用 ModbusMaster/ModbusSlave 接收已建立的 TransportConnection，再按公开生命周期运行。

将手册地址标记（如 4xxxx）换成协议中实际零基偏移时确认设备约定，不直接拿显示编号当报文地址。确认站号、功能码、读写范围、寄存器数、字节序和多字寄存器字序，保留原始响应用于复核。

最小主站流程：配置目标 → ConnectAsync → ReadHoldingRegistersAsync 等指定功能 → 校验响应长度/数据 → CloseAsync。需要写入时先核对类型和目标地址，再写并读回。目标包支持时可参考 WriteSingleRegisterAsync / ReadHoldingRegistersAsync，不把旧重载直接复制到不匹配版本。

从站按寄存器区/对象映射选择公开模型，测试非法地址、功能码异常与串口校验错误。并发共享无事务 ID 的串口链路时应按协议串行化。超时后不要盲目重发设备写命令。

## PLC Bridge

确定驱动、设备地址、点位类型、采集周期和读写方向，再注册设备与点位映射。按实际模型核实 PlcBridgeService、PlcObject、PlcFieldAttribute 及生成操作方法。

请求合并按驱动地址连续性、最大长度和数据区边界进行；不能为减少请求跨越不允许的区域。区分缓存值、最近成功采集、质量和设备离线，写操作应有实际结果。先跑单点，再验证相邻点合并、断线恢复与停机结束轮询。

## S7

实际入口 S7Client/SetS7ClientOption。按 CPU、机架/槽位、访问控制、DB/区域、偏移和长度配置；示例常用槽位不是所有设备默认值。先协商、读取已知区域并核对原始字节，再处理字符串、位和数值。

Pro S7Server 支持 AddDataBlock 与 AddMemoryArea，适合应用作为设备模拟端。内置工程同时包含服务端映射、客户端读取、写入和读回核对；初始化内存应在监听前完成，业务并发访问按区域模型同步，不从模拟闭环推断所有型号和优化 DB 块互通。

使用实际包公开实现，不从旧第三方解析片段复制所谓完整驱动。型号、优化块访问和写权限需现场确认，不能从回环推断支持所有 S7 CPU。

## HSMS/SECS-II

明确主动连接或被动监听、设备号、Select 状态、T3/T5/T6/T7/T8 等目标实现支持的定时器及业务消息约定。TCP 已连接不等于 HSMS 已选中可发业务消息。

使用类型化 SECS-II 数据项构造 List/数值/文本，验证嵌套结构、长度、W 位、Stream/Function、SystemBytes 关联和超时。测试一个确定的请求响应，再检查分离、断线和取消，不把所有半导体设备业务规范当成框架自动提供。

