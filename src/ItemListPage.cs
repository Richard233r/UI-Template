using System.Windows;
using System.Windows.Controls;

namespace ItemViewer
{
    // 纯 UI 模板的默认页面：内容区完全留空，
    // 不放搜索框、卡片、文字或任何业务控件，供后续自行扩展。
    public sealed class ItemListPage : Page
    {
        private readonly ViewerSettings settings;

        public ItemListPage(Window target, ViewerSettings preferences, string dataDirectory)
        {
            settings = preferences;
            Content = new Grid();
        }

        public void RenderLanguage()
        {
            // 空白占位页，无需文案刷新。
        }

        // 模板骨架没有业务数据需要校验，保留空入口供启动流程调用。
        internal void Verify() { }
    }
}
