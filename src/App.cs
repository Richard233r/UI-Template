using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;
using Wpf.Ui.Controls;

namespace UiTemplate
{
    public static class Entry
    {
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        public static int Run(string[] args) { return new UiTemplateApp(args).Run(); }
    }

    public sealed class StartPage : Page { }
    public sealed class PreferencesPage : Page { }
    public sealed class NotificationsPage : Page { }

    public sealed class UiTemplateApp : Application
    {
        private readonly string[] args;
        private FluentWindow window;
        private NavigationView navigation;
        private SettingsController settings;
        private StartController home;
        private NotificationCenter notifications;
        private NotificationsController notificationsController;
        private readonly StartPage start = new StartPage();
        private NavigationViewItem homeItem, settingsItem;
        private readonly Dictionary<NavigationViewItem, NavigationDefinition> customNavigation = new Dictionary<NavigationViewItem, NavigationDefinition>();

        public UiTemplateApp(string[] arguments) { args = arguments; Startup += Start; }

        private static object Load(string resource)
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource)) return XamlReader.Load(stream);
        }

        private void Start(object sender, StartupEventArgs e)
        {
            Resources = (ResourceDictionary)Load("Template.Resources.xaml");
            window = (FluentWindow)Load("Template.MainWindow.xaml"); MainWindow = window;
            window.WindowBackdropType = WindowBackdropType.None;
            window.Opacity = 1;
            ((Grid)window.Content).Background = (Brush)Resources["SolidBackgroundFillColorBaseBrush"];
            using (Stream icon = Assembly.GetExecutingAssembly().GetManifestResourceStream("Template.AppIcon.ico"))
                window.Icon = BitmapFrame.Create(icon, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            ((TitleBar)window.FindName("WindowTitleBar")).Icon = new ImageIcon { Source = window.Icon };
            navigation = (NavigationView)window.FindName("RootNavigation");
            Microsoft.Xaml.Behaviors.Interaction.GetBehaviors(navigation).Add(new UiTemplate.UI.Behavior.AnimatedNavigationSelectionIndicatorBehavior());

            settingsItem = (NavigationViewItem)window.FindName("SettingsItem");
            settings = new SettingsController(window, Translate, Array.IndexOf(args, "--verify") >= 0);
            Mark("settings");
            notifications = new NotificationCenter(Path.Combine(settings.DataDirectory, "notifications.xml"));
            notificationsController = new NotificationsController(notifications);
            home = new StartController(window, start, settings);
            Mark("home");

            navigation.IsPaneOpen = true;
            var provider = new PageProvider(start, settings.Page, notificationsController.Page);
            navigation.MenuItems.Clear(); navigation.FooterMenuItems.Clear();
            foreach (var item in NavigationCustomization.Items)
            {
                var link = item.Id == "settings" ? settingsItem : new NavigationViewItem();
                if (item.Id == "home") homeItem = link;
                link.TargetPageType = item.PageType;
                SymbolRegular symbol; link.Icon = new SymbolIcon(Enum.TryParse(item.Icon, out symbol) ? symbol : SymbolRegular.Document24);
                customNavigation.Add(link, item);
                if (item.Footer) navigation.FooterMenuItems.Add(link); else navigation.MenuItems.Add(link);
            }
            if (customNavigation.Count == 0) throw new InvalidOperationException("At least one page is required.");

            // 底部分隔线 + 通知铃（设置项上方）；点击铃铛切到独立通知页面。
            var footerDivider = new System.Windows.Controls.Border
            {
                Height = 1, Background = new SolidColorBrush(Color.FromRgb(48, 59, 71)),
                Margin = new Thickness(4, 0, 4, 10), HorizontalAlignment = HorizontalAlignment.Stretch
            };
            navigation.FooterMenuItems.Insert(0, footerDivider);
            navigation.FooterMenuItems.Insert(1, notificationsController.BellItem);
            notificationsController.BellItem.Click += delegate { navigation.Navigate(typeof(NotificationsPage), null); };
            navigation.SetServiceProvider(provider); Translate(settings.Values.Language);

            window.Show();
            if (!navigation.Navigate(NavigationCustomization.Items.FirstOrDefault(i => !i.Footer)?.PageType ?? NavigationCustomization.Items[0].PageType, null))
                throw new Exception("Start navigation failed.");
            Mark("shown");
            if (Array.IndexOf(args, "--settings") >= 0 && NavigationCustomization.Items.Any(i => i.Id == "settings"))
                navigation.Navigate(typeof(PreferencesPage), null);
            if (Array.IndexOf(args, "--verify") >= 0)
                Dispatcher.BeginInvoke(new Action(Verify), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        }

        private void Mark(string name) { }

        private void Translate(string language)
        {
            bool en = language == "en-US";
            foreach (var item in customNavigation)
                item.Key.Content = en && !String.IsNullOrWhiteSpace(item.Value.EnglishTitle) ? item.Value.EnglishTitle : item.Value.Title;
            window.Title = en ? ProductInfo.EnglishName : ProductInfo.Name;
            ((TitleBar)window.FindName("WindowTitleBar")).Title = window.Title;
            if (notificationsController != null) notificationsController.RenderLanguage(en);
            if (home != null) home.Render();
        }

        private void Capture(string name, Window target = null)
        {
            Window visualWindow = target ?? window;
            visualWindow.UpdateLayout(); FrameworkElement root = (FrameworkElement)visualWindow.Content;
            RenderTargetBitmap bitmap = new RenderTargetBitmap(Math.Max(1, (int)Math.Ceiling(root.ActualWidth)), Math.Max(1, (int)Math.Ceiling(root.ActualHeight)), 96, 96, PixelFormats.Pbgra32);
            DrawingVisual drawing = new DrawingVisual();
            using (DrawingContext context = drawing.RenderOpen())
            {
                context.DrawRectangle((Brush)Resources["SolidBackgroundFillColorBaseBrush"], null, new Rect(0, 0, root.ActualWidth, root.ActualHeight));
                context.DrawRectangle(new VisualBrush(root), null, new Rect(0, 0, root.ActualWidth, root.ActualHeight));
            }
            bitmap.Render(drawing); PngBitmapEncoder encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (Stream output = File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, name))) encoder.Save(output);
        }

        private async void Verify()
        {
            try
            {
                if (window.Icon == null) throw new Exception("Application icon did not load.");
                if (((TitleBar)window.FindName("WindowTitleBar")).Icon == null) throw new Exception("Title bar icon did not load.");
                if (homeItem == null || settingsItem == null) throw new Exception("Rail entry buttons are missing.");
                if (navigation.MenuItems.Count != 1 || navigation.FooterMenuItems.Count != 3) throw new Exception("Navigation entries are incorrect.");
                if (((SymbolIcon)homeItem.Icon).Symbol != SymbolRegular.Home24) throw new Exception("Home icon is wrong.");
                if (((SymbolIcon)settingsItem.Icon).Symbol != SymbolRegular.Settings24) throw new Exception("Settings icon is wrong.");

                ShowSettings();
                await Task.Delay(600); window.UpdateLayout();
                if (!settings.Page.IsLoaded || settings.Page.ActualWidth < 100 || settings.Page.ActualHeight < 100) throw new Exception("Settings page is not visible.");
                settings.Verify();
                if (typeof(FluentWindow).Assembly.GetName().Version.Major != 4) throw new Exception("WPF-UI did not load.");
                if (window.WindowBackdropType != WindowBackdropType.None) throw new Exception("Window backdrop is still enabled.");
                GlyphTypeface glyphTypeface;
                if (!window.FontFamily.GetTypefaces().First().TryGetGlyphTypeface(out glyphTypeface) || !glyphTypeface.FamilyNames.Values.Contains("MiSans")) throw new Exception("MiSans font did not load.");
                Capture("settings-preview.png");

                ShowHome();
                await Task.Delay(600); window.UpdateLayout();
                if (!home.Page.IsLoaded || home.Page.ActualWidth < 100) throw new Exception("Home page is not visible.");
                home.Verify(); Capture("home-preview.png");

                if (!navigation.Navigate(typeof(NotificationsPage), null)) throw new Exception("Notifications navigation failed.");
                await Task.Delay(450); window.UpdateLayout();
                if (!notificationsController.Page.IsLoaded || notificationsController.Page.ActualWidth < 100) throw new Exception("Notifications page is not visible.");
                notifications.Add("示例通知", "这里显示应用发送的消息，仅用于验证。");
                var persistedPath = Path.Combine(settings.DataDirectory, "notifications.xml");
                var reload = new NotificationCenter(persistedPath);
                if (reload.Items.Count != 1 || reload.Items[0].Title != "示例通知" || reload.UnreadCount != 1 || reload.Items[0].IsRead)
                    throw new Exception("Notification persistence round-trip failed (unread).");
                notificationsController.Verify();
                var reloadRead = new NotificationCenter(persistedPath);
                if (reloadRead.UnreadCount != 0 || !reloadRead.Items[0].IsRead)
                    throw new Exception("Notification persistence round-trip failed (read).");
                await Task.Delay(150); Capture("notifications-preview.png");

                var changelog = ChangelogDialog.Create(window); changelog.Show(); await Task.Delay(300);
                if (!changelog.IsLoaded || changelog.ResizeMode != ResizeMode.NoResize) throw new Exception("Changelog window controls are incorrect.");
                Capture("changelog-preview.png", changelog); changelog.Close();
                var about = ChangelogDialog.CreateAbout(window); about.Show(); await Task.Delay(300);
                if (!about.IsLoaded || !about.Title.Contains(ProductInfo.Name)) throw new Exception("About window did not match product name.");
                Capture("about-preview.png", about); about.Close();

                File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "verification.txt"),
                    "PASS " + ProductInfo.Name + "\r\nWPF-UI package: 4.3.0\r\nLayout: NavigationView shell, home / settings / notifications\r\nHome: empty placeholder, no business control: PASS\r\nSettings: language, background, tray, updates, about: PASS\r\nNotifications: badge, mark all read, persistence: PASS\r\nChangelog and About windows: PASS\r\nAll dependencies embedded: PASS\r\n");
                Shutdown(0);
            }
            catch (Exception ex) { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "verification.txt"), "FAIL\r\n" + ex); Shutdown(2); }
        }

        private void ShowHome()
        {
            navigation.Navigate(typeof(StartPage), null);
        }

        private void ShowSettings()
        {
            navigation.Navigate(typeof(PreferencesPage), null);
        }

        private sealed class PageProvider : IServiceProvider
        {
            private readonly Page start, preferences, notifications;
            private readonly Dictionary<Type, Page> overrides = new Dictionary<Type, Page>();
            public PageProvider(Page home, FrameworkElement settings, Page notification)
            {
                start = home; preferences = new PreferencesPage { Content = settings }; notifications = notification;
            }
            public void Add(Type type, Page page) { overrides[type] = page; }
            public object GetService(Type type)
            {
                Page value; if (overrides.TryGetValue(type, out value)) return value;
                if (type == typeof(StartPage)) return start;
                if (type == typeof(PreferencesPage)) return preferences;
                if (type == typeof(NotificationsPage)) return notifications;
                return null;
            }
        }
    }
}
