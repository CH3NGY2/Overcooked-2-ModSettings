# Mod Settings 源码 SDK

SDK 随本仓库源码提供，命名空间为 `OC2ModSettings.SDK`，适用 BepInEx 5 / .NET 3.5 / C# 3。普通消费者不需要 Configuration Manager，也不需要引用 `OC2ModSettings.dll`。从 **1.1.0** 起提供端读取 `ModSettingsAttributes`；公开服务方法仍为 API v1。

## 引用方式

推荐将本目录作为源码复制或链接进自己的 MOD：

- [ModSettingsAttributes.cs](ModSettingsAttributes.cs)：配置项的显示声明；仅使用 BCL 类型，可以单独复制。
- [ModSettingsClient.cs](ModSettingsClient.cs)：连接实际当选服务、刷新、注册业务按钮和原生编辑器。只依赖 BepInEx 及其 Unity 运行时，不引用服务 DLL。
- [ModSettings.SDK.projitems](ModSettings.SDK.projitems)：传统 MSBuild 项目可导入的源码清单，不是额外的运行时 DLL。

传统 `.csproj` 可以导入：

```xml
<Import Project="path\to\sdk\ModSettings.SDK.projitems" />
```

或者直接将两个 `.cs` 文件加入 Compile。使用默认递归 Compile 的项目将文件放进源码目录即可，不要再重复导入清单。SDK 同时编入本项目的生产 DLL；若选择直接引用生产 DLL，就不要再复制同名 SDK 源码，避免重复类型。源码接入推荐配合软依赖，插件缺失时仅跳过设置界面扩展，配置和业务继续运行：

```csharp
using OC2ModSettings.SDK;

[BepInDependency(ModSettingsClient.ServiceGuid,
    BepInDependency.DependencyFlags.SoftDependency)]
```

`BepInDependency` 放在自己的 `BaseUnityPlugin` 类上。现成的[完整消费者](../examples/ConsumerPlugin.cs)包含语言切换、独立动作、行旁按钮、原生 Renderer 和退出释放；其代码无需服务 DLL 引用即可编译。改命名空间不会影响 Attributes 识别，但必须保留类型名 `ModSettingsAttributes`、公共实例字段名称及类型；使用混淆器时应保留这些成员。

## 声明配置

```csharp
private readonly ModSettingsAttributes featureDisplay = new ModSettingsAttributes {
    DispName = "开启功能", Description = "开启后执行此功能。",
    Category = "常用功能", CategoryOrder = 100, Order = 20
};

// 在 MOD 初始化时执行一次：
feature = Config.Bind("General", "Enabled", true,
    new ConfigDescription("Fallback description", null, featureDisplay));
```

它是放进 `ConfigDescription.Tags` 的对象，不是写在类或属性上的 `[Attribute]`。不必登记每个 ConfigEntry；公共服务仍会自动发现 MOD 的 ConfigFile。支持字段如下：

| 字段 | 类型 | 含义 |
|---|---|---|
| `DispName` / `Category` / `Description` | `string` | 显示名称、分区及悬停/搜索说明 |
| `CategoryOrder` | `int?` | 分区顺序，高值优先；同分区统一取值 |
| `Order` | `int?` | 分区内顺序，高值优先 |
| `Browsable` | `bool?` | false 隐藏 |
| `IsAdvanced` / `ReadOnly` | `bool?` | 高级项 / 只读 |
| `ShowRangeAsPercent` / `HideDefaultButton` | `bool?` | 范围百分比 / 隐藏默认按钮 |
| `ObjToStr` | `Func<object,string>` | 格式化自定义值 |
| `StrToObj` | `Func<string,object>` | 解析自定义值；非法输入抛异常，不直接写配置 |

字段为 null 表示不覆盖前一层；空字符串可清空说明，false、0、负数均为明确值。元数据优先级固定为：ConfigEntry 原始信息 → 旧 `ConfigurationManagerAttributes` → 新 `ModSettingsAttributes` → `ConfigureEntryV1` 显式覆盖，与新旧 tag 在数组中的先后无关。若同一种 tag 出现多次，则后面的同名非 null 字段覆盖前面。

旧 tag 继续兼容，不要求已有 MOD 迁移。只用新 tag 不会让 Configuration Manager 自动理解它；若开发者还要维护其旧界面，可保留旧 tag。IMGUI `CustomDrawer` 不在新契约内；业务按钮用 `client.Action`，自定义原生控件用 `client.Renderer`，具体协议见 [API 文档](../docs/api-v1.md)。

## 切换 MOD 自己的语言

保留同一个 tag 实例，先更新所有显示文案，再统一通知：

```csharp
featureDisplay.DispName = Translate("Enabled");
featureDisplay.Description = Translate("EnabledDescription");
featureDisplay.Category = Translate("General");

// 更新动作文案时，以相同 ownerGuid/actionId 重新 client.Action(...)。
// 先取得新租约，再释放旧租约；新注册本身也会标记刷新。
if (client.Connect()) client.Refresh();
```

`Translate`、`feature` 和 `client` 为消费方自身的翻译方法、配置字段及客户端实例。集中在主线程完成本轮修改，调用方捕获可选接入错误；后台翻译完成后应先切回主线程。无需重新 Bind，不修改历史 section/key，也不调用磁盘 Reload；`CategoryOrder`、`Order` 使用稳定值，不随翻译重新计算。

更新可变 tag 后，`Refresh()` 让下一次页面更新重新读取它们，打开中的页面最多约 0.2 秒检查一次，关闭中则下次打开生效。当前刷新会重建页面并取消未确认的编辑/拖动，已保存值不回滚，不应逐项或逐帧调用。`ConfigureEntryV1` 的字典在注册时复制，走该接口的调用方必须重新注册，修改旧字典再 Refresh 无效；显式覆盖仍优先于 tag，需同步更新或释放该租约。

客户端只调用 `Chainloader.PluginInfos[GUID].Instance` 上的公开 API，适用于独立服务和源码内置选优。检查 `Connect()` 后再调用；业务按钮先检查 `SupportsActions`。配置、动作、Renderer 注册所得租约在退出时释放，语言事件取消订阅；旧租约释放不会删掉其替代注册。源码 SDK 不会自动订阅或改变消费方的语言设置。

## 本地验证

在仓库根目录运行 `scripts/test.ps1` 和 `scripts/test-examples.ps1`。前者使用真实 ConfigFile、已构建提供端及独立编译的 SDK 程序集验证字段、优先级和语言快照，后者按 .NET 3.5 / C# 3 独立编译 SDK 与消费者。构建不会安装游戏文件，桌面验证不代表实际 Unity 文案显示或物理输入验收。
