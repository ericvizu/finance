using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Users;

// For updating user profiles
public record UpdateUserRequest(
    [Required(ErrorMessage = "Name is mandatory.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Name must be between 3 and 100 characters.")]
    string Name
);