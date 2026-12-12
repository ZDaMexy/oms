# P1-D 开发计划：控制器校准与诊断

> 2026-10-21 的校准入口审查与后续软件验证见[最近一次验证](DEVELOPMENT_STATUS.md#最近一次验证)。设备体验验收仍待完成。
> 主线总规划见 [../../mainline/DEVELOPMENT_PLAN.md](../../mainline/DEVELOPMENT_PLAN.md)。

## 子线目标

- 提供 deadzone、sensitivity、scratch 模式说明与 live diagnostics UI。
- 把当前 supplemental bindings 与 live capture 扩展为可面向真实控制器调试的产品面。

## 当前执行顺序

1. 在 VS Code 启动的正常游戏窗口选择设备，捕获并持续测试信号，调参后应用。切换键数再切回，重新打开设置，核对设备和参数。检查窄窗口的设备名称和高级设置能否读全。
2. 与 [P1-B](../P1-B/DEVELOPMENT_PLAN.md) 一起验鼠标、实体转盘和摇杆：记录原始范围、回中／跨圈、报告率、阈值与反转，不用一个默认值替代实际校准。
3. 用两台同型号设备核对离线保存项。插拔后点「刷新 HID 设备」，查找结束时应保留未应用的编辑。有歧义时须提示选择，不自动换设备或模式。取消和关闭后检查设备释放。
4. 用实谱核对停止等待、连皿和长皿的手感及回放一致性。
