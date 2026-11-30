using System.ComponentModel.DataAnnotations;

namespace Kelp.Client.Trips;

/// <summary>The Start Trip panel's form. The length check is for UX only; Trips' domain has the real rule.</summary>
public class StartTripModel
{
    public const int SpotNameMaxLength = 60;

    [StringLength(SpotNameMaxLength, ErrorMessage = "A Spot name can be at most {1} characters.")]
    public string? SpotName { get; set; }
}
