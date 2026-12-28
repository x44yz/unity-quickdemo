modified from unity fps microgame

本地化使用 Unity Localization，支持 `en` 和 `zh-Hans`。

- `LocalizationManager` 负责异步初始化、切换语言和保存选择。首次启动按系统语言选择，不支持的语言回退到简体中文。
- 文本在 `Assets/Localization/Tables/UI` String Table 中维护；字体在 `UI Fonts` Asset Table 的 `Default` 条目中维护，引用 `Assets/Art/Fonts` 中的 FredokaOne 和 HuiwenGanghei。
- TMP UI 文本添加 `LocalizedTMPText`，在 Inspector 中指定 String Reference；Font Reference 默认绑定 `UI Fonts/Default`，会随语言更新字体。
- 运行 `Assets/Scenes/Main.unity`，右上角 PageHUD 调试按钮切换中英文。`F8` 也可切换，`Esc` 解锁/锁定鼠标。调试按钮只在编辑器和 Development Build 显示。
- 代码调用 `LocalizationManager.Instance.SetLanguage("en")` 或 `ToggleLanguage()`；初始化期间 `IsReady` 为 `false`，切换请求会被忽略。可监听 `LanguageChanged` 获取语言变化。
- `Tools > Quick Demo > Localization > Setup` 可补建缺失的配置和 HUD 按钮。执行前先保存 Main 场景；已有翻译不会被覆盖。
- 启动语言选择器出现空项时，退出 Play Mode 后执行 `Tools > Quick Demo > Localization > Repair Startup Selectors`，恢复“已保存语言 → 系统语言 → 简体中文回退”的选择顺序。
- 打包前在 Addressables Groups 窗口执行 `Build > New Build > Default Build Script`，生成语言、表和字体资源。

拾取交互：运行 Main，走近 Item 并用屏幕中心瞄准。物体显示绿色描边，Crosshair 变绿并放大，出现“按 E 拾取”提示。按 `E` 后，物体通过 DOTween 缩小并飞向手部锚点后消失。

- `PlayerItemInteractor` 在玩家上，默认拾取距离为 3 米；墙体会遮挡检测。解锁鼠标或暂停时停止交互。
- `PickupHandTarget` 在玩家的 Main Camera 下，可以调整其局部位置来改变动画终点。移动和转动视角时动画会跟随终点。
- 新物品添加 `InteractableItem`、`ItemOutline` 和 Collider，并给描边组件指定 `MAT_ItemOutline`。复制场景中的 Item 也可以直接使用。
- 拾取提示使用 `UI/hud.pickup.prompt`，文本和字体随语言切换。准星颜色、缩放和过渡时间在 PageHUD 的 `PickupHUD` 中配置。
- 动画完成时发送现有的 `PickupEvent`，可以与 `ObjectivePickupItem` 对接。取消未完成动画会恢复物体状态。
- `Tools > Quick Demo > Pickup > Setup Main Scene` 可重新连接 Main 中的物体、玩家和 HUD；运行前先保存场景。
