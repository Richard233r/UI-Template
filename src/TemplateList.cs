using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Wpf.Ui.Controls;
using TextBlock = System.Windows.Controls.TextBlock;

namespace UiTemplate
{
    // 自适应三列列表。窄窗口把说明移到标题下方，右侧保留操作区。
    public sealed class TemplateList : Border
    {
        private readonly StackPanel rows = new StackPanel();
        private readonly System.Collections.Generic.List<Action<bool>> layouts = new System.Collections.Generic.List<Action<bool>>();
        private static Brush BrushFor(string key) => (Brush)Application.Current.FindResource(key);
        private static TextBlock Label(string title, int size, string key) => new TextBlock
        {
            Text = title, FontSize = size, Foreground = BrushFor(key),
            VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = title
        };
        public TemplateList(string name, string description, string action)
        {
            CornerRadius = new CornerRadius(16);
            Background = BrushFor("SurfaceBrush");
            VerticalAlignment = VerticalAlignment.Top;
            Child = new ScrollViewer { Content = rows, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, PanningMode = PanningMode.VerticalOnly };
            AddLine(Label(name,14,"Ink2Brush"),Label(description,14,"Ink2Brush"),Label(action,14,"Ink2Brush"),true);
            SizeChanged += delegate { foreach (var layout in layouts) layout(ActualWidth < 710); };
        }
        public static System.Windows.Controls.Button ActionButton(string title, Action click)
        {
            var button = new System.Windows.Controls.Button { Content = title, Style = (Style)Application.Current.FindResource("MintButton") };
            button.Click += delegate { click(); };
            return button;
        }
        public void AddRow(SymbolRegular symbol, string name, string description, FrameworkElement action)
        {
            var first = new DockPanel { VerticalAlignment = VerticalAlignment.Center };
            var icon = new SymbolIcon(symbol) { Foreground = BrushFor("AccentABrush"), FontSize = 25, Margin = new Thickness(3,0,22,0) };
            first.Children.Add(icon);
            var title = Label(name,17,"InkBrush");
            title.FontWeight = FontWeights.SemiBold;
            var labels = new StackPanel();
            labels.Children.Add(title);
            var subtitle = Label(description,12,"Ink3Brush");
            subtitle.Margin = new Thickness(0,4,0,0);
            labels.Children.Add(subtitle);
            first.Children.Add(labels);
            AddLine(first,Label(description,15,"Ink2Brush"),action,false);
            Action<bool> layout = narrow => subtitle.Visibility = narrow ? Visibility.Visible : Visibility.Collapsed;
            layouts.Add(layout); layout(ActualWidth < 710);
        }
        private void AddLine(FrameworkElement first, FrameworkElement middle, FrameworkElement last, bool header)
        {
            var grid = new Grid { Margin = new Thickness(24,0,24,0), MinHeight = header ? 45 : 82 };
            var col = new ColumnDefinition();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(44,GridUnitType.Star) });
            grid.ColumnDefinitions.Add(col);
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(132) });
            Action<bool> layout = narrow =>
            {
                col.Width = new GridLength(narrow ? 0 : 56,GridUnitType.Star);
                middle.Visibility = narrow ? Visibility.Collapsed : Visibility.Visible;
            };
            layouts.Add(layout); layout(ActualWidth < 710);
            last.VerticalAlignment = VerticalAlignment.Center;
            last.HorizontalAlignment = HorizontalAlignment.Center;
            Grid.SetColumn(middle,1); Grid.SetColumn(last,2);
            grid.Children.Add(first); grid.Children.Add(middle); grid.Children.Add(last);
            var band = new Border { Child = grid, Background = header ? BrushFor("ListHeaderBrush") : Brushes.Transparent,
                CornerRadius = header ? new CornerRadius(16,16,0,0) : new CornerRadius(0,0,16,16),
                BorderBrush = BrushFor("DividerBrush") };
            if (!header)
            {
                if (rows.Children.Count > 1)
                {
                    var previous = (Border)rows.Children[rows.Children.Count-1];
                    previous.BorderThickness = new Thickness(0,0,0,1);
                    previous.CornerRadius = new CornerRadius(0);
                }
                band.MouseEnter += delegate { band.Background = BrushFor("RowHoverBrush"); };
                band.MouseLeave += delegate { band.Background = Brushes.Transparent; };
            }
            rows.Children.Add(band);
        }
    }
}
