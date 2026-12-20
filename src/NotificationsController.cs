using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Wpf.Ui.Controls;
using UiButton = Wpf.Ui.Controls.Button;
using UiSymbolRegular = Wpf.Ui.Controls.SymbolRegular;
using WinTextBlock = System.Windows.Controls.TextBlock;

namespace UiTemplate
{
    // 左下角通知铃 + 独立通知页面：未读角标挂在铃铛导航项上，点击切到独立通知面板。
    public sealed class NotificationsController
    {
        private readonly NotificationCenter center;
        private readonly NavigationViewItem bellItem;
        private readonly UiButton markAllButton;
        private readonly Border badgeBorder;
        private readonly WinTextBlock badgeText;
        private readonly WinTextBlock bellLabel;
        private readonly StackPanel itemsPanel;
        private readonly WinTextBlock emptyHint;
        private readonly WinTextBlock panelTitle;
        private readonly WinTextBlock unreadHint;
        private readonly StackPanel placeholder;
        private readonly List<NotificationItem> watched = new List<NotificationItem>();

        public Page Page { get; }
        public NavigationViewItem BellItem { get { return bellItem; } }

        public NotificationsController(NotificationCenter notification)
        {
            center = notification;

            // 铃铛导航项：图标 + 未读角标，放在侧边栏底部、设置项上方。
            badgeText = new WinTextBlock
            {
                FontSize = 10, FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center, Foreground = Brushes.White
            };
            badgeBorder = new Border
            {
                MinWidth = 17, Height = 17, CornerRadius = new CornerRadius(9), Padding = new Thickness(0, 4, 0, 4),
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(2, -6, -6, 0), Background = new SolidColorBrush(Color.FromRgb(220, 55, 60)),
                Visibility = Visibility.Collapsed, Child = badgeText
            };
            var bellIcon = new SymbolIcon(UiSymbolRegular.Alert24) { Width = 21, Height = 21 };
            bellLabel = new WinTextBlock { Text = "通知", FontSize = 14 };
            bellItem = new NavigationViewItem { Icon = bellIcon, Content = bellLabel, Padding = new Thickness(11, 0, 11, 0) };
            bellItem.Loaded += delegate { AttachBadge(); };

            // 独立通知面板：头部（标题 + 未读数 / 全部已读）+ 条目列表 + 空态。
            panelTitle = new WinTextBlock { FontSize = 20, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White };
            unreadHint = new WinTextBlock { FontSize = 12, Margin = new Thickness(8, 3, 0, 0), Foreground = new SolidColorBrush(Color.FromRgb(150, 150, 150)) };

            var titleStack = new StackPanel();
            titleStack.Children.Add(panelTitle);
            titleStack.Children.Add(unreadHint);

            markAllButton = new UiButton
            {
                Padding = new Thickness(12, 7, 12, 7), CornerRadius = new CornerRadius(16),
                Background = new SolidColorBrush(Color.FromRgb(45, 45, 48)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(64, 64, 68)), BorderThickness = new Thickness(1),
                Foreground = Brushes.White, FontSize = 12, Cursor = System.Windows.Input.Cursors.Hand,
                HorizontalAlignment = HorizontalAlignment.Right,
                Content = new WinTextBlock { Text = "全部已读" }
            };
            markAllButton.Click += delegate { center.MarkAllRead(); };

            var header = new DockPanel { Margin = new Thickness(0, 0, 0, 16) };
            DockPanel.SetDock(markAllButton, Dock.Right);
            header.Children.Add(markAllButton);
            header.Children.Add(titleStack);

            itemsPanel = new StackPanel();
            placeholder = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 40, 0, 40) };
            placeholder.Children.Add(new SymbolIcon(UiSymbolRegular.Alert24) { FontSize = 44, Foreground = new SolidColorBrush(Color.FromRgb(120, 120, 128)), HorizontalAlignment = HorizontalAlignment.Center });
            emptyHint = new WinTextBlock
            {
                Margin = new Thickness(0, 14, 0, 0), TextAlignment = TextAlignment.Center,
                Foreground = new SolidColorBrush(Color.FromRgb(150, 150, 150)), FontSize = 12
            };
            placeholder.Children.Add(emptyHint);

            var rootPanel = new StackPanel { Margin = new Thickness(42, 16, 42, 20) };
            rootPanel.Children.Add(header);
            rootPanel.Children.Add(itemsPanel);
            rootPanel.Children.Add(placeholder);

