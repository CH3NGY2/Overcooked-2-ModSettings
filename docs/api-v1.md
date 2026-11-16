# API v1 与编辑器协议

消费者以软依赖声明公共 GUID，通过 `Chainloader.PluginInfos[GUID].Instance` 缓存反射调用。所有签名只用共享的 BepInEx、Unity、BCL 类型；不把本项目类型跨程序集传递。调用方捕获接入错误，不阻断 MOD 主业务。[完整桥接](../examples/ModSettingsClient.cs) 和 [控件示例](../examples/NativeBooleanRenderer.cs) 可由 `scripts/test-examples.ps1` 编译。

## 源码与资源内置

把 `src/**/*.cs` 编入宿主，保留 `OC2ModSettings` 命名空间及固定 GUID/版本；宿主自己的 BepInPlugin 类型仍使用自己的 GUID。保留同一实现，排除本项目的 `Properties/AssemblyInfo.cs`，并将以下资源嵌入宿主程序集，LogicalName 必须相同：

```xml
<EmbeddedResource Include="assets\icons\pin-outline.png">
  <LogicalName>OC2ModSettings.Assets.PinOutline.png</LogicalName>
</EmbeddedResource>
<EmbeddedResource Include="assets\icons\pin-filled.png">
  <LogicalName>OC2ModSettings.Assets.PinFilled.png</LogicalName>
</EmbeddedResource>
```

资源从当选服务类型的程序集加载，不从消费方或游戏目录猜测。图标沿用只读参考项目 `Overcooked-2-DIYLevel-ExperienceOptimization/assets/icons` 的原有资源，SVG 一并保留以便维护。完整游戏引用见项目文件。仅通过反射消费 API 的 MOD 无需复制源码或资源。

BepInEx 选择最高公共版本，同版本候选必须拥有相同实现；升级重启生效。失败候选不会自动回退到已跳过旧版，需移除失败副本后重启。公共服务仅安装自己的明确补丁，宿主不应对包含公共源码的程序集调用 PatchAll。

## 公共方法

| 方法 | 返回/含义 |
|---|---|
| `GetApiVersionV1()` | `int`，当前为 1 |
| `GetVersionV1()` | `string`，当选实现版本 |
| `GetStatusV1()` | `string`，`ready` 或 `unavailable`，指服务补丁可用，不代表当前前端已就绪 |
| `RegisterConfigV1(string ownerGuid, string displayName, string description, ConfigFile config)` | `IDisposable`，覆盖该 GUID 的显示信息和配置来源 |
| `ConfigureEntryV1(ConfigEntryBase entry, IDictionary<string,object> metadata)` | `IDisposable`，覆盖配置项显示信息 |
| `RegisterRendererV1(ConfigEntryBase entry, IDictionary<string,object> protocol)` | `IDisposable`，注册原生控件工厂 |
| `RefreshV1()` | 使目录和编辑器重建，读取当前内存配置，不做磁盘 Reload |

注册表并发安全；注册/释放只标记变化，UI 在 Unity 主线程重建。消费者的 Unity 控件/委托必须在主线程操作。元数据和协议字典在注册时复制；需更新时重新注册。相同键后注册替换旧注册；旧租约释放不能删除新注册。当前租约释放后回归默认发现，不恢复更早已被替换的注册。插件结束时释放自己的租约。

## 元数据

同时识别跨程序集复制的 `ConfigurationManagerAttributes` 公共字段：`DispName`、`Category`、`Description`、`Browsable`、`IsAdvanced`、`ReadOnly`、`ShowRangeAsPercent`、`HideDefaultButton`、`Order`、`ObjToStr`、`StrToObj`。覆盖字典使用同名键。布尔值用 `bool`，Order 用 `int`，转换器分别为 `Func<object,string>`、`Func<string,object>`。

自动支持 bool、string、有符号/无符号整数、float/double/decimal、范围和百分比、候选值、枚举及 Flags、KeyCode、KeyboardShortcut、Color RGBA/Hex/预览、Vector2/3/4、Quaternion、Rect。自定义类型有可靠 TOML 或成对格式/解析转换器时使用文本编辑，否则显示只读原因。任意 IMGUI CustomDrawer 不会被调用或自动转为原生 UI。

## 原生编辑器

协议字典必须含 `Version=1` 与：

```csharp
Func<RectTransform, ConfigEntryBase, IDictionary<string, object>, IDisposable> Create
```

每次重建调用 Create，参数是该行容器、原配置项和 host 能力字典。必须返回独立行实例的 IDisposable；销毁时移除监听器、释放自有资源。工厂失败会显示错误并回退只读。不要在注册字典存跨行共享状态。

| host 键 | 委托/值 |
|---|---|
| `Version` | `int` 1 |
| `Domain` | 当前用户的 `T17EventSystem` |
| `Commit` | `Func<object,IDictionary<string,object>>`；返回 `Success:bool`、`ActualValue:object`、`Error:string` |
| `SetHeight` | `Action<float>`；行高 80–600，页面调整后续行 |
| `RegisterSelectable` | `Action<Selectable>`；登记属于本行的每一个子控件，设置输入域与所属行导航 |
| `SetCallbacks` | `Action<IDictionary<string,object>>`；登记本行实例的 Refresh/Cancel/Commit/HasPending |
| `Choose` | `Action<string,string[],Action<int>>`；公共页面拥有的候选弹层 |
| `CaptureInput` | `Func<IDisposable>`；临时抑制当前输入域，行取消/销毁兜底释放 |

实例回调：`Refresh:Action` 只回读配置；`Cancel:Action` 撤销预览且抑制失焦提交；`Commit:Func<bool>` 验证并提交，返回是否成功；`HasPending:Func<bool>` 报告未确认状态。确认按钮调用 Commit，切页、关闭和返回调用 Cancel，配置事件仅触发主线程 Refresh。构建期间登记所有子控件，避免背景导航和滚动抢焦点。弹层必须经 host.Choose 管理。

`Commit` 保持 ConfigFile.SaveOnConfigSet；自动保存关闭时每次用户确认补一次 Save。setter/自动保存异常可能发生在内存值改变之后，结果 ActualValue 才是权威状态。失败不得声称旧值已恢复，也不得反向写入做假回滚。
