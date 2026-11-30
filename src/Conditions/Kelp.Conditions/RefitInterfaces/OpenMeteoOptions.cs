namespace Kelp.Conditions.RefitInterfaces;

public class OpenMeteoOptions
{
    public const string SectionName = "OpenMeteo";

    /// <summary>The forecast API's base URL. Open-Meteo needs no key, so this is its only setting.</summary>
    public string BaseUrl { get; set; } = "";
}