            var listScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                CanContentScroll = false,
                PanningMode = PanningMode.VerticalOnly,
                Content = rootPanel
            };

            Page = new Page { Content = listScroll };
            center.PropertyChanged += delegate { Sync(); };
            center.Items.CollectionChanged += delegate { RebuildItems(); Sync(); };
            Sync();
            RebuildItems();
        }

        public void RenderLanguage(bool english)
        {
            panelTitle.Text = english ? "Notifications" : "通知";
            bellLabel.Text = english ? "Notifications" : "通知";
            markAllButton.Content = new WinTextBlock { Text = english ? "Mark all read" : "全部已读" };
            emptyHint.Text = english ? "No notifications yet." : "暂无通知。";
        }

        private void AttachBadge()
        {
            var icon = FindVisualChild<SymbolIcon>(bellItem);
            if (icon == null) return;
            DependencyObject host = icon;
            while (host != null && !(host is Panel)) host = VisualTreeHelper.GetParent(host);
            var panel = host as Panel;
            if (panel == null) return;
            if (!panel.Children.Contains(badgeBorder)) panel.Children.Add(badgeBorder);
            badgeBorder.HorizontalAlignment = HorizontalAlignment.Right;
            badgeBorder.VerticalAlignment = VerticalAlignment.Top;
            badgeBorder.Margin = new Thickness(2, -6, -6, 0);
        }

        private static T FindVisualChild<T>(DependencyObject root) where T : DependencyObject
        {
            int count = VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                if (child is T matched) return matched;
                var nested = FindVisualChild<T>(child);
                if (nested != null) return nested;
            }
            return null;
        }

        private void Sync()
        {
            badgeBorder.Visibility = center.HasUnread ? Visibility.Visible : Visibility.Collapsed;
            badgeText.Text = center.UnreadCount > 99 ? "99+" : center.UnreadCount.ToString();
            markAllButton.IsEnabled = center.HasUnread;
            unreadHint.Text = center.HasUnread ? (center.UnreadCount + (center.UnreadCount > 1 ? " 条未读" : " 条未读")) : "";
        }

        private void RebuildItems()
        {
            itemsPanel.Children.Clear();
            foreach (var item in watched) item.PropertyChanged -= OnItemChanged;
            watched.Clear();

            for (int i = 0; i < center.Items.Count; i++)
            {
                var item = center.Items[i];
                item.PropertyChanged += OnItemChanged;
                watched.Add(item);
                var entry = BuildEntry(item);
                itemsPanel.Children.Add(entry);
                if (i == 0) AnimateEntry(entry);
            }
            placeholder.Visibility = center.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void OnItemChanged(object sender, PropertyChangedEventArgs e) { RebuildItems(); }

        private Border BuildEntry(NotificationItem item)
        {
            bool unread = !item.IsRead;
            var cardBackground = unread ? Color.FromRgb(48, 48, 54) : Color.FromRgb(34, 34, 36);
            var cardBorder = unread ? Color.FromRgb(72, 72, 80) : Color.FromRgb(47, 47, 50);
            var checkColor = unread ? Color.FromRgb(95, 191, 127) : Color.FromRgb(122, 122, 128);
            var titleColor = unread ? Color.FromRgb(255, 255, 255) : Color.FromRgb(217, 217, 221);
            var messageColor = unread ? Color.FromRgb(198, 198, 203) : Color.FromRgb(166, 166, 172);
            var timeColor = unread ? Color.FromRgb(154, 154, 160) : Color.FromRgb(130, 130, 136);

            var check = new SymbolIcon(UiSymbolRegular.Checkmark24)
            {
                Width = 20, Height = 20, Margin = new Thickness(0, 1, 10, 0),
                VerticalAlignment = VerticalAlignment.Top, Foreground = new SolidColorBrush(checkColor)
            };

            var title = new WinTextBlock { Text = item.Title, FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(titleColor), TextWrapping = TextWrapping.Wrap };
            var message = new WinTextBlock { Text = item.Message, FontSize = 12, Foreground = new SolidColorBrush(messageColor), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) };
            var time = new WinTextBlock { Text = item.Time.ToString("HH:mm"), FontSize = 11, Foreground = new SolidColorBrush(timeColor), Margin = new Thickness(0, 3, 0, 0) };

            var text = new StackPanel();
            text.Children.Add(title);
            text.Children.Add(message);
            text.Children.Add(time);

            var dock = new DockPanel();
            DockPanel.SetDock(check, Dock.Left);
            dock.Children.Add(check);
            dock.Children.Add(text);

            return new Border
            {
                Margin = new Thickness(0, 0, 0, 10), Padding = new Thickness(15, 14, 15, 14),
                CornerRadius = new CornerRadius(12), Background = new SolidColorBrush(cardBackground),
                BorderBrush = new SolidColorBrush(cardBorder), BorderThickness = new Thickness(1),
                Child = dock
            };
        }

        private static void AnimateEntry(FrameworkElement entry)
        {
            entry.Opacity = 0;
            var translate = new TranslateTransform(0, 8);
            entry.RenderTransform = translate;
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            entry.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(280)));
            translate.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(280)) { EasingFunction = ease });
        }

        internal void Verify()
        {
            if (!Page.IsLoaded || itemsPanel.Children.Count != 1 || badgeBorder.Visibility != Visibility.Visible) throw new Exception("通知页或角标异常");
            markAllButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            if (center.UnreadCount != 0 || badgeBorder.Visibility != Visibility.Collapsed) throw new Exception("未读状态异常");
        }
    }
}
