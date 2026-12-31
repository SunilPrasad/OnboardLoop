using App.Domain.Trainings;

namespace App.Infrastructure.Trainings;

internal static class TrainingText
{
    public static string Write(IEnumerable<KeyPoint> keyPoints) =>
        "Key points:\n" + string.Join('\n', keyPoints.Select(
            point => $"{point.Number}. {point.Statement} (document: \"{point.Quote}\")"));
}
