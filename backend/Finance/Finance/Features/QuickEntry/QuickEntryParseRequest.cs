using System.ComponentModel.DataAnnotations;

namespace Finance.Features.QuickEntry;

// Date: the day the text refers to as "hoje" (the Telegram message's day); empty = today in Brasília
public record QuickEntryParseRequest(
    [Required(ErrorMessage = "Text is mandatory.")]
    [StringLength(500, ErrorMessage = "Text cannot exceed 500 characters.")]
    string? Text,
    DateOnly? Date = null
);
