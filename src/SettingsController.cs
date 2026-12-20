using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Xml.Linq;

namespace UiTemplate
{
    public sealed class TemplateSettings
    {
        public string Language = "zh-CN", ImagePath = "", Stretch = "UniformToFill";
        public bool BackgroundEnabled, ExitToTray;
        public double Opacity = 0.35;
        public string BannerImagePath = "";
        public static TemplateSettings Load(string path)
        {
            TemplateSettings s = new TemplateSettings();
            if (!File.Exists(path)) return s;
            XElement e = XElement.Load(path);
            s.Language = (string)e.Element("Language") == "en-US" ? "en-US" : "zh-CN";
            s.ImagePath = (string)e.Element("ImagePath") ?? "";
            s.Stretch = (string)e.Element("Stretch") ?? s.Stretch;
            s.BackgroundEnabled = (bool?)e.Element("BackgroundEnabled") ?? false;
            s.ExitToTray = (bool?)e.Element("ExitToTray") ?? false;
            s.Opacity = Math.Max(0, Math.Min(1, (double?)e.Element("Opacity") ?? 0.35));
            s.BannerImagePath = (string)e.Element("BannerImagePath") ?? "";
            if (double.IsNaN(s.Opacity) || double.IsInfinity(s.Opacity)) s.Opacity = 0.35;
            return s;
        }
        public void Save(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            XElement e = new XElement("Settings", new XElement("Language", Language), new XElement("ImagePath", ImagePath), new XElement("Stretch", Stretch),
                new XElement("BackgroundEnabled", BackgroundEnabled), new XElement("ExitToTray", ExitToTray),
                new XElement("Opacity", Opacity), new XElement("BannerImagePath", BannerImagePath));
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try { e.Save(temporary); if (File.Exists(path)) File.Replace(temporary, path, null); else File.Move(temporary, path); }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
    }

