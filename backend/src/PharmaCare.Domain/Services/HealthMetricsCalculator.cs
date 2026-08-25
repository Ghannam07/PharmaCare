using PharmaCare.Domain.Enums;

namespace PharmaCare.Domain.Services;

/// <summary>
/// Server-side implementation of the health tools offered on the site
/// (previously computed only in the browser).
/// </summary>
public static class HealthMetricsCalculator
{
    public static decimal CalculateBmi(decimal weightKg, decimal heightCm)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(heightCm);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(weightKg);

        var heightMetres = heightCm / 100m;
        return Math.Round(weightKg / (heightMetres * heightMetres), 1, MidpointRounding.AwayFromZero);
    }

    public static string ClassifyBmi(decimal bmi) => bmi switch
    {
        < 18.5m => "Underweight",
        < 25m => "Normal weight",
        < 30m => "Overweight",
        _ => "Obese",
    };

    /// <summary>Ideal body weight in kilograms using the Devine formula.</summary>
    public static decimal CalculateIdealWeightKg(Gender gender, decimal heightCm)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(heightCm);

        const decimal centimetresPerInch = 2.54m;
        var inchesOverFiveFeet = (heightCm / centimetresPerInch) - 60m;
        var baseWeight = gender == Gender.Female ? 45.5m : 50m;
        var ideal = baseWeight + (2.3m * Math.Max(inchesOverFiveFeet, 0m));

        return Math.Round(ideal, 1, MidpointRounding.AwayFromZero);
    }
}
