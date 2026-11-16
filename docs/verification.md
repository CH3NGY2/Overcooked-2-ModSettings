# 1.0.0 本地验证记录

验证日期：2026-11-16。此记录区分生产编译、桌面边界检查、真实 Unity 内的脚本输入，以及尚未执行的物理设备与联机验收。

## 实现与产物

- 公共 GUID：`com.ch3ngyz.plugin.overcooked2.modsettings`；生产源码、程序集版本为 `1.0.0` / `1.0.0.0`。
- 构建产物：`bin/Release/OC2ModSettings.dll`，SHA256 为 `F84681FA8834C05EAE2A47803BC5B97D4065A708F6F851ABF19BA96B671268D2`。
- 25 个生产 C# 文件，最长 209 行；按服务、目录/租约、原生菜单、编辑器划分职责。
- 参考仓 `Overcooked-2-DIYLevel-ExperienceOptimization` 未修改；四个图钉 SVG/PNG 与参考资源逐字节相同。
- 图钉按 GUID 写入当选公共服务自己的隐藏配置 `Navigation.PinnedMods`；各宿主的设置仍写各自 ConfigFile。
- 本地构建不部署。最终测试结束后已移除临时生产/测试/内置宿主 DLL，恢复原有文件。

## 编译与桌面边界

执行：

```powershell
& .\scripts\test.ps1
& .\scripts\test-examples.ps1
```

生产使用实际游戏引用、.NET Framework 3.5、C# 3、TreatWarningsAsErrors，构建通过。
桌面边界测试 **19 项通过**，使用真实 BepInEx ConfigFile，检查精确转换、限制、保存和租约替换等。
桌面测试只裁剪编译部分生产文件，有 4 个 CS0649 DTO 字段未赋值警告；生产完整构建无这些警告。

消费方桥接、示例插件及原生布尔编辑器以 `/noconfig /nostdlib+ /langversion:3 /warnaserror` 编译通过，
仅引用共享 BepInEx/Unity/游戏/BCL 程序集，未引用公共服务 DLL。

技能的 `SharedSettingsClient.cs.template` 与 `NativeBooleanRenderer.cs.template` 替换占位符后，
采用相同严格编译方式通过。替换命名空间为 `TemplateCheck`、GUID 为本项目 GUID、原生按钮为
`T17Button`、字体表达式为 `Resources.GetBuiltinResource<Font>("Arial.ttf")`；结果保存在
`.validation/skill-templates`。这是模板编译证据，不代表所有消费方 MOD 已接入。

技能仅修改 `E:\code\Agents\magpie-skills\bepinex-mono-modding`：frontmatter 校验通过，
51 个文件、34 份 reference、150 个本地链接检查无错误；入口68行，最长文件422行。
项目文档10个本地链接、5个 PowerShell 脚本语法检查通过；两个仓库 diff 空白检查通过。

## 最终真实 Unity 矩阵

执行 `scripts/test-unity.ps1 -WithoutFastInit` 及 `scripts/test-shared.ps1`。
后者在忽略目录编译临时测试版本，生产源码始终保持 1.0.0。
下列五次为**加入双栏拖动条与图钉后的最终源码**，合计 **696 项断言通过**：

| 场景 | 注册测试 MOD 数量 | 断言 | `.validation/` 下证据目录 |
|---|---:|---:|---|
| 独立 1.0.0，无 FastInit | 30 | 141 | `20261116-145215-741-without-fastinit` |
| 两个内置 1.0.0，同版本 | 10 | 146 | `20261116-145454-515-with-fastinit` |
| 内置 1.0.0 / 0.9.0 | 1 | 117 | `20261116-145530-210-with-fastinit` |
| 独立 1.0.0 ＋内置 1.0.0 / 0.9.0 | 30 | 146 | `20261116-145603-136-with-fastinit` |
| 独立 1.0.0 ＋内置 1.1.0 / 0.9.0 | 10 | 146 | `20261116-145638-431-with-fastinit` |

“1/10/30”指注册的测试 MOD 数量；现有已安装且有配置的 MOD 同时被自动发现，并非总列表数量。
选优、宿主业务共存、配置互不串组、单服务/单入口/单页面均有运行内断言。
内置资源从当选宿主程序集加载；1.1.0 场景日志确认当选来源为 `ModSettingsHosta.dll`。
矩阵汇总：`.validation/shared-20261116-145452/results.txt`。

覆盖内容：

- 自然存档读取到可交互主菜单后创建厨师入口；实际 Canvas 射线到入口及设置控件。
- 同名/长名、空配置隐藏、当前 MOD 搜索无结果、高级项、恢复默认、动态元数据与刷新。
- 置顶前移、取消置顶、稳定排序、新 ConfigFile 读取持久化；置顶不激活其他 MOD，不改变两栏滚动。
- 42 UI 点击区/28 UI 图标、金色常显、悬停显隐及射线、MOD 行与图钉的原生方向导航。
- 两栏原生滑块 thumb 的 pointerDown/beginDrag/drag/endDrag 路径，独立滚动、回顶、不抢设置焦点；滚轮隔离。
- 所有整数类型及 float/double/decimal 精确编辑、非法文本/溢出/范围边界、外部改值。
- bool/string、候选和普通枚举、Flags 位切换、范围/百分比预览、RGBA/Hex、Vector2/3/4/Quaternion/Rect。
- KeyCode/KeyboardShortcut 捕获弹层的取消、清空与输入域释放；文本草稿切页取消且抑制失焦提交。
- SaveOnConfigSet=false 的显式保存、真实保存失败后显示错误并保留实际回读状态。
- 自定义编辑器创建/刷新/替换/释放、旧租约保护新注册、动态高度、提交结果、输入捕获释放。
- 原生取消链、外部禁用清理菜单栈、重复打开、关闭返回入口、可逆扩高和原跨选项卡导航。
- 同一前端拆除重绑，以及调用 `LoadingScreenFlow.LoadScene("StartScreen", GameState.NotSet)` 后不同根实例的重建和当前玩家输入域。

