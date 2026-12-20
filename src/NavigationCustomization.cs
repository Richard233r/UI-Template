using System;
using System.Windows;
using System.Windows.Controls;
using Wpf.Ui.Controls;

namespace UiTemplate
{
    internal sealed class NavigationDefinition
    {
        internal string Id, Title, EnglishTitle, Icon, Content;
        internal bool Footer, ReplaceContent;
        internal Type PageType;
    }

    internal static class NavigationCustomization
    {
        internal static NavigationDefinition[] Items = {
            new NavigationDefinition { Id="home", Title="主页", EnglishTitle="Home", Icon="Home24", PageType=typeof(StartPage) },
            new NavigationDefinition { Id="settings", Title="设置", EnglishTitle="Settings", Icon="Settings24", Footer=true, PageType=typeof(PreferencesPage) }
        };

        internal static Page CreatePage(NavigationDefinition item)
        {
            var page = (Page)Activator.CreateInstance(item.PageType);
            var body = new StackPanel { Margin = new Thickness(42,24,42,28) };
            var title = new System.Windows.Controls.TextBlock { Text=item.Title, FontSize=26, FontWeight=FontWeights.SemiBold, TextWrapping=TextWrapping.Wrap, Margin=new Thickness(0,0,0,20) };
            title.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty,"TextFillColorPrimaryBrush"); body.Children.Add(title);
            var text = new System.Windows.Controls.TextBlock { Text=item.Content ?? "", FontSize=14, TextWrapping=TextWrapping.Wrap, LineHeight=24 };
            text.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty,"TextFillColorSecondaryBrush");
            var card = new CardControl { Content=text, Padding=new Thickness(20) }; body.Children.Add(card);
            page.Content = new ScrollViewer { Content=body, VerticalScrollBarVisibility=ScrollBarVisibility.Auto, HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled };
            page.SetResourceReference(Control.FontFamilyProperty,"TextThemeFontFamily"); return page;
        }
    }
}
