# PrimaryDesktopOnly

[English README](./README.md)

一款极致轻量（~25 KB）、零外部依赖的 Windows 原生托盘小工具：让 **`Win + D`** 只对**单个显示器**（默认**主显示器**）生效，副显示器上的所有窗口保持原样不最小化、不闪烁。

## 为什么做这个工具？

Windows 10/11 原生的 `Win + D` 会把所有显示器上的窗口全部收起。双屏办公时，副屏通常放着参考文档、聊天窗口、监控或视频，只想看一眼主屏桌面，结果副屏也被清空了。

**PrimaryDesktopOnly** 无需安装 AutoHotkey、.NET Desktop Runtime、Windhawk 或付费多屏软件，直接基于 Windows 自带的 .NET Framework 4.x 运行，下载即用。

## 核心特性

- **极致轻量、零依赖**：单文件 ~25 KB，内存占用极低，纯绿软免安装。
- **三种目标显示器模式**（托盘右键随时切换，自动持久化保存）：
  - **仅主显示器（默认）**
  - **鼠标所在显示器**
  - **当前活动窗口所在显示器**
- **每屏独立恢复状态机**：再次按 `Win + D` 按原 Z-order 顺序以及原最大化/普通状态精准恢复刚才最小化的窗口。
- **零开始菜单误弹**：低级键盘钩子 `WH_KEYBOARD_LL` 配合 `Win` 键抬起前注入 `VK_LCONTROL` 掩码，彻底避免 Windows 11 误弹开始菜单/搜索框。
- **Windows 11 与混合 DPI 实测适配**：
  - `PerMonitorV2` DPI 感知 + Win32 `MonitorFromWindow` 句柄判定，完美兼容 150%/100% 混合缩放与任意屏幕排列。
  - 自动过滤 DWM Cloaked 的后台 UWP/虚拟桌面幽灵窗、输入法状态条、工具浮层及系统壳层。
  - 遇到管理员权限窗口（UIPI 拒绝最小化）时自动隔离记录，不卡死二次恢复。
  - 锁屏解锁（`Win + L`）后自动重置按键状态并重新挂载钩子。
- **不干扰其他组合键**：`Win + Ctrl + D`（新建虚拟桌面）、`Win + Shift + D` 等系统热键完全保留。

## 快速使用

1. 前往 [Releases](../../releases) 页面下载 `PrimaryDesktopOnly.exe`。
2. 双击运行，右下角托盘出现双屏小图标。
3. 直接按 **`Win + D`** 即可体验仅主屏切换桌面，再按一次恢复。
4. 右键托盘图标可切换目标显示器模式、暂停/恢复拦截、开关「开机自动启动」或退出。

## 从源码编译

仅需 Windows 10/11 系统自带的 `.NET Framework 4.x`（`csc.exe`），无需安装 Visual Studio：

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

## 命令行参数

```powershell
# 查看当前识别到的主/副屏窗口列表
.\PrimaryDesktopOnly.exe --list

# 开启 / 关闭开机自动启动
.\PrimaryDesktopOnly.exe --enable-autostart
.\PrimaryDesktopOnly.exe --disable-autostart
```

## 自动化端到端测试

在双屏 Windows 环境下可运行真实 `SendInput` 按键验证脚本（自动创建临时测试窗，验证最小化、恢复、最大化状态保持、副屏不变及不弹开始菜单）：

```powershell
powershell -ExecutionPolicy Bypass -File test_verify.ps1
```

## 管理员权限窗口支持（Windows UIPI）

当你常用的软件（如 VMware Workstation、管理员终端、任务管理器、部分 IDE）以**管理员身份运行**时，Windows UIPI 安全机制会阻止普通权限进程拦截其按键或最小化这些窗口。

**内置一键解决方案（v1.1.0+）：**
1. 右键托盘图标，点击「**以管理员身份重启（支持管理员窗口）**」。
2. 在管理员模式下勾选「**开机自动启动（管理员免弹窗）**」，程序会自动创建无电池限制、无 72 小时超时的 Windows 计划任务（`HighestAvailable`），以后每次开机登录均静默以管理员权限启动，**无 UAC 弹窗**。

## 开源协议

[MIT](./LICENSE)
