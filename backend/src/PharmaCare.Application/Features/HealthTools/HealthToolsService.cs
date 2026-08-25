using PharmaCare.Domain.Enums;
using PharmaCare.Domain.Services;

namespace PharmaCare.Application.Features.HealthTools;

public sealed record BmiRequest(int Age, decimal HeightCm, decimal WeightKg, Gender Gender);

public sealed record BmiResultDto(
    decimal Bmi,
    string Category,
    decimal IdealWeightKg,
    decimal WeightDifferenceKg);

public interface IHealthToolsService
{
    BmiResultDto CalculateBmi(BmiRequest request);
}

public sealed class HealthToolsService : IHealthToolsService
{
    public BmiResultDto CalculateBmi(BmiRequest request)
    {
        var bmi = HealthMetricsCalculator.CalculateBmi(request.WeightKg, request.HeightCm);
        var idealWeight = HealthMetricsCalculator.CalculateIdealWeightKg(request.Gender, request.HeightCm);

        return new BmiResultDto(
            bmi,
            HealthMetricsCalculator.ClassifyBmi(bmi),
            idealWeight,
            Math.Round(Math.Abs(idealWeight - request.WeightKg), 1, MidpointRounding.AwayFromZero));
    }
}
