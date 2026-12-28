namespace EkipGorevApi.Domain;

public enum ErrorType
{
    InvalidInput,
    Unauthenticated,
    Forbidden,
    NotFound,
    RuleViolation
}

/// <summary>
/// İsteğin beklenen bir nedenle reddedildiğini bildirir. HTTP karşılığı ApiExceptionHandler'da belirlenir.
/// </summary>
public class AppException(ErrorType type, string code, string message) : Exception(message)
{
    public ErrorType Type { get; } = type;

    /// <summary>İstemcinin mesaj metnine bağlı kalmadan hatayı ayırt edebilmesi için sabit kod.</summary>
    public string Code { get; } = code;
}
