namespace CapchunScreen;

internal static class ProductVersion
{
    public static string Current { get; } = Format(typeof(ProductVersion).Assembly.GetName().Version!);

    internal static string Format(Version version) =>
        version.ToString(version.Revision > 0 ? 4 : 3);
}
