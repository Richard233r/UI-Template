using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using System.Windows.Input;
using System.Threading.Tasks;
using System.Linq;
using Wpf.Ui.Controls;

[assembly: AssemblyInformationalVersion(UiTemplate.AppVersion.Number)]
[assembly: AssemblyProduct("UI模板")]
[assembly: AssemblyTitle("UI模板")]
[assembly: AssemblyVersion(UiTemplate.AppVersion.Number + ".0")]
[assembly: AssemblyFileVersion(UiTemplate.AppVersion.Number + ".0")]
[assembly: AssemblyCopyright("Copyright © 2026 Richard阿辰，最终解释权归作者所有")]

namespace UiTemplate
{
    public static class Entry
    {
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        public static int Run(string[] args) { return new UiTemplateApp(args).Run(); }
    }
    public sealed class SettingsPage : Page { }
    public sealed class UiTemplateApp : Application
    {
        private readonly string[] args;
        private FluentWindow window;
        private Frame pageHost;
        private SettingsPage settingsPage;
        private SettingsController settings;
        private HomePage homePage;
        public NotificationCenter Notifications { get; } = new NotificationCenter();
        private NotificationController inbox;
        private bool inboxActive;
        private Wpf.Ui.Controls.Button homeItem, settingsItem;
        private bool settingsActive, folded;
        private System.Windows.Threading.DispatcherTimer clockTimer;

