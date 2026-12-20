# UI模板3.0（UI-Template）

WPF + .NET Framework 4.8 纯界面骨架，Fluent 深色风格，不内置任何业务数据或功能。侧边栏只有“主页”和底部的“设置”两个入口；通知铃与独立通知页作为空态模板框架保留。版本号见程序集版本，同时显示在窗口标题、关于窗口与更新日志里；代码内部命名与配置目录均为中性模板标识（UiTemplate）。

## 保留的界面

- **窗口外壳**：FluentWindow、标题栏、应用图标、MiSans 字体与侧边栏选中指示条滑动动画；背景为实心深色，关闭 Mica/Acrylic 窗口材料，失去焦点时不会再蒙一层灰色。
- **侧边栏**：左侧 NavigationView，第一项为“主页”（Fluent 房子图标），底部为“设置”。
- **默认主页**：内容区为静态占位骨架，不放搜索框、卡片、文字、按钮或任何业务控件，供后续自行扩展。
- **通知铃**：侧边栏底部铃铛带未读数角标，点击进入独立通知页面；支持自动展开、全部已读与持久化记忆，作为空态模板框架保留，未内置产生通知的触发按钮，可自行接入通知来源。
- **设置页**：界面语言、主窗口背景、退出到系统托盘、更新日志和关于五张卡片。背景图片一栏只显示文件名（路径、盘符、文件夹一律不显示）。
- **更新日志**：独立窗口，卡片式可展开布局；不再提供检查更新入口。
- **关于**：版本概况、界面运行环境与许可说明。

## 目录结构

```
assets/      MiSans 字体、应用图标、默认主页头图
bin/         构建产物 UI模板3.0.exe
lib/         内嵌的依赖库
licenses/    第三方依赖与字体声明
src/         全部 C# 与 XAML 源码
tools/roslyn Roslyn 编译器（本地离线编译）
```

## 源码说明

- `src/App.cs`：窗口启动、导航装配、语言切换与自动验证。
- `src/StartController.cs`：主页横幅与背景图片选择。
- `src/NotificationCenter.cs`：通知条目、未读数与持久化状态。
- `src/NotificationsController.cs`：铃铛角标、独立通知页面与头部按钮。
- `src/SettingsController.cs`：设置读写、背景图片、托盘、设置页滚动。
- `src/SettingsRendering.cs`：设置页的五张卡片。
- `src/ChangelogDialog.cs`：更新日志与关于窗口。
- `src/NavigationCustomization.cs`：侧边栏条目定义。
- `src/AnimatedNavigationSelectionIndicatorBehavior.cs`：侧栏选中指示条滑动动画。
- `src/MainWindow.xaml`、`src/Resources.xaml`、`src/Pages/CommonSettingsPage.xaml`：窗口、主题资源与设置页容器。

## 运行与交付

运行 `bin/UI模板3.0.exe`，或双击 `Run.cmd`。界面库、依赖和字体全部嵌入同一个 EXE，运行不需要同目录 DLL、配置、字体或源码。需要 Windows 自带的 .NET Framework 4.8。

设置保存在 `%LOCALAPPDATA%/UiTemplate/settings.xml`。背景图片保留在原路径，解码后释放文件。托盘默认关闭；启用后右键图标退出，双击恢复窗口。

## 构建

运行 `Build.cmd` 或 `Build.ps1`。所需 Roslyn 编译器和引用库都在本地 `tools/`、`lib/`，不需要联网。`Build.ps1 -Verify` 会加载真实窗口、切换页面、检查设置读写、语言、字体、背景文件释放、侧栏条目、设置页滚动、通知持久化、窗口背景为实心、更新日志与关于窗口，并生成检查报告与预览图片到 `bin/`。

### 版本与打包

```
pwsh -File Build.ps1 -Verify -Package
```

- `-Package` 同时产出两种交付：源码包 `UI模板3.0-源码.zip`，以及独立版文件夹 `UI模板3.0-独立版/`（里面只有 `UI模板3.0.exe` 与 `使用说明.txt`，双击即用，不依赖同目录文件）。
- 可用环境变量 `UITEMPLATE_PACKAGE_DIR` 指定打包输出目录。

验证模式使用独立临时配置，不更改用户现有设置。报告和预览不是交付文件。

## 作者

Richard阿辰 · 哔哩哔哩主页 <https://space.bilibili.com/17479419>

## 版权归属

本作归属 Richard阿辰，最终解释权归作者所有。任何人不得随意修改、转发或魔改本作及其衍生版本；转载、引用或二次分发请先征得作者同意，并保留作者署名与来源。

## 许可

WPF-UI 及其依赖遵循各自的开源许可，声明见 `licenses/`。MiSans 字体版权归北京小米移动软件有限公司所有。
