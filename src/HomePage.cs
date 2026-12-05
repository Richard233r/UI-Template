using System.Windows;
using System.Windows.Controls;

namespace UiTemplate
{
    // 纯 UI 模板的默认页面：内容区留空，底部放置演示用的暂存 / 保存 / 另存胶囊按钮组。
    // 按钮点击仅向通知中心追加一条通知，不读写任何业务文件。
    public sealed class HomePage : Page
    {
        private readonly NotificationCenter center;

        public HomePage(NotificationCenter center)
        {
            this.center = center;

            var root = new Grid();
            var dock = new DockPanel
            {
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(24, 0, 24, 18)
            };
            var bar = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };

            var stash = new PillSaveButton("暂存", "已暂存", false, () => center.Add("暂存"));
            var save = new PillSaveButton("保存", "已保存", true, () => center.Add("保存"));
            var saveAs = new PillSaveButton("另存", "已另存", false, () => center.Add("另存"));

            bar.Children.Add(stash.Control);
            bar.Children.Add(save.Control);
            bar.Children.Add(saveAs.Control);
            dock.Children.Add(bar);
            root.Children.Add(dock);
            Content = root;
        }

        public void RenderLanguage()
        {
            // 演示按钮文案随主语言固定，无需在此刷新。
        }

        // 模板骨架没有业务数据需要校验，保留空入口供启动流程调用。
        internal void Verify() { }
    }
}
