using System.ComponentModel.DataAnnotations;

namespace PetClinic.Core.Validation;

/// <summary>
/// Requires a <see cref="DateOnly"/> to be supplied. A non-nullable DateOnly silently becomes
/// 0001-01-01 when a request omits it, which [Required] cannot detect.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class RequiredDateAttribute : ValidationAttribute
{
    public RequiredDateAttribute()
        : base("The {0} field is required.") { }

    public override bool IsValid(object? value) => value is DateOnly date && date != default;
}
