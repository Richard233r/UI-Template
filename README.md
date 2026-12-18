# UI模板 v2.0.1

## 启动

- 双击 bin/UI模板.exe 或 Run.cmd 打开空白主页。左下角依次为通知和设置，更新日志与关于在设置的帮助区。
- Demo.cmd 启动列表组件示例。点击发送后进入通知页查看并标为已读。示例数据仅在本次会话内有效。
- 命令行参数 --settings、--notifications、--demo 分别打开设置、通知和列表演示。
- 设置保存于 %LOCALAPPDATA%\UiTemplate\settings.xml。
- 点击标题左边的图标收起或展开侧栏。窗口宽度小于 890 时自动收成图标栏。

## 用作其他软件的基础模板

1. 在 src/HomePage.cs 的 Workspace 中添加业务视图。ShowExample 是可选示例，正常启动不会加载。src/TemplateList.cs 提供三列列表、操作按钮和窄窗口布局。
2. 在 src/MainWindow.xaml 和 App.cs 中注册新页面。主页下方留有导航空间，HomeActions 可放置页面操作。标题及品牌文案见 App.cs 和 Build.ps1。应用图标位于 assets/AppIcon.ico。
3. 在 src/Resources.xaml 中调整主题色及按钮样式。设置布局和配置分别由 SettingsRendering.cs、SettingsController.cs 管理。派生项目请修改配置目录，避免不同应用共用配置。
4. 在 UI 线程调用 ((UiTemplateApp)Application.Current).Notifications.Add("标题", "消息正文")。未读角标自动更新，不会打断当前操作。默认不写入磁盘。
5. 使用 Windows、.NET Framework 4.8，双击 Build.cmd 或运行 .\Build.ps1 -Verify。自检使用独立临时配置，检查导航、通知角标、全部已读、设置、语言、背景、托盘、窄屏滚动和空白主页。version.txt 控制三段版本号。运行 .\Build.ps1 -Verify -Package 生成发布文件，默认输出到 dist，使用 -Bump 时递增修订号。发布新版本前请同步编辑 CHANGELOG.md 和 src/ChangelogDialog.cs。
## 作者

Richard阿辰 · 哔哩哔哩主页 <https://space.bilibili.com/17479419>（关于窗口内以“点我前往关注”链接呈现）。

## 版权归属

本作归属 Richard阿辰，最终解释权归作者所有。任何人不得随意修改、转发或魔改本作及其衍生版本；转载、引用或二次分发请先征得作者同意，并保留作者署名与来源。同一段声明写在关于窗口的“版权归属”卡片、EXE 文件属性与独立版使用说明中。

## 许可

WPF-UI 及其依赖遵循各自的开源许可，声明见 `licenses/`。MiSans 字体版权归北京小米移动软件有限公司所有。铃铛几何与摆动动画参考 ui-moments 画廊（MIT 许可），声明见 `licenses/UiMoments-notices.txt`。



