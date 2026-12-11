using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Shortcuts;

// Every shortcut of the user, in the new order
public record ReorderShortcutsRequest(
    [Required(ErrorMessage = "Ids are mandatory.")]
    IReadOnlyList<Guid>? Ids
);
