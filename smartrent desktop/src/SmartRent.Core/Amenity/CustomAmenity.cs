using SmartRent.Core.Enums;

namespace SmartRent.Core.Models;

public sealed class CustomAmenity
{
    public string Name { get; set; } = string.Empty;
    public AmenityGroup Group { get; set; } = AmenityGroup.Other;
}
