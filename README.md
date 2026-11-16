# 原生 MOD 设置 1.0.0

《胡闹厨房 2》Windows Steam / Unity Mono 的公共设置页面。入口位于主菜单 **厨师 → MOD 设置**，在“选择厨师”下方。GUID 为 `com.ch3ngyz.plugin.overcooked2.modsettings`。

## 安装与使用

运行 `scripts/build.ps1`，将 `bin/Release/OC2ModSettings.dll` 放进游戏 `BepInEx/plugins`。需要游戏已有 BepInEx 5 / HarmonyX；不需要 Configuration Manager、DIYLevel 或 FastInit。构建不会自动部署。

左栏列出已加载且有可见配置的 MOD；置顶项在前，每组按名称排序，同名按 GUID 稳定排列。悬停和焦点移动只高亮，点击/确认才激活。每行右侧使用体验优化 MOD 同款图钉，悬停或聚焦显示，置顶后金色常显；置顶按 GUID 保存在公共服务自己的 `Navigation.PinnedMods`，重启保留。点击图钉不切换当前 MOD。右栏支持分类、当前 MOD 搜索、高级项、默认值和刷新。左右各有原生可拖动竖向滚动条，独立滚动；会话内记住最后选择、各 MOD 的右栏滚动和焦点。

文本点击进入编辑，支持光标、Home/End、Ctrl+A/C/X/V 和 IME 组合预览，按确认提交。滑条拖动只预览，松手提交；手柄方向调整后确认提交。切换 MOD 或返回会取消未提交预览。组合键捕获支持 Esc/取消键返回、Delete/Backspace 或清空按钮清空。设置继续写到各 MOD 自己的配置；保存失败显示错误并保留实际回读值。刷新不会执行磁盘 Reload。

返回顺序：弹层/捕获 → 待确认编辑 → 左栏 → 关闭页面并回到入口。原生游戏 OptionsData 的重置/保存逻辑不参与本页面。

方向导航：MOD 行向右进入本行图钉，再向右进入当前 MOD 的设置；图钉向左回到所属行，设置在未消费左方向时回到当前 MOD 行。当前 MOD 名称显示在蓝色大标题右侧；底部提示放在背景缺口右侧、关闭按钮左侧。

## 接入与源码内置

无需接入即可自动发现 `Chainloader.PluginInfos` 中已加载插件的 Config。显示信息或自定义编辑器参见 [API v1](docs/api-v1.md) 和 [接入示例](examples/ConsumerPlugin.cs)。示例使用软依赖、缓存反射及共享类型，无需引用公共插件 DLL。

单 DLL 内置：将本项目 `src/**/*.cs` 作为源码编译进宿主，并按 [内置清单](docs/api-v1.md#源码与资源内置) 嵌入两个图钉 PNG。保持全部公共源码、资源、命名空间、GUID 和版本不变，使用相同游戏引用，不复制本项目 `Properties/AssemblyInfo.cs`。BepInEx 选出最高版本的公共插件；宿主自身继续使用自己的 GUID。不要使用 `PatchAll(宿主程序集)` 安装公共服务补丁。公共服务只安装自己的明确补丁。

同版本必须是同一实现；内置后不要让宿主直接访问其程序集内的公共服务 static Instance，应始终反射调用 `Chainloader.PluginInfos[GUID].Instance`。升级要重启；最高候选加载失败时，加载器不会自动回退到已跳过旧版，需移除失败候选后重启。不要把两个插件条目合并成一个 BepInPlugin。

## 本地验证

- `scripts/test.ps1`：真实 BepInEx ConfigFile 的桌面边界测试。
- `scripts/test-examples.ps1`：消费方和自定义控件独立编译。
- `scripts/test-unity.ps1` / `-WithoutFastInit`：自然登录、隔离存档、真实原生 UI 与脚本输入，保存截图/几何并恢复临时安装。
- `scripts/test-shared.ps1`：临时编译同版/异版/混合内置副本，真实 BepInEx 启动选优。测试版本只存在于忽略目录。

证据与覆盖限制见 [验证记录](docs/verification.md)。物理设备、联机和其他平台需单独验证。实机脚本拒绝接管已有玩家游戏，只结束带本轮唯一标记的测试进程。