文本测试经实际编辑器 Begin/Confirm 路径写入草稿；方向、提交、拖动经 Unity 事件路径。
这些属于**真实 Unity 内脚本输入**，不能作为物理键鼠、手柄或 IME 输入通过的证据。

## 截图与几何

已打开并检查独立最终场景的实际截图：

- [置顶与整体布局](../.validation/20261116-145215-741-without-fastinit/settings-pinned.png)
- [前端重建后与右栏滚动](../.validation/20261116-145215-741-without-fastinit/settings-after-scene-rebuild.png)
- [30 个测试 MOD 初始页面](../.validation/20261116-145215-741-without-fastinit/settings-30-mods.png)

截图实测为 **3840×2160**；尽管启动脚本传入1280×720，本机实际渲染尺寸以 geometry.txt 和 PNG 为准。
布局尺寸为 Canvas UI 单位：

| 项目 | 实测 |
|---|---|
| 克隆背景框 | 1920 × 1012 |
| 蓝色大标题中心偏差 | 0 |
| 蓝条与右侧 MOD 标题横向间隔 | 42.6001 |
| MOD 标题与设置显示区间隔 | 15.17993 |
| 左/右 viewport | 472.66 × 652.74 / 1226.64 × 652.74 |
| 两栏滑轨 | 宽20，高644.74；各预留30宽 gutter |
| 滑块可见比例 | 左0.2385746，右0.1962538，与内容比例一致 |
| 提示与关闭按钮横向间距 | 38.4；提示处于缺口右侧 |
| 厨师入口贡献高度 | 47.13333；总高226.5333；重绑后相同 |

右栏当前标题移到蓝色大标题右侧；显示区上移45.54 UI，高度由607.20增加到652.74 UI。
原始测量见同次运行的 `layout-checks.txt`、`scrollbars.txt`、`entry-restore.txt`。
截图调用后等待帧末完成，防止立即 Hide 导致保存关闭状态。

## 环境与恢复

Windows Steam，Unity `2017.4.8.5945332`，BepInEx `5.4.23.5`，CLR `2.0.50727.1433`，
0Harmony 程序集版本 `2.9.0.0`。安装目录为 `E:\SteamLibrary\steamapps\common\Overcooked! 2`。
除 FastInit 有/无变体外保留现有 MOD 集合；不是干净安装兼容性证明。

测试从原生登录前重定向 PC/DIYLevel 存档地址到独立沙箱，保护持续到进程退出。
只管理命令行包含当次唯一目录的游戏进程，已有玩家会话时拒绝部署。
五次最终运行退出后均报告存档核对及临时安装恢复；另行重读五份 manifest 和 saves.tsv，
共 **49 项文件/存档状态核对，0 差异**；最终无 Overcooked2 测试进程。

日志仍有现有 HarmonyX、其他 MOD 及游戏自身告警/异常，不能称为零告警环境。
BepInEx 跳过重复或较旧公共服务的 Skipping 信息属于预期选优记录。

## 保留的失败与修复范围

早期 `.validation` 目录保留，不以最终 PASS 覆盖失败证据：

| 时间前缀 | 失败/限制与后续处理 |
|---|---|
| `131437-531` | 输入域释放后禁用缓存未即时更新；改用原生 ReleaseSuppressor，最终重复验证通过。 |
| `133241-457` | 厨师入口射线命中父对象；后续布局及等待修正后通过，不单凭该断言推定生产根因。 |
| `140126-050` | 复合控件左导航断言；修正初始子控件与原生延迟选中等待，后续通过。 |
| `140505-873` / `140909-162` / `141143-668` | OS 键盘注入未证明送达或失去前台，未作为物理输入验收；可选探针已移除。一次恢复锁冲突后按 manifest 恢复并核验。 |
| `141350-316` | footer 几何不满足；调整到缺口右侧与关闭按钮左侧后通过。 |
| `144440-992` | 滑轨中心无 Graphic 射线区；补根 Graphic 后两栏实际射线及拖动通过。 |

## 未验证与运行前提

- 未验物理鼠标/键盘/手柄、中文 IME 实际输入、成功捕获真实组合键、剪贴板实际按键。
- 未验真实 Steam 邀请、联机、其他平台/分辨率、厨房退出流程；已验 StartScreen 原生重建。
- 未穷举全部可选 MOD 缺失组合、自定义转换器异常和极端有符号/高位 Flags；不能用内置类型样例代替这些验收。
- 最高候选加载失败不自动回退的事实来自安装加载器检查；未故意破坏最高版本 DLL 做实机失败注入。
- 安装或升级后需重启游戏，需实际游戏程序集及 BepInEx 5/HarmonyX；源码内置还需两个固定 LogicalName 的 PNG。
- 源码提交、远端推送、Library 刷新、Agents 同步分别报告；本次仅授权本地提交。
