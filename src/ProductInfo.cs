namespace UiTemplate
{
    internal static class ProductInfo
    {
        internal const string Name = "UI模板3.0";
        internal const string EnglishName = "UI Template 3.0";
        internal const string SettingsFolder = "UiTemplate";

        internal static string VersionLabel(bool english)
        {
            return english ? EnglishName : Name;
        }

        internal static string VersionLabel(string language)
        {
            return VersionLabel(language == "en-US");
        }
    }
}
