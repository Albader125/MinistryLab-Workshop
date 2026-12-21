namespace MinistryLab.Components;

/// <summary>Formats QAR figures consistently across both interface languages, with up to two fractional digits.</summary>
public static class Formatting
{
    public static string Money(decimal amount) => amount.ToString("#,##0.##", System.Globalization.CultureInfo.InvariantCulture);
}
