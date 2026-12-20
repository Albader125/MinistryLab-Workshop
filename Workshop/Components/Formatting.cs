namespace MinistryLab.Components;

public static class Formatting
{
    public static string Money(decimal amount) => amount.ToString("#,##0.##", System.Globalization.CultureInfo.InvariantCulture);
}
