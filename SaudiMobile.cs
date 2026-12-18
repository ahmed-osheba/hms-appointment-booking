using System.ComponentModel.DataAnnotations;

namespace Hms.Sample.Common;

/// <summary>Saudi mobile numbers: 05xxxxxxxx, also accepted as +9665xxxxxxxx / 009665xxxxxxxx / 9665xxxxxxxx.</summary>
public static class SaudiMobile
{
    /// <summary>Returns the number in local 05xxxxxxxx form, or null when it is not a valid Saudi mobile.</summary>
    public static string? Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        var digits = new string(input.Where(c => !char.IsWhiteSpace(c) && c != '-').Select(ToAsciiDigit).ToArray());
        if (digits.StartsWith('+')) digits = digits[1..];
        if (digits.StartsWith("00")) digits = digits[2..];
        if (digits.StartsWith("966")) digits = "0" + digits[3..];
        else if (digits.Length == 9 && digits.StartsWith('5')) digits = "0" + digits;
        return digits.Length == 10 && digits.StartsWith("05") && digits.All(char.IsAsciiDigit) ? digits : null;
    }

    // Arabic-Indic digits (٠-٩) typed on Arabic keyboards are accepted.
    private static char ToAsciiDigit(char c) => c is >= '\u0660' and <= '\u0669' ? (char)('0' + (c - '\u0660')) : c;
}

/// <summary>Model validation for <see cref="SaudiMobile"/>.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class SaudiMobileAttribute : ValidationAttribute
{
    public SaudiMobileAttribute() : base("رقم الجوال غير صحيح، اكتبه بصيغة 05xxxxxxxx") { }

    public override bool IsValid(object? value) => value is null || SaudiMobile.Normalize(value as string) is not null;
}
