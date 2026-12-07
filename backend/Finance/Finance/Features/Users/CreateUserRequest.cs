using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Users;

// For creating a new user
// Password in text, to be hashed in the Service layer
public record CreateUserRequest(
    [Required(ErrorMessage = "Name is mandatory.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Name must be between 3 and 100 characters.")]
    string Name,

    [Required(ErrorMessage = "E-mail is mandatory.")]
    [EmailAddress(ErrorMessage = "Invalid e-mail format.")]
    [StringLength(150, ErrorMessage = "E-mail cannot exceed 150 characters.")]
    string Email,

    [Required(ErrorMessage = "Password is mandatory.")]
    [StringLength(50, MinimumLength = 5, ErrorMessage = "Password must be between 5 and 50 characters.")]
    string Password
);