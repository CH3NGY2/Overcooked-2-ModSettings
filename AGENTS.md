# 开发约定

- 回复以“爸爸”开头，默认中文。范围为独立公共设置插件，不修改宿主、游戏、DIYLevel 或 FastInit 原 DLL。
- GUID 固定 `com.ch3ngyz.plugin.overcooked2.modsettings`，公共源码和独立插件使用完全相同的版本与实现。
- 先读 GOAL、git status、近期 log 和暂存/未暂存 diff。只提交本任务文件，按已验证阶段做中文本地提交；push、发布、Library 更新和 Agents 同步分开授权、分开报告。
- 使用实际安装的 BepInEx 5 / Harmony / Unity 2017、.NET 3.5。源码按职责拆分，原则上每文件小于 500 行；跨程序集 API 只暴露共享 BepInEx、Unity、BCL 类型。
- 自动发现及注册都落到同一个配置目录模型。事件只标记 dirty，Unity 操作在主线程。保持宿主 SaveOnConfigSet，保存错误回读并显示真实状态。
- 原生入口克隆 CustomizationOptions/CustomChef，保留原生跨栏导航。公共页面自有控制器，不能执行游戏 OptionsData 的保存/重置。
- 弹层、编辑捕获和菜单的所有权显式释放。启动以存档成功读取且主菜单可交互为准。
- 构建不部署。实机前检查玩家进程；测试前隔离存档并备份临时安装文件，进程退出后核对/恢复。只结束带本次测试标识的进程。
- 交付分四段：改了什么、验证了什么、没验证什么、运行时前提。编译、桌面边界测试、Unity 脚本输入、物理设备、联机分别报告，UI 交付附实际截图和几何。
