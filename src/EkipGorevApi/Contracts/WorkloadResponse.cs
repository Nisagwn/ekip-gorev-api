namespace EkipGorevApi.Contracts;

/// <param name="AverageCompletionHours">Son 30 günde tamamlanan görevi yoksa null.</param>
public record WorkloadResponse(
    int UserId,
    string UserName,
    int OpenTaskCount,
    int OverdueTaskCount,
    double? AverageCompletionHours);
