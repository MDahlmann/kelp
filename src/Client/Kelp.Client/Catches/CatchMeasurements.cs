using System.Globalization;

namespace Kelp.Client.Catches;

/// <summary>A Catch's length and weight as one line, such as "54.5 cm · 1.85 kg".</summary>
public static class CatchMeasurements
{
    /// <summary>
    /// The length and weight the Catch has, or <c>null</c> when it has neither. Invariant culture, so a length reads
    /// "54.5 cm" whatever the browser's locale.
    /// </summary>
    public static string? Format(decimal? lengthCm, decimal? weightKg)
    {
        List<string> parts = [];
        if (lengthCm is { } length) parts.Add(string.Create(CultureInfo.InvariantCulture, $"{length:0.##} cm"));
        if (weightKg is { } weight) parts.Add(string.Create(CultureInfo.InvariantCulture, $"{weight:0.###} kg"));
        return parts.Count == 0 ? null : string.Join(" · ", parts);
    }
}
