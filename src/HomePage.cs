using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace UiTemplate
{
    public sealed class HomePage : Page
    {
        // 空白工作区，后续可直接加入业务界面。
        public Grid Workspace { get; } = new Grid();
        public HomePage()
        {
            Content = new Border
            {
                Background = (Brush)Application.Current.FindResource("SurfaceBrush"),
                CornerRadius = (CornerRadius)Application.Current.FindResource("PanelRadius"),
                Padding = new Thickness(24), Child = Workspace
            };
        }
        private Action openSettings;
        internal void ShowExample(Action settings, string language)
        {
            openSettings = settings;
            bool en = language == "en-US";
            var table = new TemplateList(en ? "Name" : "名称", en ? "Description" : "功能简介", en ? "Action" : "操作");
            table.AddRow(Wpf.Ui.Controls.SymbolRegular.Settings24, en ? "Settings" : "应用设置",
                en ? "Language, background and tray options" : "调整界面语言、自定义背景和托盘行为",
                TemplateList.ActionButton(en ? "Open" : "打开", settings));
            table.AddRow(Wpf.Ui.Controls.SymbolRegular.Alert24, en ? "Notifications" : "通知",
                en ? "Post an example notification" : "发送一条示例消息，在通知页查看",
                TemplateList.ActionButton(en ? "Send" : "发送", () => ((UiTemplateApp)Application.Current).Notifications.Add(en ? "Example" : "示例消息", en ? "Sent from Home" : "来自主页的示例通知")));
            Workspace.Children.Clear();
            Workspace.Children.Add(table);
            ((Border)Content).Padding = new Thickness(0);
            ((Border)Content).Background = Brushes.Transparent;
        }
        public void RenderLanguage(string language)
        {
            if (openSettings != null) ShowExample(openSettings, language);
        }
        internal void Verify()
        {
            if (!Workspace.IsLoaded || Workspace.ActualWidth < 100 || Workspace.Children.Count != 0)
                throw new InvalidOperationException("主页工作区布局异常");
        }
    }
}


