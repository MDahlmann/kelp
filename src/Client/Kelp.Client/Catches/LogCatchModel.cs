using System.ComponentModel.DataAnnotations;

namespace Kelp.Client.Catches;

/// <summary>
/// The Log Catch panel's form. The checks are for UX only; Catches' domain has the real rules.
/// </summary>
public class LogCatchModel
{
    public const int SpotNameMaxLength = 60;
    public const int NoteMaxLength = 500;

    // The smallest value the form accepts: zero and below are refused, as the domain refuses them.
    private const double SmallestMeasure = 0.01;

    [Required(ErrorMessage = "Choose a Species.")]
    public string? Species { get; set; }

    [Range(SmallestMeasure, double.MaxValue, ErrorMessage = "The length must be more than zero.")]
    public decimal? LengthCm { get; set; }

    [Range(SmallestMeasure, double.MaxValue, ErrorMessage = "The weight must be more than zero.")]
    public decimal? WeightKg { get; set; }

    [StringLength(SpotNameMaxLength, ErrorMessage = "A Spot name can be at most {1} characters.")]
    public string? SpotName { get; set; }

    [StringLength(NoteMaxLength, ErrorMessage = "A note can be at most {1} characters.")]
    public string? Note { get; set; }
}
