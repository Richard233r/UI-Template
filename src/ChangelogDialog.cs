using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Navigation;
using Wpf.Ui.Controls;
using TextBlock = System.Windows.Controls.TextBlock;

namespace UiTemplate
{
    // Same changelog window composition as the translation toolbox: FluentWindow, TitleBar,
    // scrolling stack of CardExpander entries.
    public static class ChangelogDialog
    {
        private static string language = "zh-CN";
        private static string L(string zh, string en) { return language == "en-US" ? en : zh; }

        // Author details shown on the about page; the address opens in the default browser.
        internal const string AuthorName = "Richard阿辰";
        internal const string BilibiliUrl = "https://space.bilibili.com/17479419";
        internal const string CopyrightNotice = "本作归属 Richard阿辰，最终解释权归作者所有，任何人不得随意修改、转发或魔改。";
        internal static Hyperlink AuthorLink { get; private set; }

        private static TextBlock Text(string value, bool secondary = false)
        {
            var label = new TextBlock { Text = value, TextWrapping = TextWrapping.Wrap };
            label.SetResourceReference(TextBlock.ForegroundProperty, secondary ? "TextFillColorTertiaryBrush" : "TextFillColorPrimaryBrush");
            if (secondary) label.FontSize = 12;
            return label;
        }
        private static void AddCard(StackPanel parent, string titleText, string detail, bool expanded, SymbolRegular icon, params string[] changes)
        {
            var header = new StackPanel();
            var title = Text(titleText);
            title.FontWeight = FontWeights.SemiBold;
            header.Children.Add(title);
            header.Children.Add(Text(detail, true));
            var body = new StackPanel();
            foreach (string change in changes)
            {
                var item = Text("•  " + change);
                item.Margin = new Thickness(16, 8, 18, 4);
                body.Children.Add(item);
            }
            var card = new CardExpander
            {
                Header = header,
                Icon = new SymbolIcon(icon),
                Content = body,
                ContentPadding = new Thickness(0, 4, 0, 12),
                Margin = new Thickness(0, 0, 0, 10),
                IsExpanded = expanded
            };
            parent.Children.Add(card);
        }
        // Same expander shell as AddCard, but the body is a custom element (used for the author link).
        private static void AddCardContent(StackPanel parent, string titleText, string detail, bool expanded, SymbolRegular icon, UIElement content)
        {
            var header = new StackPanel();
            var title = Text(titleText);
            title.FontWeight = FontWeights.SemiBold;
            header.Children.Add(title);
            header.Children.Add(Text(detail, true));
            var card = new CardExpander
            {
                Header = header,
                Icon = new SymbolIcon(icon),
                Content = content,
                ContentPadding = new Thickness(0, 4, 0, 12),
                Margin = new Thickness(0, 0, 0, 10),
                IsExpanded = expanded
            };
            parent.Children.Add(card);
        }
        private static void OpenAuthorLink(object sender, RequestNavigateEventArgs e)
        {
            try { Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true }); } catch { }
            e.Handled = true;
        }
        private static void AddAuthorCard(StackPanel parent)
        {
            var body = new StackPanel();
            var author = Text(L("作者 ID：" + AuthorName, "Author ID: " + AuthorName));
            author.FontSize = 13;
            author.Margin = new Thickness(16, 8, 18, 4);
            body.Children.Add(author);
            // The page itself carries only the link text; the address is in the tooltip.
            var account = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 13, Margin = new Thickness(16, 4, 18, 4) };
            account.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorPrimaryBrush");
            account.Inlines.Add(new Run(L("哔哩哔哩：", "Bilibili: ")));
            AuthorLink = new Hyperlink(new Run(L("点我前往关注", "Follow me on Bilibili")))
            {
                NavigateUri = new Uri(BilibiliUrl),
                ToolTip = BilibiliUrl,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            AuthorLink.RequestNavigate += OpenAuthorLink;
            account.Inlines.Add(AuthorLink);
            body.Children.Add(account);
            var hint = Text(L("点击链接会用默认浏览器打开主页。", "The link opens the page in your default browser."), true);
            hint.Margin = new Thickness(16, 4, 18, 4);
            body.Children.Add(hint);
            AddCardContent(parent, L("作者资料", "Author"), L("制作与维护", "Made and maintained by"), true, SymbolRegular.Person24, body);
        }
        private static void AddEntry(StackPanel parent, string version, string date, bool current, params string[] changes)
        {
            AddCard(parent, version + (current ? L(" · 本次更新", " · Current release") : ""), date, current,
                current ? SymbolRegular.ArrowDownload24 : SymbolRegular.History24, changes);
        }

        public static FluentWindow Create(Window owner, string uiLanguage)
        {
            language = uiLanguage == "en-US" ? "en-US" : "zh-CN";
            var dialog = new FluentWindow
            {
                Title = L("更新日志", "Changelog"),
                Width = 560,
                Height = 440,
                MinWidth = 450,
                MinHeight = 330,
                Owner = owner,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ExtendsContentIntoTitleBar = true,
                WindowBackdropType = WindowBackdropType.None
            };
            dialog.SetResourceReference(Control.FontFamilyProperty, "TextThemeFontFamily");
            dialog.SetResourceReference(Control.ForegroundProperty, "TextFillColorPrimaryBrush");
            dialog.SetResourceReference(Control.BackgroundProperty, "SolidBackgroundFillColorBaseBrush");
            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            var titleBar = new TitleBar { Title = dialog.Title };
            grid.Children.Add(titleBar);
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Visible, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, PanningMode = PanningMode.VerticalOnly };
            Grid.SetRow(scroll, 1);
            var panel = new StackPanel { Margin = new Thickness(24, 16, 24, 24) };
            var intro = Text(L("查看本次更新内容及之前版本的改动。", "Review this release and earlier changes."), true);
            intro.Margin = new Thickness(0, 0, 0, 16);
            panel.Children.Add(intro);
            AddEntry(panel, "v" + AppVersion.Number, "2026-12-19", true,
                L("界面改用深紫色窄栏与圆角工作区。侧栏支持手动折叠，窗口较窄时自动收起文字。", "A dark purple sidebar and rounded workspace support manual and automatic compact modes."),
                L("通知改为独立页面，入口位于设置上方。支持未读角标和全部已读，新消息不会打断当前操作。", "Notifications now open above Settings in a separate page with an unread badge and Mark all read."),
                L("更新日志和关于集中在设置页。宽窗口下两项并排显示，窄窗口下自动换行。", "Changelog and About are grouped in Settings and stack on narrow screens."),
                L("保留空白主页，新增可复用列表组件。源码包中的 Demo.cmd 可启动示例。", "Home remains blank. Run Demo.cmd from the source package to preview the reusable list."));
            AddEntry(panel, "v6", "2026-12-14", false,
                L("版本概览：UI模板 v6；参照 pane UI 原型重画整套界面，左侧改为悬浮图标栏，右侧为居中悬浮玻璃卡片。", "Release overview: UI Template v6; the whole interface is redrawn after the pane UI prototype: a floating icon rail on the left and a centered floating glass panel card on the right."),
                L("图标栏仅保留主页、设置两个入口：激活项浅底高亮、图标转白，悬停显示文字提示，点击带圆形波纹反馈。", "The rail keeps only Home and Settings: the active item gets a light highlight and a white icon, a text tooltip on hover, and a circular ripple on click."),
                L("右侧卡片为圆角玻璃面板：头部为标题组、实时时钟与通知铃，底部为信息栏；窗口背景为深色舞台叠加四组径向光斑。", "The right card is a rounded glass panel: the header holds the title group, a live clock and the notification bell, with an info bar at the bottom; the window is a dark stage overlaid with four radial glows."),
                L("设置页启用自制胶囊开关（开启浅轨深钮、关闭灰轨白钮）；页面切换带淡入上移过渡动画。", "The settings page uses a custom capsule switch (light track with dark knob when on, gray track with white knob when off); switching pages plays a fade-and-rise transition."),
                L("移除旧侧边栏的宽栏 / 收起切换结构，由新的悬浮图标栏取代。", "The old wide/collapsible sidebar structure is removed and replaced by the new floating icon rail."));
            AddEntry(panel, "v5", "2026-12-05", false,
                L("版本概览：UI模板 v5；移除主页右下角的暂存 / 保存 / 另存三个按钮，默认主页回归完全空白，不放任何演示业务控件。", "Release overview: UI Template v5; the stash / save / save-as buttons at the bottom-right of the home page are removed, and the default page is back to a completely empty placeholder with no demo business control."),
                L("标题栏通知铃与通知面板保留为空态模板框架，未内置任何产生通知的触发按钮；后续可自行接入通知来源。", "The title-bar notification bell and panel are kept as an empty template shell, with no built-in button that raises notifications; a notification source can be hooked up later."),
                L("默认应用图标更换为工具箱图标（Material Design Icons，MIT 许可），旧的公文包图标已删除；仍封装为多尺寸 ICO，窗口、任务栏与 EXE 属性共用。", "The default icon is replaced with a toolbox icon (Material Design Icons, MIT license); the previous briefcase icon is removed. It stays packaged as a multi-size ICO shared by the window, taskbar and EXE properties."),
                L("背景图片一栏的文件名改为不可编辑的纯文本展示项，去除输入框形态，不能在设置中重命名文件名；选择图片、清除、不透明度与填充方式等其余控件保持不变。", "The background image file name is now a plain, non-editable label; the text-box look is removed and the name cannot be renamed in settings. The choose-image, clear, opacity and scaling controls stay unchanged."),
                L("侧边栏新增展开 / 收起切换按钮：点击左上角汉堡按钮可在带文字标签的宽栏与仅图标的窄条之间切换，默认启动为展开状态。", "The sidebar now has an expand/collapse toggle: the top-left hamburger button switches between the wide pane with text labels and the narrow icon-only strip; it starts expanded."));
            AddEntry(panel, "v4", "2026-12-05", false,
                L("版本概览：UI模板 v4；标题栏新增通知铃与通知面板，主页底部新增暂存 / 保存 / 另存胶囊按钮组。", "Release overview: UI Template v4; a notification bell and panel are added to the title bar, and a stash / save / save-as pill button row is added at the bottom of the home page."),
                L("通知铃带未读数角标：暂存、保存、另存都会产生一条通知；新通知自动展开面板，面板可收起并记忆该状态，收起后保存只累加未读数、不再自动弹出，手动点击铃铛仍可打开；面板提供「全部已读」。", "The bell shows an unread badge: stash, save and save-as each raise a notification. New notifications open the panel automatically; the panel can be collapsed and that state remembered, after which saves only increment the badge without reopening it, while tapping the bell still opens it manually. The panel offers Mark all as read."),
                L("底部按钮复刻 ui-moments「Paper Plane Send」的胶囊形态、文字上下滚动与按下回弹动效，按需求去除纸飞机图标，主按钮文字为「保存」；暂存、保存、另存统一该胶囊风格。", "The bottom buttons adapt the ui-moments \"Paper Plane Send\" pill shape, label roll and press-bounce motion; the aircraft icon is removed as requested, the primary button reads Save, and stash / save / save-as share the same pill style."),
                L("铃铛图标几何、摆动动画与按钮动效参考 ui-moments 画廊（MIT 许可），来源与许可声明见 licenses 目录。", "The bell geometry, swing animation and button motion are adapted from the ui-moments gallery (MIT license); the source and notice are in the licenses folder."));
            AddEntry(panel, "v3", "2026-12-05", false,
                L("版本概览：UI模板 v3；默认应用图标更换为公文包图标，去除原有人物头像图标。", "Release overview: UI Template v3; the default application icon is replaced with a briefcase icon, removing the previous portrait icon."),
                L("新图标封装为多尺寸 ICO（16/24/32/48/64/128/256），窗口、任务栏与 EXE 属性共用同一图标。", "The new icon is packaged as a multi-size ICO (16/24/32/48/64/128/256); the window, taskbar and EXE properties share the same icon."),
                L("图标取自 Material Design Icons（Pictogrammers，MIT 许可），来源与许可声明见 licenses 目录。", "The icon is from Material Design Icons by Pictogrammers (MIT license); the source and license notice are in the licenses folder."));
            AddEntry(panel, "v2", "2026-12-05", false,
                L("版本概览：UI模板 v2，纯界面骨架，Fluent 深色风格；本版清除旧业务遗留的内部命名、类名与配置目录标识，代码与目录均为中性模板，不含任何模组、物品查看或数据加载逻辑。", "Release overview: UI Template v2, a pure Fluent-dark skeleton; this release removes legacy internal names, class names and config-folder labels from the old product, so the code and folders are neutral template identifiers with no mod, item-viewer or data-loading logic."),
                L("内部命名由旧的物品查看器标识统一改为模板标识（UiTemplate），默认主页与设置占位页相应更名为 HomePage、SettingsPage。", "Internal identifiers are renamed from the old item-viewer label to the neutral UiTemplate label; the home and settings placeholder pages are renamed HomePage and SettingsPage."),
                L("配置目录、临时文件与打包环境变量同步改为中性模板标识；界面可见内容与上一版保持一致。", "The config folder, temp files and packaging environment variable use neutral template labels; the visible interface is unchanged from the previous release."));
            AddEntry(panel, "v1", "2026-12-04", false,
                L("版本概览：UI模板 v1，纯界面骨架，Fluent 深色风格，不内置任何业务数据或功能。", "Release overview: UI Template v1, a pure UI skeleton with the Fluent dark style and no embedded business data or features."),
                L("侧栏第一项为“主页”，采用 Fluent 房子图标（Home）。", "The first sidebar entry is Home with the Fluent home icon."),
                L("默认页内容区完全留空，不放搜索框、卡片、文字或任何业务控件，不含表格、分区、排序或数据检索。", "The default page is left completely empty: no search box, card, text or business control, and no table, sections, sorting or data search."),
                L("设置页移除“网络与代理”分类及其全部功能，并移除“存储空间”卡片；侧栏固定展开，不提供收起按钮。", "The Settings page removes the Network and proxy section with all its controls and the Storage card; the sidebar stays fixed expanded with no collapse button."),
                L("背景图片一栏只显示文件名，路径、盘符与文件夹一律不显示。", "The background image row shows only the file name; the path, drive and folder are never shown."),
                L("关闭窗口 Mica/Acrylic 材料，使用实心深色背景，失去焦点时不再蒙一层灰色。", "Window Mica/Acrylic material is disabled in favor of a solid dark background, so no gray overlay appears when the window loses focus."),
                L("修复背景不透明度拖动条：点击两侧按钮按小步长调整，不再一次跳到端点。", "Fixes the background opacity slider: the side buttons step in small increments instead of jumping straight to an endpoint."),
                L("统一重选侧栏、设置、日志与关于各处图标，消除重复并让图标语义与条目对应。", "Icons across the sidebar, settings, changelog and about pages are reselected for a consistent set, removing duplicates and matching each icon to its entry."),
                L("移除检查更新功能，改为翻译工具箱同款的更新日志窗口；当前版本为 UI模板 v1。", "The check-for-update action is replaced by the same changelog window as the translation toolbox; the current version is UI Template v1."),
                L("软件名称、窗口标题、托盘提示与关于信息统一为“UI模板”。", "The software name, window title, tray tooltip and about information all read UI Template."));
            scroll.Content = panel;
            grid.Children.Add(scroll);
            dialog.Content = grid;
            return dialog;
        }

        public static FluentWindow CreateAbout(Window owner, string uiLanguage)
        {
            // Reuse the changelog's exact FluentWindow, TitleBar, ScrollViewer and card composition.
            var dialog = Create(owner, uiLanguage);
            dialog.Title = L("关于UI模板", "About UI Template");
            var grid = (Grid)dialog.Content;
            ((TitleBar)grid.Children[0]).Title = dialog.Title;
            var scroll = (ScrollViewer)grid.Children[1];
            var panel = (StackPanel)scroll.Content;
            panel.Children.Clear();
            var intro = Text(L("查看UI模板的版本、项目概况与界面说明。", "Version, overview and interface notes."), true);
            intro.Margin = new Thickness(0, 0, 0, 16);
            panel.Children.Add(intro);
            AddAuthorCard(panel);
            AddCard(panel, L("版权归属", "Copyright"), L("归属作者所有", "All rights reserved by the author"), true, SymbolRegular.Shield24,
                L("本作归属 " + AuthorName + "，最终解释权归作者所有。", "This work belongs to " + AuthorName + "; the author holds the final right of interpretation."),
                L("任何人不得随意修改、转发或魔改本作及其衍生版本。", "No one may modify, redistribute or rework this work or its derivatives without permission."),
                L("转载、引用或二次分发请先征得作者同意，并保留作者署名与来源。", "Quoting or redistributing requires the author's consent, with the author credit and source kept."),
                L("作者主页：哔哩哔哩 " + BilibiliUrl, "Author page: Bilibili " + BilibiliUrl));
            AddCard(panel, AppVersion.Label(language), L("项目概况", "Overview"), false, SymbolRegular.AppGeneric24,
                L("独立UI模板，界面使用 Fluent 深色风格。", "A standalone UI template with a Fluent dark interface."),
                L("侧栏提供主页、通知和设置三个入口。", "The sidebar contains Home, Notifications and Settings."),
                L("默认页为静态占位，不内置任何业务数据或表格，可在此扩展自己的内容。", "The default page is a static placeholder with no embedded business data or table; extend your own content here."));
            AddCard(panel, L("界面来源与许可", "Interface and licenses"), L("控件与字体", "Controls and fonts"), false, SymbolRegular.LockClosed24,
                L("使用 WPF-UI 4.3.0 控件与 Fluent 图标。", "Uses WPF-UI 4.3.0 controls and Fluent icons."),
                L("WPF-UI 遵循 MIT 许可；MiSans 字体版权归北京小米移动软件有限公司所有。", "WPF-UI follows the MIT license; the MiSans font is copyright Beijing Xiaomi Mobile Software Co., Ltd."),
                L("运行需要 Windows .NET Framework 4.8。", "Requires Windows .NET Framework 4.8."));
            return dialog;
        }

        public static void Show(Window owner, string uiLanguage) { Create(owner, uiLanguage).ShowDialog(); }
        public static void ShowAbout(Window owner, string uiLanguage) { CreateAbout(owner, uiLanguage).ShowDialog(); }
    }
}




