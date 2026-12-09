namespace Finance.Features.Tags;

// A name or alias already used by another tag or category (the quick entry would not know which one it is)
public sealed record NameConflict(string Message);
