using System.Windows;
using System.Windows.Controls;

namespace UiTemplate
{
    // 纯 UI 模板的默认页面：内容区完全留空，
    // 不放搜索框、卡片、文字、按钮或任何业务控件，供后续自行扩展。
    public sealed class HomePage : Page
    {
        public HomePage()
        {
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
