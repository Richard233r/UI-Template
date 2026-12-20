using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Linq;
using Wpf.Ui.Controls;
using UiMenuItem = Wpf.Ui.Controls.MenuItem;
using MessageBox = System.Windows.MessageBox;

namespace UiTemplate
{
    // Home banner with local image selection.
    public sealed class StartController
    {
        private readonly Window window;
        private readonly SettingsController appSettings;
        private readonly TemplateSettings settings;
        private readonly StackPanel content;
        private int menuCount;
        public StartPage Page { get; private set; }

        public StartController(Window owner, StartPage page, SettingsController preferences)
        {
            window = owner; Page = page; appSettings = preferences; settings = preferences.Values;
            content = new StackPanel { Margin = new Thickness(42, 16, 42, 12) };
            page.Content = new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
            Render();
        }

        private string L(string zh, string en) { return settings.Language == "en-US" ? en : zh; }
        private static BitmapImage Decode(Stream stream)
        {
            var image = new BitmapImage(); image.BeginInit(); image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = stream; image.EndInit(); image.Freeze(); return image;
        }
        private BitmapSource BannerSource()
        {
            if (!string.IsNullOrEmpty(settings.BannerImagePath) && File.Exists(settings.BannerImagePath))
            {
                try { using (var file = File.OpenRead(settings.BannerImagePath)) return Decode(file); }
                catch { }
            }
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Template.DefaultHome.png")) return Decode(stream);
        }
        private UiMenuItem Menu(string title, SymbolRegular icon, Action action)
        {
            menuCount++;
            var item = new UiMenuItem { Header = title, Icon = new SymbolIcon(icon) };
            item.Click += delegate { action(); }; return item;
        }
        private void RenderBanner()
        {
            var banner = new Border
            {
                Height = 200, CornerRadius = new CornerRadius(12), Margin = new Thickness(0, 0, 0, 12),
                Background = new SolidColorBrush(Color.FromRgb(24, 32, 43)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(48, 255, 255, 255)), BorderThickness = new Thickness(1)
            };
            var menu = new ContextMenu();
            menu.Items.Add(Menu(L("更换背景图片", "Change banner image"), SymbolRegular.Image24, ChooseBanner));
            menu.Items.Add(Menu(L("恢复默认图片", "Restore default image"), SymbolRegular.ArrowCounterclockwise24, delegate
            {
                settings.BannerImagePath = ""; appSettings.SaveValues(); Render();
            }));
            banner.ContextMenu = menu;
            var grid = new Grid { ClipToBounds = true };
            BitmapSource source = BannerSource();
            if (source != null)
            {
                var image = new Border { CornerRadius = new CornerRadius(12), ClipToBounds = true, Background = new ImageBrush(source) { Stretch = Stretch.UniformToFill } };
                grid.Children.Add(image);
                // 底部深色渐变遮罩，保证左下角标题与副标题在图片上可读。
                var shade = new Border
                {
                    CornerRadius = new CornerRadius(12), Background = new LinearGradientBrush
                    {
                        StartPoint = new Point(0, 1), EndPoint = new Point(0, 0),
                        GradientStops = new GradientStopCollection
                        {
                            new GradientStop(Color.FromArgb(170, 0, 0, 0), 0),
                            new GradientStop(Color.FromArgb(0, 0, 0, 0), 0.7)
                        }
                    }
                };
                grid.Children.Add(shade);
            }
            var text = new StackPanel { Margin = new Thickness(28, 0, 28, 24), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom };
            text.Children.Add(new System.Windows.Controls.TextBlock { Text = ProductInfo.Name, FontSize = 28, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White });
            text.Children.Add(new System.Windows.Controls.TextBlock { Text = L("通用 WPF 界面骨架，可自行扩展业务内容", "A reusable WPF UI skeleton, ready for your own content"), FontSize = 13, Foreground = new SolidColorBrush(Color.FromArgb(190, 255, 255, 255)), Margin = new Thickness(0, 6, 0, 0) });
            grid.Children.Add(text); banner.Child = grid; content.Children.Add(banner);
        }
        private void ChooseBanner()
        {
            var picker = new Microsoft.Win32.OpenFileDialog { Title = L("选择背景图片", "Choose banner image"), Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp;*.gif" };
            if (picker.ShowDialog(window) != true) return;
            try
            {
                using (var file = File.OpenRead(picker.FileName)) Decode(file);
                settings.BannerImagePath = picker.FileName; appSettings.SaveValues(); Render();
            }
            catch (Exception ex) { MessageBox.Show(window, ex.Message, L("无法读取图片", "Cannot open image")); }
        }
        public void Render()
        {
            content.Children.Clear(); menuCount = 0; RenderBanner();
        }
        public void Verify()
        {
            if (content.Children.Count != 1 || menuCount != 2) throw new Exception("Main page must contain only the banner and two image actions.");
            var banner = (Border)content.Children[0];
            if (banner.ContextMenu.Items.Count != 2) throw new Exception("Unexpected banner action.");
            var text = (StackPanel)((Grid)banner.Child).Children[2];
            if (text.Children.Count != 2 || ((System.Windows.Controls.TextBlock)text.Children[0]).Text != ProductInfo.Name) throw new Exception("Home banner contains extra text or links.");
            BitmapSource source = BannerSource();
            if (source == null || source.PixelWidth != 1672 || source.PixelHeight != 941) throw new Exception("Supplied default home image did not load.");
            string path = Path.Combine(appSettings.DataDirectory, "main-roundtrip.xml");
            var sample = new TemplateSettings { BannerImagePath = "C:\\example.jpg" };
            try
            {
                sample.Save(path); var restored = TemplateSettings.Load(path);
                if (restored.BannerImagePath != sample.BannerImagePath || XElement.Load(path).Element("BannerImageUrl") != null || XElement.Load(path).Element("CaptureMode") != null)
                    throw new Exception("Removed image or game settings remain in configuration.");
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }
    }
}
