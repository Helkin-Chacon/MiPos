using System.ComponentModel.DataAnnotations;

namespace MiPos.Api.Logging;

public class AppLogRequest : IValidatableObject
{
    [Required]
    [RegularExpression("^(AppEvent|AppError)$")]
    public string Category { get; set; } = string.Empty;

    [StringLength(100)]
    [RegularExpression("^[a-zA-Z0-9_.-]+$")]
    public string? AppEvent { get; set; }

    [StringLength(160)]
    [RegularExpression("^[a-zA-Z0-9_.-]+$")]
    public string? Exception { get; set; }

    [StringLength(500)]
    public string? Message { get; set; }

    [StringLength(4000)]
    public string? StackTrace { get; set; }

    [StringLength(128)]
    [RegularExpression("^[a-zA-Z0-9_.:-]+$")]
    public string? RelatedTraceId { get; set; }

    [Required]
    public DateTimeOffset? DeviceDateTime { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Category == "AppEvent" && (AppEvent is null || Exception is not null || StackTrace is not null))
        {
            yield return new ValidationResult("Indica el nombre del evento. Los datos de excepción corresponden a AppError.",
                [nameof(AppEvent), nameof(Exception), nameof(StackTrace)]);
        }

        if (Category == "AppError" && string.IsNullOrWhiteSpace(Message) && Exception is null)
        {
            yield return new ValidationResult("Indica el mensaje o el tipo de excepción.", [nameof(Message), nameof(Exception)]);
        }
    }
}
