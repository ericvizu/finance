using System.ComponentModel.DataAnnotations;

namespace Finance.Features.Users;

// The ID token (credential) the frontend receives from "Sign in with Google"
public record GoogleLoginRequest(
    [Required(ErrorMessage = "IdToken is mandatory.")]
    string IdToken
);
