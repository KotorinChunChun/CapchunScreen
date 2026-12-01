namespace CapchunScreen.UI;

public static class WindowTitle
{
    public static string Create(string? screen = null)
    {
        string product = $"CapchunScreen - ver {ProductVersion.Current}";
        return string.IsNullOrWhiteSpace(screen) ? product : $"{screen.Trim()} - {product}";
    }
}
