# HostUtilities 业务按钮接入调查

调查日期2026-11-16。只读参考 `E:/code/OC2/Overcooked-2-HostUtilities-Code`；本轮没有修改或部署HostUtilities，也没有触发更新检测、网页打开或网络服务。

## 现有实现

| 按钮 | 实际代码与调用链 |
|---|---|
| 检查更新 | `HostUtilities/HostUtilities/Panels/PanelMiscellaneous.cs:118`：原IMGUI杂项面板绘制按钮，点击调用 `UpdateCoordinator.CheckUpdatesFromPanel()`，再 `Input.ResetInputAxes()`。协调器入口在 `VersionCheck/UpdateCoordinator.cs:71`，内部复用 `StartCheck(false)` 的手动检测流程，已有下载、安装、检查、退出准备或已准备计划时拒绝重入。 |
| 修改名字 | `DisplayName/DisplayNameConfig.cs:12`：配置项是既有 `playerName`，键为 `01-Replace_Name_First_Time_Hover_Mouse_For_Instructions`，`CustomDrawer` 绑定 `DrawPlayerNameTextArea`，`SettingChanged` 继续驱动本MOD的改名逻辑。 |
| 改名网页 | `DisplayName/DisplayNameConfigDrawer.cs:47`：名字文本区域右侧的IMGUI按钮；先隐藏旧ConfigurationManager窗口，再经Steam overlay打开 `playerNameWebService.GetWebsiteUrl()`；服务不可用时用 `GetWebsiteUrlWithLanguage()`。最后重置输入轴。 |

`DisplayName/DisplayNameWebService.cs:136` 的URL构造保留当前语言，服务运行时还携带实际端口和握手信息。接入时必须复用这个能力，不能硬编码网站基础地址后丢失自动回传能力，也不能在日志中输出完整握手URL。

## 当前公共设置插件能做什么

- 自动发现和元数据协议只描述配置项，任意IMGUI `CustomDrawer` 不会被执行。现有两个业务按钮不会自动出现在原生页面。
- `RegisterRendererV1(playerName, protocol)` 可以把整个名字配置行替换成消费者自己的原生文本控件和按钮。点击委托可直接使用消费者程序集内部的方法，控件通过host登记导航，修改通过host.Commit保留验证/保存/回读。但这会让消费者重做已有输入和布局，不适合作为普遍的“加一个旁边按钮”方式。
- 当前没有独立动作注册API，不能在无ConfigEntry的情况下插入独立“检查更新”按钮。为它虚构bool配置项会把业务动作混入保存、恢复默认和配置文件，不建议这样实现。

## 建议的通用扩展（尚未实现）

复用同一个动作描述与租约注册：例如 `RegisterActionV1(ownerGuid, actionId, descriptor)`，返回IDisposable；描述仅用BCL/BepInEx共享类型，包含名称、说明、分类、排序、`Action Execute`、可选 `Func<bool> CanExecute` 和可选目标 `ConfigEntryBase`。

- 不指定目标配置项时，作为该MOD分类中的独立业务按钮；只有动作、没有可见配置的MOD也能进入现有目录模型。
- 指定配置项时，在该行内置编辑器后追加按钮；沿用公共行布局、2%间隔、按钮档位、保存、导航和生命周期。消费者只交回调，不复制输入框或重写Config解析。
- 动作不写配置文件、不参加恢复默认；执行在Unity主线程，异常显示在公共页并写插件日志。注册/释放只标记dirty，后注册替换旧租约，旧租约不能删掉新动作。
- 打开原生业务弹窗前需要公共页释放输入与菜单所有权，可给同一动作描述增加关闭页面的选项；通过现有Hide流程关闭，不能只SetActive或硬改菜单栈。是否关闭应由调用方按业务选择。

HostUtilities接入时，独立动作委托直接绑定既有 `UpdateCoordinator.CheckUpdatesFromPanel`；名字行旁按钮绑定从旧drawer提取的 `OpenPlayerNameWebsite`。旧IMGUI按钮和新原生按钮共用该方法，保留语言、服务URL与输入处理。公共服务不依赖HostUtilities类型或反射其私有成员。未来实施时需在HostUtilities仓库单独验证其弹窗、Steam overlay、网页回传与关闭后输入恢复；本轮调查不能作为已接入证据。