    public sealed partial class SettingsController : IDisposable
    {
        private readonly Window window;
        private readonly TemplateSettings settings;
        private readonly string configPath;
        private readonly Action<string> translateNavigation;
        private readonly StackPanel content;
        private readonly ScrollViewer scroll;
        private readonly FrameworkElement navigationViewport;
        private readonly Image background;
        private System.Windows.Forms.NotifyIcon tray;
        private bool reallyExit, loading;
        private string imageError = "";
        public FrameworkElement Page { get; private set; }
        public ScrollViewer Scroll { get { return scroll; } }
        public int SectionCount { get; private set; }
        public TemplateSettings Values { get { return settings; } }
        public string DataDirectory { get { return Path.GetDirectoryName(configPath); } }
        public SettingsController(Window target, Action<string> translate, bool verification)
        {
            window = target; translateNavigation = translate;
            configPath = Path.Combine(verification ? Path.Combine(Path.GetTempPath(), ProductInfo.SettingsFolder + "-verify-" + Guid.NewGuid().ToString("N")) : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), ProductInfo.SettingsFolder), "settings.xml");
            try { settings = TemplateSettings.Load(configPath); } catch { settings = new TemplateSettings(); }
            background = (Image)window.FindName("BackgroundImage");
            using (Stream stream = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("Template.Pages.CommonSettingsPage.xaml")) Page = (FrameworkElement)System.Windows.Markup.XamlReader.Load(stream);
            scroll = (ScrollViewer)Page;
            content = (StackPanel)Page.FindName("SettingsContent");
            navigationViewport = (FrameworkElement)window.FindName("RootNavigation");
            navigationViewport.SizeChanged += delegate { ResizeScrollViewport(); };
            window.Loaded += delegate { ResizeScrollViewport(); };
            scroll.PreviewMouseWheel += delegate(object sender, MouseWheelEventArgs e)
            {
                if (scroll.ScrollableHeight <= 0) return;
                double targetOffset = Math.Max(0, Math.Min(scroll.ScrollableHeight, scroll.VerticalOffset - e.Delta));
                if (Math.Abs(targetOffset - scroll.VerticalOffset) > 0.1) { scroll.ScrollToVerticalOffset(targetOffset); e.Handled = true; }
            };
            ApplyBackground(); Render(); translateNavigation(settings.Language);
            window.Closing += delegate(object sender, System.ComponentModel.CancelEventArgs e)
            {
                if (!reallyExit && settings.ExitToTray)
                {
                    try { EnsureTray(); window.Hide(); e.Cancel = true; } catch { e.Cancel = false; }
                }
            };
            window.Closed += delegate { Dispose(); };
        }
        private string L(string zh, string en) { return settings.Language == "en-US" ? en : zh; }
        private void ResizeScrollViewport()
        {
            if (navigationViewport.ActualHeight > 1) scroll.MaxHeight = navigationViewport.ActualHeight;
        }
        private void Save()
        {
            try { settings.Save(configPath); }
            catch (Exception ex) { MessageBox.Show(window, L("无法保存设置：", "Cannot save settings: ") + ex.Message, L("设置", "Settings"), MessageBoxButton.OK, MessageBoxImage.Warning); }
        }
        public void SaveValues() { Save(); }
        private void Heading(string title)
        {
            TextBlock heading = new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, FontSize = 18, Margin = new Thickness(0, 0, 0, 12) };
            heading.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorPrimaryBrush");
            content.Children.Add(heading);
        }
        private ComboBox Combo(string[] names, string[] values, string selected, Action<string> changed)
        {
            ComboBox box = new ComboBox { MinWidth = 180, MaxWidth = 280, HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(8, 5, 8, 5) };
            for (int i = 0; i < names.Length; i++) { ComboBoxItem item = new ComboBoxItem { Content = names[i], Tag = values[i] }; box.Items.Add(item); if (selected == values[i]) box.SelectedItem = item; }
            if (box.SelectedItem == null) box.SelectedIndex = 0;
            box.SelectionChanged += delegate { if (!loading) changed((string)((ComboBoxItem)box.SelectedItem).Tag); }; return box;
        }
        private void ApplyBackground()
        {
            imageError = ""; background.Source = null;
            if (!string.IsNullOrEmpty(settings.ImagePath))
            {
                try
                {
                    BitmapImage bitmap = new BitmapImage(); bitmap.BeginInit(); bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    using (FileStream stream = File.OpenRead(settings.ImagePath)) { bitmap.StreamSource = stream; bitmap.EndInit(); }
                    bitmap.Freeze(); background.Source = bitmap;
                }
                catch (Exception ex) { imageError = ex.Message; }
            }
            Stretch mode; background.Stretch = Enum.TryParse<Stretch>(settings.Stretch, out mode) ? mode : Stretch.UniformToFill;
            background.Opacity = settings.Opacity;
            bool enabled = settings.BackgroundEnabled && background.Source != null;
            background.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
            
        }
        private void EnsureTray()
        {
            if (tray != null) return;
            tray = new System.Windows.Forms.NotifyIcon { Icon = System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location), Text = ProductInfo.Name.Length > 63 ? ProductInfo.Name.Substring(0, 63) : ProductInfo.Name, Visible = true };
            System.Windows.Forms.ContextMenuStrip menu = new System.Windows.Forms.ContextMenuStrip();
            menu.Items.Add(L("打开", "Open"), null, delegate { ShowWindow(); });
            menu.Items.Add(L("退出", "Exit"), null, delegate { reallyExit = true; window.Close(); });
            tray.ContextMenuStrip = menu; tray.DoubleClick += delegate { ShowWindow(); };
        }
        private void ShowWindow() { window.Show(); if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal; window.Activate(); }
        public void Dispose() { if (tray != null) { tray.Visible = false; if (tray.ContextMenuStrip != null) tray.ContextMenuStrip.Dispose(); tray.Dispose(); tray = null; } }
        public void Verify()
        {
            if (SectionCount != 5 || content.Children.Count != 7) throw new Exception("Expected language, background, tray, updates and about only.");
            string testPath = Path.Combine(DataDirectory, "roundtrip.xml");
            TemplateSettings sample = new TemplateSettings { Language = "en-US", Opacity = 0.73, BackgroundEnabled = true, ExitToTray = true, Stretch = "Uniform", ImagePath = "C:\\example.png" };
            try
            {
                var language = (ComboBox)((Wpf.Ui.Controls.CardControl)content.Children[1]).Content;
                language.SelectedIndex = 1;
                if (settings.Language != "en-US" || ((TextBlock)content.Children[0]).Text != "Software settings" || TemplateSettings.Load(configPath).Language != "en-US") throw new Exception("English language switch failed.");
                language = (ComboBox)((Wpf.Ui.Controls.CardControl)content.Children[1]).Content;
                language.SelectedIndex = 0;
                if (settings.Language != "zh-CN" || ((TextBlock)content.Children[0]).Text != "软件设置") throw new Exception("Chinese language switch failed.");
                sample.Save(testPath); TemplateSettings restored = TemplateSettings.Load(testPath);
                if (restored.Language != "en-US" || restored.Opacity != sample.Opacity || !restored.ExitToTray || restored.ImagePath != sample.ImagePath || restored.Stretch != sample.Stretch || !restored.BackgroundEnabled) throw new Exception("Settings round-trip failed.");
                if (XElement.Load(testPath).Element("Language") == null || XElement.Load(testPath).Element("ProxyMode") != null || XElement.Load(testPath).Element("ProxyAddress") != null) throw new Exception("Language missing or removed settings remain in configuration.");
                new XElement("Settings", new XElement("Language", "en-US"), new XElement("ProxyMode", "Custom"), new XElement("ProxyAddress", "http://127.0.0.1:7890")).Save(testPath);
                TemplateSettings legacy = TemplateSettings.Load(testPath);
                if (legacy.Language != "en-US") throw new Exception("Language setting was not restored.");
                if (((TextBlock)content.Children[0]).Text != "软件设置") throw new Exception("Settings heading changed.");
                byte[] pixels = new byte[] { 20, 90, 180, 255 };
                BitmapSource source = BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgra32, null, pixels, 4);
                PngBitmapEncoder encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(source));
                string imagePath = Path.Combine(DataDirectory, "test-background.png");
                using (Stream output = File.Create(imagePath)) encoder.Save(output);
                settings.ImagePath = imagePath; settings.BackgroundEnabled = true; settings.Opacity = 0.73;
                ApplyBackground();
                if (background.Source == null || background.Visibility != Visibility.Visible || background.Opacity != 0.73) throw new Exception("Background settings did not apply.");
                Render();
                window.UpdateLayout();
                var body = (StackPanel)((Wpf.Ui.Controls.CardExpander)content.Children[2]).Content;
                var opacityRow = (Grid)body.Children[4];
                var opacityPanel = (Grid)opacityRow.Children[1];
                var opacitySlider = (Slider)opacityPanel.Children[0];
                double beforeTrackClick = opacitySlider.Value;
                var trackClick = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
                { RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent };
                opacitySlider.RaiseEvent(trackClick);
                if (!trackClick.Handled || opacitySlider.Value != beforeTrackClick || settings.Opacity != beforeTrackClick)
                    throw new Exception("Opacity slider track click changed the value unexpectedly.");
                var imageControls = (StackPanel)((Grid)body.Children[2]).Children[1];
                var labels = imageControls.Children.OfType<TextBlock>().Select(t => t.Text).ToList();
                if (!labels.Contains(Path.GetFileName(imagePath)) || labels.Any(t => t != null && t.Contains(DataDirectory))
                    || imageControls.Children.OfType<System.Windows.Controls.TextBox>().Any())
                    throw new Exception("Background selection must show filename only.");
                File.Delete(imagePath); // OnLoad must release the original file.
                settings.ImagePath = ""; settings.BackgroundEnabled = false; settings.Opacity = 0.35; ApplyBackground();
                Render();
                EnsureTray();
                if (tray == null || !tray.Visible || tray.ContextMenuStrip.Items.Count != 2) throw new Exception("Tray initialization failed.");
                Dispose();
            }
            finally { if (File.Exists(testPath)) File.Delete(testPath); if (File.Exists(configPath)) File.Delete(configPath); if (Directory.Exists(DataDirectory) && Directory.GetFileSystemEntries(DataDirectory).Length == 0) Directory.Delete(DataDirectory, false); }
        }
    }
}
