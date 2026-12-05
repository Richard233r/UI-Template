# UI模板（UI-Template）

WPF + .NET Framework 4.8 纯界面骨架，Fluent 深色风格，不内置任何业务数据或功能。侧栏固定展开，只有“主页”和底部的“设置”两个入口。版本号见 `version.txt`，同时显示在窗口标题、关于窗口与更新日志里；代码内部命名与配置目录均为中性模板标识（UiTemplate）。

## 保留的界面

- **窗口外壳**：FluentWindow、标题栏、应用图标、MiSans 字体与侧栏选中指示条滑动动画；背景为实心深色，关闭 Mica/Acrylic 窗口材料，失去焦点时不会再蒙一层灰色。
- **侧边栏**：固定展开，不提供收起按钮，窗口变窄也不会自动收起；第一项为“主页”（Fluent 房子图标），底部为“设置”。
- **默认主页**：内容区其余留空，不放搜索框、卡片或检索控件；底部为演示用的暂存 / 保存 / 另存胶囊按钮组，点击仅向通知中心追加一条演示通知，不读写任何业务文件。
- **通知铃**：标题栏右侧铃铛带未读数角标；暂存、保存、另存都会产生一条通知，新通知自动展开面板。面板可收起并记忆该状态，收起后保存只累加未读数、不再自动弹出，手动点击铃铛仍可打开；面板提供「全部已读」与「收起 / 恢复自动弹出」。
- **设置页**：仅保留界面语言、主窗口背景、退出到系统托盘、更新日志和关于五张卡片。背景图片一栏只显示文件名（路径、盘符、文件夹一律不显示）。网络与代理分类及其全部功能、存储空间卡片均不存在于本版。
- **更新日志**：独立窗口，卡片式可展开布局，与翻译工具箱同款；不再提供检查更新入口。
- **关于**：作者资料卡片（Richard阿辰，哔哩哔哩“点我前往关注”链接）、版权归属卡片、项目概况与界面许可说明。

## 目录结构

```
assets/      MiSans 字体、AppIcon.ico 软件图标
bin/         构建产物 UI模板.exe
lib/         内嵌的依赖库
licenses/    第三方依赖与字体声明
src/         全部 C# 与 XAML 源码
tools/roslyn Roslyn 编译器（本地离线编译）
work/        编译期生成的资源包
```

## 源码说明

- `src/App.cs`：窗口启动、导航装配、语言切换与自动验证。
- `src/HomePage.cs`：主页占位页，底部装配暂存 / 保存 / 另存胶囊按钮组。
- `src/NotificationCenter.cs`：通知条目、未读数、面板开合与收起记忆状态。
- `src/NotificationController.cs`：铃铛角标、摆动动画、通知 Flyout 面板与头部按钮。
- `src/PillSaveButton.cs`：胶囊保存按钮，文字滚动与按下回弹动效。
- `src/SettingsController.cs`：设置读写、背景图片、托盘、设置页滚动。
- `src/SettingsRendering.cs`：设置页的五张卡片。
- `src/ChangelogDialog.cs`：更新日志与关于窗口。
- `src/AnimatedNavigationSelectionIndicatorBehavior.cs`：侧栏选中指示条滑动动画。
- `src/MainWindow.xaml`、`src/Resources.xaml`、`src/Pages/CommonSettingsPage.xaml`：窗口、主题资源与设置页容器。

## 运行与交付

运行 `bin/UI模板.exe`，或双击 `Run.cmd`。界面库、依赖和字体全部嵌入同一个 EXE，运行不需要同目录 DLL、配置、字体或源码。需要 Windows 自带的 .NET Framework 4.8。

设置保存在 `%LOCALAPPDATA%/UiTemplate/settings.xml`。背景图片保留在原路径，解码后释放文件。托盘默认关闭；启用后右键图标退出，双击恢复窗口。

## 构建

运行 `Build.cmd` 或 `Build.ps1`。所需 Roslyn 编译器和引用库都在本地 `tools/`、`lib/`，不需要联网。`Build.ps1 -Verify` 会加载真实窗口、切换页面、检查设置读写、语言、字体、背景文件释放、托盘初始化、侧栏固定展开、设置页滚动与滚轮、默认页空白、窗口背景为实心、更新日志窗口，并生成检查报告与预览图片到 `bin/`。

### 版本与打包

每次更新按以下顺序执行一条命令即可，版本号自动加一、包名自动带上版本：

```
Build.cmd -Bump -Verify -Package      # 或 pwsh -File Build.ps1 -Bump -Verify -Package
```

- `version.txt` 保存当前版本，`Build.ps1` 每次构建把它写入 `src/Version.g.cs`，程序集版本、窗口标题、关于与更新日志都读这个常量。
- `-Bump` 先递增版本号再构建；`-Package` 同时产出两种交付：源码包 `UI模板-v<版本>-源码.zip`，以及独立版文件夹 `UI模板-v<版本>-独立版/`（里面只有 `UI模板.exe` 与 `使用说明.txt`，双击即用，不依赖同目录文件）。
- 可用环境变量 `UITEMPLATE_PACKAGE_DIR` 指定打包输出目录。

验证模式使用独立临时配置，不更改用户现有设置。报告和预览不是交付文件。

## 作者

Richard阿辰 · 哔哩哔哩主页 <https://space.bilibili.com/17479419>（关于窗口内以“点我前往关注”链接呈现）。

## 版权归属

本作归属 Richard阿辰，最终解释权归作者所有。任何人不得随意修改、转发或魔改本作及其衍生版本；转载、引用或二次分发请先征得作者同意，并保留作者署名与来源。同一段声明写在关于窗口的“版权归属”卡片、EXE 文件属性与独立版使用说明中。

## 许可

WPF-UI 及其依赖遵循各自的开源许可，声明见 `licenses/`。MiSans 字体版权归北京小米移动软件有限公司所有。铃铛几何、摆动动画与按钮动效参考 ui-moments 画廊（MIT 许可），声明见 `licenses/UiMoments-notices.txt`。
