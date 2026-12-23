using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Wpf.Ui.Controls;
using TextBlock = System.Windows.Controls.TextBlock;

namespace UiTemplate
{
    public static class ChangelogDialog
    {
        private static TextBlock Text(string value, bool secondary = false)
        {
            var label = new TextBlock { Text = value, TextWrapping = TextWrapping.Wrap };
            label.SetResourceReference(TextBlock.ForegroundProperty, secondary ? "TextFillColorTertiaryBrush" : "TextFillColorPrimaryBrush");
            if (secondary) label.FontSize = 12;
            return label;
        }

        private static string L(string zh, string en)
        {
            return zh;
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

        private static void AddEntry(StackPanel parent, string version, string date, bool current, params string[] changes)
        {
            AddCard(parent, version + (current ? " · 本次更新" : ""), date, current,
                current ? SymbolRegular.ArrowDownload24 : SymbolRegular.Document24, changes);
        }

        public static FluentWindow Create(Window owner)
        {
            var dialog = new FluentWindow
            {
                Title = "更新日志", Width = 560, Height = 440, MinWidth = 450, MinHeight = 330,
                Owner = owner, WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ExtendsContentIntoTitleBar = true, WindowBackdropType = WindowBackdropType.None,
                ResizeMode = ResizeMode.NoResize
            };
            dialog.SetResourceReference(Control.FontFamilyProperty, "TextThemeFontFamily");
            dialog.SetResourceReference(Control.ForegroundProperty, "TextFillColorPrimaryBrush");
            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            var titleBar = new TitleBar { Title = "更新日志" };
            titleBar.ShowMinimize = false; titleBar.ShowMaximize = false;
            grid.Children.Add(titleBar);
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, PanningMode = PanningMode.VerticalOnly };
            Grid.SetRow(scroll, 1);
            var panel = new StackPanel { Margin = new Thickness(24, 16, 24, 24) };
            var intro = Text("查看本次更新内容及之前版本的改动。", true);
            intro.Margin = new Thickness(0, 0, 0, 16);
            panel.Children.Add(intro);

            AddEntry(panel, "v3.0.1", "2026-12-23", true,
                "单实例运行：同一版本重复打开时不再另开新窗口，而是直接前置聚焦已打开的窗口，新进程自动退出。",
                "版本顶替：启动时若检测到更低版本的旧实例在运行，会自动关闭旧版本并由当前新版本接管；已有同版本或更高版本在运行时，则激活已有窗口。");
            AddEntry(panel, ProductInfo.Name, "2026-12-20", false,
                "纯 WPF 界面骨架，Fluent 深色风格；仅保留主页、设置与通知外壳，不含任何模组翻译、物品查看或数据加载逻辑。",
                "侧边栏仅保留主页与设置两个入口；通知铃与独立通知页作为空态模板框架保留，可自行接入通知来源。",
                "主页内容区为静态占位骨架，可在此自行扩展业务内容。");

            scroll.Content = panel;
            grid.Children.Add(scroll);
            dialog.Content = grid;
            return dialog;
        }

        public static FluentWindow CreateAbout(Window owner)
        {
            var dialog = Create(owner);
            dialog.Title = "关于" + ProductInfo.Name;
            var grid = (Grid)dialog.Content;
            ((TitleBar)grid.Children[0]).Title = dialog.Title;
            var scroll = (ScrollViewer)grid.Children[1];
            var panel = (StackPanel)scroll.Content;
            panel.Children.Clear();
            var intro = Text("查看软件版本与使用说明。", true);
            intro.Margin = new Thickness(0, 0, 0, 16);
            panel.Children.Add(intro);

            AddCard(panel, ProductInfo.Name + " " + ProductInfo.VersionLabel(false), "项目概况", true, SymbolRegular.Info24,
                "独立 UI 模板，界面使用 Fluent 深色风格。",
                "侧边栏包含主页与设置两个入口。",
                "默认页为静态占位，不内置任何业务数据或表格，可在此扩展自己的内容。");
            AddCard(panel, "界面与运行环境", "软件信息", false, SymbolRegular.Document24,
                "使用 Fluent 图标、MiSans 字体和深色界面。",
                "运行需要 Windows .NET Framework 4.8。");
            AddCard(panel, "许可证与依赖", "授权信息", false, SymbolRegular.Document24,
                "软件及依赖的授权说明已随程序内置。");
            return dialog;
        }

        public static void Show(Window owner)
        {
            Create(owner).ShowDialog();
        }

        public static void ShowAbout(Window owner)
        {
            CreateAbout(owner).ShowDialog();
        }
    }
}
