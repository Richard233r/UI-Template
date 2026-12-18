using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Wpf.Ui.Controls;
using TextBlock = System.Windows.Controls.TextBlock;
namespace UiTemplate
{
    public sealed class NotificationController
    {
        private readonly NotificationCenter center;
        private readonly StackPanel rows = new StackPanel();
        private readonly TextBlock badge = new TextBlock { FontSize = 10, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center };
        private readonly TextBlock count = new TextBlock { FontSize = 16, VerticalAlignment = VerticalAlignment.Center };
        private readonly TextBlock empty = new TextBlock { FontSize = 16, Margin = new Thickness(0,14,0,0) };
        private readonly System.Windows.Controls.Button mark;
        private readonly Border bubble;
        private readonly StackPanel placeholder;
        private readonly RotateTransform swing = new RotateTransform();
        private bool en;
        private int last;
        public Page Page { get; } = new Page();
        private static Brush ColorOf(string key) => (Brush)Application.Current.FindResource(key);
        public NotificationController(FluentWindow window, NotificationCenter source)
        {
            center = source;
            var bell = (Wpf.Ui.Controls.Button)window.FindName("BellButton");
            var group = (Grid)bell.Content;
            var icon = (SymbolIcon)group.Children[0];
            icon.RenderTransformOrigin = new Point(.5,.18); icon.RenderTransform = swing;
            bubble = new Border { Child=badge, MinWidth=16, Height=16, CornerRadius=new CornerRadius(8),
                Background=Brushes.Crimson, HorizontalAlignment=HorizontalAlignment.Left, VerticalAlignment=VerticalAlignment.Top,
                Margin=new Thickness(12,-7,0,0), IsHitTestVisible=false };
            group.Children.Add(bubble);
            var panel = new DockPanel { Margin = new Thickness(22) };
            var header = new DockPanel { Margin = new Thickness(0,0,0,16) };
            mark = TemplateList.ActionButton("", source.MarkAllRead);
            DockPanel.SetDock(mark,Dock.Right); header.Children.Add(mark);
            count.Foreground = ColorOf("InkBrush"); header.Children.Add(count);
            DockPanel.SetDock(header,Dock.Top); panel.Children.Add(header);
            var main = new Grid();
            main.Children.Add(new ScrollViewer { Content = rows, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            placeholder = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            placeholder.Children.Add(new SymbolIcon(SymbolRegular.Alert24) { FontSize=44, Foreground=ColorOf("AccentABrush"), HorizontalAlignment=HorizontalAlignment.Center });
            empty.Foreground = ColorOf("Ink2Brush"); placeholder.Children.Add(empty);
            main.Children.Add(placeholder); panel.Children.Add(main);
            Page.Content = new Border { Background=ColorOf("SurfaceBrush"), CornerRadius=(CornerRadius)Application.Current.FindResource("PanelRadius"), Child=panel };
            source.Changed += Render; Render();
        }
        public void Translate(bool english) { en = english; Render(); }
        private void Render()
        {
            if (!Page.Dispatcher.CheckAccess()) { Page.Dispatcher.BeginInvoke(new Action(Render)); return; }
            int unread = center.UnreadCount;
            badge.Text = unread > 9 ? "9+" : unread.ToString();
            bubble.Visibility = unread == 0 ? Visibility.Collapsed : Visibility.Visible;
            if (unread > last) swing.BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimation(15,0,TimeSpan.FromMilliseconds(650)) { EasingFunction = new ElasticEase { Oscillations=3 } });
            last = unread;
            count.Text = en ? "Unread   " + unread : "未读通知   " + unread;
            mark.Content = en ? "Mark all read" : "全部已读"; mark.IsEnabled = unread > 0;
            empty.Text = en ? "No notifications" : "暂无通知";
            placeholder.Visibility = center.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            rows.Children.Clear();
            foreach (var item in center.Items)
            {
                var dock = new DockPanel { Margin = new Thickness(10,16,10,16) };
                var time = new TextBlock { Text=item.Time, Foreground=ColorOf("Ink3Brush"), Margin=new Thickness(12,0,0,0) };
                DockPanel.SetDock(time,Dock.Right); dock.Children.Add(time);
                var labels = new StackPanel();
                labels.Children.Add(new TextBlock { Text=item.Title, FontWeight=FontWeights.SemiBold, FontSize=16, Foreground=ColorOf(item.IsRead ? "InkBrush" : "AccentABrush"), TextWrapping=TextWrapping.Wrap });
                labels.Children.Add(new TextBlock { Text=item.Detail, Foreground=ColorOf("Ink2Brush"), Margin=new Thickness(0,4,0,0), TextWrapping=TextWrapping.Wrap });
                dock.Children.Add(labels);
                rows.Children.Add(new Border { Child=dock, BorderBrush=ColorOf("DividerBrush"), BorderThickness=new Thickness(0,1,0,0) });
            }
        }
        internal void Verify()
        {
            if (!Page.IsLoaded || rows.Children.Count != 1 || bubble.Visibility != Visibility.Visible) throw new Exception("通知页或角标异常");
            mark.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
            if (center.UnreadCount != 0 || bubble.Visibility != Visibility.Collapsed) throw new Exception("未读状态异常");
        }
    }
}