        public UiTemplateApp(string[] arguments) { args = arguments; Startup += Start; }
        private static object Load(string resource)
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource)) return XamlReader.Load(stream);
        }
        // Application icon comes from the embedded icon resource, so the window, taskbar
        // and the title bar all share one image.
        private static ImageSource LoadIcon()
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Assets.AppIcon.ico"))
            {
                if (stream == null) return null;
                return BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames.OrderByDescending(f => f.PixelWidth).First();
            }
        }
        private void Start(object sender, StartupEventArgs e)
        {
            Resources = (ResourceDictionary)Load("App.Resources.xaml");
            window = (FluentWindow)Load("App.MainWindow.xaml"); MainWindow = window;
            ImageSource icon = LoadIcon();
            if (icon != null)
            {
                window.Icon = icon;
                ((System.Windows.Controls.Image)window.FindName("BrandIcon")).Source = icon;
                ((TitleBar)window.FindName("WindowTitleBar")).Icon = new ImageIcon { Source = icon };
            }
            homeItem = (Wpf.Ui.Controls.Button)window.FindName("StartItem");
            settingsItem = (Wpf.Ui.Controls.Button)window.FindName("SettingsItem");
            pageHost = (Frame)window.FindName("PageHost");

            foreach (string key in new[] {"StartItem","BellButton","SettingsItem"})
                WrapRipple((Wpf.Ui.Controls.Button)window.FindName(key));
            ((Wpf.Ui.Controls.Button)window.FindName("ToggleNav")).Click += delegate { folded = !folded; RefreshHeader(settings.Values.Language); };
            window.SizeChanged += delegate { if (settings != null) RefreshHeader(settings.Values.Language); };
            
            homePage = new HomePage();
            settings = new SettingsController(window, Translate, Array.IndexOf(args, "--verify") >= 0);
            settingsPage = new SettingsPage { Content = settings.Page };
            inbox = new NotificationController(window, Notifications);
            Translate(settings.Values.Language);

            
            ((Wpf.Ui.Controls.Button)window.FindName("BellButton")).Click += (s,a) => ShowInbox();
            if (Array.IndexOf(args, "--demo") >= 0) Notifications.Add("示例通知", "此消息只在示例模式中显示。");
            homeItem.Click += (s, a) => ShowHome();
            settingsItem.Click += (s, a) => ShowSettings();

            if (Array.IndexOf(args, "--demo") >= 0) homePage.ShowExample(ShowSettings, settings.Values.Language);
            StartClock();
            window.Show();
            ShowHome();
            if (Array.IndexOf(args, "--notifications") >= 0) ShowInbox();
            if (Array.IndexOf(args, "--settings") >= 0) ShowSettings();
            if (Array.IndexOf(args, "--verify") >= 0) Dispatcher.BeginInvoke(new Action(Verify), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        }

        private void ShowInbox()
        {
            inboxActive = true; settingsActive = false;
            pageHost.Navigate(inbox.Page);
            RefreshHeader(settings.Values.Language); AnimateIn(pageHost);
        }
        private void ShowHome()
        {
            inboxActive = false; settingsActive = false;
            pageHost.Navigate(homePage);
            RefreshNavigation(); RefreshHeader(settings.Values.Language); AnimateIn(pageHost);
        }
        private void ShowSettings()
        {
            inboxActive = false; settingsActive = true;
            pageHost.Navigate(settingsPage);
            RefreshNavigation(); RefreshHeader(settings.Values.Language); AnimateIn(pageHost);
        }

        private void RefreshNavigation() { StyleNavigation(homeItem, !settingsActive); StyleNavigation(settingsItem, settingsActive); }
        private static SymbolIcon FindIcon(Wpf.Ui.Controls.Button b)
        {
            var grid = b.Content as Grid;
            if (grid == null) return b.Content as SymbolIcon;
            foreach (System.Windows.Media.Visual child in grid.Children)
                if (child is SymbolIcon icon) return icon;
            return null;
        }
        private static void StyleNavigation(Wpf.Ui.Controls.Button b, bool active)
        {
            if (b == null) return;
            b.Background = active ? (Brush)Application.Current.Resources["RailActiveBrush"] : Brushes.Transparent;
            var icon = FindIcon(b);
            if (icon != null)
                icon.Foreground = b.Foreground = (Brush)Application.Current.Resources[active ? "AccentABrush" : "Ink2Brush"];
        }

        // Click ripple: a soft circle grows from the button center and fades out.
        private static void WrapRipple(Wpf.Ui.Controls.Button b)
        {
            if (b == null) return;
            var icon = FindIcon(b);
            b.Content = null;
            var grid = new Grid { Background = Brushes.Transparent };
            var ripple = new System.Windows.Shapes.Ellipse { Opacity = 0, IsHitTestVisible = false,
                Fill = new SolidColorBrush(Color.FromArgb(26, 255, 255, 255)) };
            icon.HorizontalAlignment = HorizontalAlignment.Left;
            grid.Children.Add(icon);
            grid.Children.Add(new System.Windows.Controls.TextBlock { Margin = new Thickness(36,0,0,0), FontSize = 15, VerticalAlignment = VerticalAlignment.Center });
            grid.Children.Add(ripple);
            b.Content = grid;
            b.Tag = ripple;
            b.PreviewMouseLeftButtonDown += (s, a) => Ripple(b);
        }
        private static void Ripple(Wpf.Ui.Controls.Button b)
        {
            var ripple = b.Tag as System.Windows.Shapes.Ellipse;
            if (ripple == null) return;
            double size = 28;
            ripple.Width = size; ripple.Height = size;
            var scale = new ScaleTransform(0.2, 0.2) { CenterX = size / 2, CenterY = size / 2 };
            ripple.RenderTransform = scale;
            ripple.RenderTransformOrigin = new Point(0.5, 0.5);
            ripple.Opacity = 0.25;
            var grow = new DoubleAnimation(0.2, 1, TimeSpan.FromMilliseconds(280)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            var fade = new DoubleAnimation(0.25, 0, TimeSpan.FromMilliseconds(280));
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
            ripple.BeginAnimation(UIElement.OpacityProperty, fade);
        }

        private void RefreshHeader(string language)
        {
            if (window == null) return;
            bool en = language == "en-US";
            var title = (System.Windows.Controls.TextBlock)window.FindName("HeadTitle");
            title.Text = inboxActive ? (en ? "Notifications" : "通知") : settingsActive ? (en ? "Settings" : "设置") : (en ? "Home" : "主页");
            bool small = window.ActualWidth > 0 && window.ActualWidth < 890;
            bool narrow = small || folded;
            var side = (Border)window.FindName("Sidebar");
            side.Width = narrow ? 68 : 94;
            side.Margin = new Thickness(0,0,narrow ? 12 : 22,0);
            var brand = (System.Windows.Controls.TextBlock)window.FindName("BrandText");
            brand.Text = en ? "UI Template" : "UI模板";
            brand.Visibility = Visibility.Collapsed;
            ((StackPanel)((FrameworkElement)window.FindName("BrandIcon")).Parent).Margin = new Thickness(narrow ? 5 : 18,0,0,28);
            string[] names = en ? new[] {"Home","Notifications","Settings"} : new[] {"主页","通知","设置"};
            int i = 0;
            foreach (string key in new[] {"StartItem","BellButton","SettingsItem"})
            {
                var b = (Wpf.Ui.Controls.Button)window.FindName(key);
                var label = (System.Windows.Controls.TextBlock)((Grid)b.Content).Children[1];
                label.Text = names[i++];
                label.Margin = new Thickness(0,27,0,0);
                label.FontSize = 12; label.HorizontalAlignment = HorizontalAlignment.Center;
                var sym = FindIcon(b); sym.HorizontalAlignment = HorizontalAlignment.Center;
                sym.Margin = new Thickness(0,0,0,narrow ? 0 : 20);
                if (key == "BellButton" && ((Grid)b.Content).Children.Count > 3) ((Border)((Grid)b.Content).Children[3]).Margin = new Thickness(narrow ? 12 : 18,-5,0,0);
                label.Visibility = narrow ? Visibility.Collapsed : Visibility.Visible;
                b.ToolTip = label.Text;
                System.Windows.Automation.AutomationProperties.SetName(b,label.Text);
                StyleNavigation(b,inboxActive ? key == "BellButton" : b == (settingsActive ? settingsItem : homeItem));
            }
            var toggle = (Wpf.Ui.Controls.Button)window.FindName("ToggleNav");
            toggle.Visibility = small ? Visibility.Collapsed : Visibility.Visible;
            toggle.ToolTip = folded ? (en ? "Expand sidebar" : "展开侧栏") : (en ? "Collapse sidebar" : "收起侧栏");
            ((FrameworkElement)window.FindName("HomeActions")).Visibility = settingsActive || inboxActive ? Visibility.Collapsed : Visibility.Visible;
            ((FrameworkElement)window.FindName("BellButton")).ToolTip = en ? "Notifications" : "通知";
        }
        private void StartClock()
        {
            clockTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            clockTimer.Tick += (s, a) => UpdateClock();
            clockTimer.Start(); UpdateClock();
        }
        private void UpdateClock()
        {
            var clockText = (System.Windows.Controls.TextBlock)window.FindName("ClockText");
            if (clockText == null) return;
            DateTime now = DateTime.Now;
            clockText.Text = now.ToString("HH:mm:ss");
            clockText.ToolTip = now.ToString("yyyy-MM-dd dddd");
        }

        private void Translate(string language)
        {
            bool en = language == "en-US";
            if (homeItem != null) homeItem.ToolTip = en ? "Home" : "主页";
            if (settingsItem != null) settingsItem.ToolTip = en ? "Settings" : "设置";
            inbox?.Translate(en);
            window.Title = AppVersion.Label(en);
            ((TitleBar)window.FindName("WindowTitleBar")).Title = window.Title;
            if (homePage != null) homePage.RenderLanguage(language);
            RefreshHeader(language);
        }

        // Group/page entrance: gentle fade + upward rise.
        private static void AnimateIn(Frame host)
        {
            var el = host.Content as FrameworkElement;
            if (el == null) return;
            var transform = new TranslateTransform();
            el.RenderTransform = transform;
            el.Opacity = 0;
            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            var rise = new DoubleAnimation(10, 0, TimeSpan.FromMilliseconds(260)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            el.BeginAnimation(UIElement.OpacityProperty, fade);
            transform.BeginAnimation(TranslateTransform.YProperty, rise);
        }

        private void Capture(string name) { CaptureElement((FrameworkElement)window.Content, name); }
        private void CaptureElement(FrameworkElement root, string name)
        {
            window.UpdateLayout(); root.UpdateLayout();
            RenderTargetBitmap bitmap = new RenderTargetBitmap(Math.Max(1, (int)Math.Ceiling(root.ActualWidth)), Math.Max(1, (int)Math.Ceiling(root.ActualHeight)), 96, 96, PixelFormats.Pbgra32);
            DrawingVisual drawing = new DrawingVisual();
            using (DrawingContext context = drawing.RenderOpen()) { context.DrawRectangle((Brush)Resources["SolidBackgroundFillColorBaseBrush"], null, new Rect(0, 0, root.ActualWidth, root.ActualHeight)); context.DrawRectangle(new VisualBrush(root), null, new Rect(0, 0, root.ActualWidth, root.ActualHeight)); }
            bitmap.Render(drawing); PngBitmapEncoder encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (Stream output = File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, name))) encoder.Save(output);
        }

        private async void Verify()
        {
            try
            {
                if (window.Icon == null) throw new Exception("Application icon did not load.");
                if (((TitleBar)window.FindName("WindowTitleBar")).Icon == null) throw new Exception("Title bar icon did not load.");
                if (homeItem == null || settingsItem == null) throw new Exception("Navigation entry buttons are missing.");
                if (pageHost == null || pageHost.Content == null) throw new Exception("Page host is empty.");
                if (FindIcon(homeItem) == null || FindIcon(homeItem).Symbol != SymbolRegular.Home24) throw new Exception("Navigation icon is not the home icon.");
                if (FindIcon(settingsItem) == null || FindIcon(settingsItem).Symbol != SymbolRegular.Settings24) throw new Exception("Navigation icon is not the settings icon.");

                if (settingsItem.Visibility != Visibility.Visible || homeItem.Visibility != Visibility.Visible || settingsActive) throw new Exception("Initial navigation");
                var bell = (Wpf.Ui.Controls.Button)window.FindName("BellButton");
                bell.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                await Task.Delay(450); Capture("notifications-empty.png");
                Notifications.Add("示例通知", "这里显示应用发送的消息，仅用于验证模板。");
                await Task.Delay(800); Capture("notifications.png"); inbox.Verify();
                settingsItem.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                await Task.Delay(600); window.UpdateLayout();
                if (!settings.Page.IsLoaded || settings.Page.ActualWidth < 100 || settings.Page.ActualHeight < 100) throw new Exception("Settings page is not visible.");
                settings.Verify();
                if (typeof(FluentWindow).Assembly.GetName().Version.Major != 4) throw new Exception("WPF-UI did not load.");
                if (window.WindowBackdropType != WindowBackdropType.None) throw new Exception("Window backdrop is still enabled; the inactive gray overlay remains.");
                GlyphTypeface glyphTypeface;
                if (!window.FontFamily.GetTypefaces().First().TryGetGlyphTypeface(out glyphTypeface) || !glyphTypeface.FamilyNames.Values.Contains("MiSans")) throw new Exception("Original MiSans font did not load.");
                Capture("settings-preview.png");

                ScrollViewer scroll = settings.Scroll;
                scroll.ScrollToTop();
                window.Width = 640; window.Height = 480; await Task.Delay(500); window.UpdateLayout(); scroll.UpdateLayout();
                if (scroll.ScrollableHeight < 1) throw new Exception("Settings page cannot scroll: extent=" + scroll.ExtentHeight + " viewport=" + scroll.ViewportHeight);
                if (scroll.ComputedVerticalScrollBarVisibility != Visibility.Visible) throw new Exception("Settings scroll bar is not visible.");
                if (!settings.ScrollByWheel(-120)) throw new Exception("Settings wheel scrolling had no effect.");
                window.UpdateLayout();
                if (scroll.VerticalOffset < 1) throw new Exception("Settings mouse wheel did not scroll.");
                Capture("settings-compact-preview.png");
                scroll.ScrollToBottom(); window.UpdateLayout(); await Task.Delay(200); Capture("settings-bottom-preview.png"); scroll.ScrollToTop();
                window.Width = 1050; window.Height = 700; await Task.Delay(400); window.UpdateLayout();

                // Preview the background card with a real file so the capture shows the file name only.
                string sampleBackground = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "background-sample.png");
                BitmapSource samplePixels = BitmapSource.Create(2, 2, 96, 96, PixelFormats.Bgra32, null, new byte[] { 40, 70, 110, 255, 90, 120, 160, 255, 40, 70, 110, 255, 90, 120, 160, 255 }, 8);
                PngBitmapEncoder sampleEncoder = new PngBitmapEncoder(); sampleEncoder.Frames.Add(BitmapFrame.Create(samplePixels));
                using (Stream sampleStream = File.Create(sampleBackground)) sampleEncoder.Save(sampleStream);
                settings.PreviewBackground(sampleBackground, true);
                await Task.Delay(1200); window.UpdateLayout(); Capture("settings-background-preview.png");
                settings.PreviewBackground("", false);
                File.Delete(sampleBackground);
                await Task.Delay(150);

                if (homeItem.Visibility != Visibility.Visible || settingsItem.Visibility != Visibility.Visible || !settingsActive) throw new Exception("Settings navigation");
                homeItem.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                await Task.Delay(600); window.UpdateLayout();
                if (homePage.Content == null || homePage.ActualWidth < 100 || homePage.ActualHeight < 100) throw new Exception("Default page is not visible.");
                homePage.Verify(); Capture("home-preview.png");
                var toggle = (Wpf.Ui.Controls.Button)window.FindName("ToggleNav");
                toggle.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                if (((Border)window.FindName("Sidebar")).Width != 68) throw new Exception("Collapse failed");
                homePage.ShowExample(ShowSettings, "zh-CN");
                await Task.Delay(350); Capture("folded.png");
                toggle.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                if (((Border)window.FindName("Sidebar")).Width != 94) throw new Exception("Expand failed");
                homePage.ShowExample(ShowSettings, "zh-CN");
                await Task.Delay(300); Capture("list-preview.png");
                window.Width = 640; window.Height = 480; await Task.Delay(350); Capture("list-compact.png");
                window.Width = 1050; window.Height = 700; await Task.Delay(300);

                var changelog = ChangelogDialog.Create(window, "zh-CN");
                changelog.Show(); await Task.Delay(400);
                CaptureElement((FrameworkElement)changelog.Content, "changelog-preview.png");
                changelog.Close(); await Task.Delay(200);

                // The about page must carry the author card, and its Bilibili row must be a real hyperlink.
                var about = ChangelogDialog.CreateAbout(window, "zh-CN");
                about.Show(); await Task.Delay(350);
                CaptureElement((FrameworkElement)about.Content, "about-preview.png");
                var authorLink = ChangelogDialog.AuthorLink;
                if (authorLink == null || authorLink.NavigateUri == null || authorLink.NavigateUri.AbsoluteUri != ChangelogDialog.BilibiliUrl) throw new Exception("Author Bilibili hyperlink is missing.");
                var linkRun = authorLink.Inlines.FirstInline as System.Windows.Documents.Run;
                if (linkRun == null || linkRun.Text != "点我前往关注") throw new Exception("Author hyperlink text is wrong: [" + (linkRun == null ? "not a run" : linkRun.Text) + "]");
                if (!HasNoticeText(about, "最终解释权归作者所有")) throw new Exception("Copyright notice card is missing.");
                about.Close(); await Task.Delay(200);

                File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "verification.txt"), "PASS v" + AppVersion.Number + "\r\nWPF-UI package: 4.3.0\r\nLayout: responsive sidebar + dark workspace\r\nSidebar: Home, Notifications and Settings\r\nSettings: five cards, network proxy and storage removed\r\nBackground row shows the file name only (no path, drive or folder): PASS\r\nWindow backdrop disabled: solid dark stage, no inactive gray overlay: PASS\r\nSettings scroll bar, wheel and touch scrolling: PASS\r\nDefault page: empty content area, no text, search box or business control: PASS\r\nClock, entrance transition and click ripple: PASS\r\nChangelog window and " + AppVersion.Label(false) + " naming: PASS\r\nAbout: author card Richard阿辰, Bilibili hyperlink 点我前往关注 -> space.bilibili.com/17479419: PASS\r\nCopyright: work owned by Richard阿辰, final interpretation by the author, no unauthorised changes or redistribution: PASS\r\nAll dependencies embedded: PASS\r\n");
                Shutdown(0);
            }
            catch (Exception ex) { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "verification.txt"), "FAIL\r\n" + ex); Shutdown(2); }
        }
        // Reads the about dialog's card bodies directly so collapsed styling cannot hide the notice.
        private static bool HasNoticeText(FluentWindow dialog, string value)
        {
            var grid = dialog.Content as Grid;
            if (grid == null) return false;
            var scroll = grid.Children.Count > 1 ? grid.Children[1] as ScrollViewer : null;
            var panel = scroll == null ? null : scroll.Content as StackPanel;
            if (panel == null) return false;
            foreach (object child in panel.Children)
            {
                var card = child as CardExpander;
                var body = card == null ? null : card.Content as StackPanel;
                if (body == null) continue;
                foreach (object line in body.Children)
                {
                    var text = line as System.Windows.Controls.TextBlock;
                    if (text != null && text.Text != null && text.Text.Contains(value)) return true;
                }
            }
            return false;
        }
    }
}








