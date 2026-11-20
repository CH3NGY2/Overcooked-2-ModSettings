# 左下角开关快捷键录入验证

2026-11-20，未发布的 1.2.0，公共 API v1。

左下角空闲时只显示当前键。点击或用原生方向导航确认后，按钮显示“请按键”，页脚才提示可用键和 Esc。按反引号／波浪号或 F1–F12 即保存到原 `Navigation.ToggleKey`；Esc 取消。录入结束的同一帧不会触发开关，再按新键才会开关。普通配置的按键录入仍为全局开关键保留优先级。原生主题取色沿用[上一轮实现](theme-shortcut-verification.md)。

| 命令 | 证据 |
| --- | --- |
| `scripts/test.ps1` | .NET 3.5 / C# 3 生产构建和 358 项桌面断言通过。 |
| `scripts/test-unity.ps1 -WithoutFastInit -FixtureCount 30` | 884 项真实 Unity 脚本断言通过。检查原生方向导航、鼠标命中、无效键与 Esc 不写盘、合法键即时读盘、录入帧不误关、旧键失效、新键开关，以及关闭、外部禁用和目录重建释放录入租约。 |
| `scripts/test-unity.ps1 -WithoutFastInit -FixtureCount 3 -LocalizationOnly` | 151 项真实 Unity 脚本断言通过。十二语空闲均只显示键名，录入时切换法语能原位更新提示，保留录入状态。 |

真实 Canvas 中按钮为 **168×40 UI**，距列表 **10.36 UI**，上一版下拉为 324×40 UI。实机截图：[空闲](../.validation/20261120-183121-354-without-fastinit/shortcut-button.png)、[录入](../.validation/20261120-183121-354-without-fastinit/shortcut-recording.png)、[改键后](../.validation/20261120-183121-354-without-fastinit/shortcut-rebound.png)（均为 2560×1440）、[法语录入](../.validation/20261120-183240-943-without-fastinit/shortcut-recording-french.png)（3840×2160）。`.validation` 为本机证据，不进入 Git。

键盘测试替换 Unity 的硬件读键，运行真实捕获组件和插件 Update。`182003` 与 `182757` 中间场停在两处底层焦点断言；最终按原生入口的实际顺序先选中、等待获得焦点、再提交，页面关闭后返回入口的断言通过。保留中间证据，未据此归因于第三方或改动生产的入口焦点策略。未复测实体键鼠、手柄、真实厨房、Steam 联机或源码内置选优矩阵。

四场（含两次中间失败）退出后，32 次安装文件核对和 4 次原存档核对全部一致，无残留游戏进程（[恢复记录](../.validation/20261120-183240-943-without-fastinit/restoration-audit.json)）。新产物 `bin/Release/OC2ModSettings.dll` 的 SHA-256 为 `44311E4284E1B19081CA905B4A0E1F5B7E8C01B387FD89186CBFF61ADB7F0C48`。当前安装已恢复至测试前的 1.1.1；更新实际当选的独立 DLL 或源码内置副本并重启，首次存档门禁通过后可用。
