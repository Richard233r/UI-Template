using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Wpf.Ui.Controls;
using UiButton = Wpf.Ui.Controls.Button;
using TextBlock = System.Windows.Controls.TextBlock;

namespace UiTemplate
{
    // 胶囊保存按钮：复刻 ui-moments「Paper Plane Send」的胶囊形态、按下回弹与文字上下滚动反馈，
    // 按需求去掉纸飞机图标，主按钮为主题色实心，次级为描边悬浮样式。点击后文字切换为完成态，
    // 短暂停留后自动复位；触发回调用于产生通知。
    public sealed class PillSaveButton
    {
        public UiButton Control { get; }

        private readonly TextBlock normalText;
        private readonly TextBlock doneText;
        private readonly TranslateTransform normalTranslate;
        private readonly TranslateTransform doneTranslate;
        private readonly ControlAppearance baseAppearance;
        private readonly Action onActivate;
        private readonly DispatcherTimer resetTimer;
        private bool busy;

        public PillSaveButton(string label, string doneLabel, bool primary, Action onActivate)
        {
            this.onActivate = onActivate;
            baseAppearance = primary ? ControlAppearance.Primary : ControlAppearance.Secondary;

            Control = new UiButton
            {
                Height = 38,
                Padding = new Thickness(20, 0, 20, 0),
                CornerRadius = new CornerRadius(19),
                Appearance = baseAppearance,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(10, 0, 0, 0)
            };
            Control.RenderTransform = new ScaleTransform();

            var labelHost = new Grid { Height = 20, ClipToBounds = true };
            normalTranslate = new TranslateTransform();
            doneTranslate = new TranslateTransform(0, 20);

            normalText = new TextBlock
            {
                Text = label,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                RenderTransform = normalTranslate
            };
            doneText = new TextBlock
            {
                Text = doneLabel,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                Opacity = 0,
                RenderTransform = doneTranslate
            };
            labelHost.Children.Add(normalText);
            labelHost.Children.Add(doneText);
            Control.Content = labelHost;

            resetTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1600) };
            resetTimer.Tick += (sender, args) => Reset();

            Control.PreviewMouseDown += (sender, args) => PressScale(0.95, 100);
            Control.PreviewMouseUp += (sender, args) => PressScale(1, 200);
            Control.Click += (sender, args) => OnClick();
        }

        private void OnClick()
        {
            if (busy) return;
            busy = true;
            onActivate?.Invoke();
            PlayDone();
            resetTimer.Stop();
            resetTimer.Start();
        }

        private void PlayDone()
        {
            // 旧文字上滚淡出，完成态文字自下方滚入。
            AnimateY(normalTranslate, 0, -20, 260);
            normalText.BeginAnimation(UIElement.OpacityProperty, Fade(0, 220));
            AnimateY(doneTranslate, 20, 0, 320);
            doneText.BeginAnimation(UIElement.OpacityProperty, Fade(1, 260));
            // 主按钮完成后反色为次级悬浮样式。
            if (baseAppearance == ControlAppearance.Primary)
                Control.Appearance = ControlAppearance.Secondary;
        }

        private void Reset()
        {
            resetTimer.Stop();
            busy = false;
            normalTranslate.BeginAnimation(TranslateTransform.YProperty, null);
            doneTranslate.BeginAnimation(TranslateTransform.YProperty, null);
            normalText.BeginAnimation(UIElement.OpacityProperty, null);
            doneText.BeginAnimation(UIElement.OpacityProperty, null);
            normalTranslate.Y = 0;
            doneTranslate.Y = 20;
            normalText.Opacity = 1;
            doneText.Opacity = 0;
            Control.Appearance = baseAppearance;
        }

        private void PressScale(double target, int durationMs)
        {
            var scale = (ScaleTransform)Control.RenderTransform;
            var animation = new DoubleAnimation(target, TimeSpan.FromMilliseconds(durationMs))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
        }

        private void AnimateY(TranslateTransform transform, double from, double to, int durationMs)
        {
            var animation = new DoubleAnimation(to, TimeSpan.FromMilliseconds(durationMs))
            {
                EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.3 }
            };
            transform.BeginAnimation(TranslateTransform.YProperty, animation);
        }

        private static DoubleAnimation Fade(double to, int durationMs)
        {
            return new DoubleAnimation(to, TimeSpan.FromMilliseconds(durationMs))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
        }
    }
}
