using Finance.DTOs;
using Finance.DTOs.Auth;
using Finance.DTOs.User;
using Finance.Interfaces;
using Finance.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Controllers;
[ApiController]
[Route("api/[controller]")] // URL will be: api/user
public class UserController : BaseApiController
{
    // The refresh token cookie is only sent to the auth endpoints (login/refresh/logout)
    private const string RefreshTokenCookie = "refreshToken";
    private const string RefreshTokenCookiePath = "/api/User";

    private readonly IUserService _userService;
    private readonly IAuthService _authService;

    public UserController(IUserService userService, IAuthService authService)
    {
        _userService = userService;
        _authService = authService;
    }

    [HttpPost]
    public async Task<ActionResult<UserResponse>> Register([FromBody] CreateUserRequest request)
    {
        var result = await _userService.CreateAsync(request);
        if (result == null)
        {
            return BadRequest("Email already exists");
        }
        // TODO: Adicionar internacionalização via Localization
        return CreatedAtAction(nameof(GetMe), result);
    }

    // The user can only read and update their own profile, identified by the token
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserResponse>> GetMe()
    {
        var result = await _userService.GetByIdAsync(GetUserId());
        if (result == null)
        {
            return NotFound();
        }
        return Ok(result);
    }

    [Authorize]
    [HttpPut("me")]
    public async Task<ActionResult<UserResponse>> UpdateMe([FromBody] UpdateUserRequest request)
    {
        var result = await _userService.UpdateByIdAsync(GetUserId(), request);
        if (result == null)
        {
            return NotFound();
        }
        return Ok(result);
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<bool>> Delete(Guid id)
    {
        var success = await _userService.DeleteByIdAsync(id);
        if (!success) 
        {
            return NotFound();
        }
        return NoContent();
    }

    // Returns the access token in the body and the refresh token in an httpOnly cookie
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request)
    {
        var result = await _authService.LoginAsync(request.Email, request.Password);

        if (result == null)
        {
            return Unauthorized("E-mail ou senha inválidos.");
        }

        SetRefreshTokenCookie(result);
        return Ok(new AuthResponse(result.AccessToken, result.AccessTokenExpiresAt));
    }

    // Same response as the e-mail/password login, from the ID token of "Sign in with Google".
    // The user is created on the first sign in
    [HttpPost("google")]
    public async Task<ActionResult<AuthResponse>> GoogleLogin([FromBody] GoogleLoginRequest request)
    {
        var result = await _authService.GoogleLoginAsync(request.IdToken);

        if (result == null)
        {
            return Unauthorized("Login com o Google inválido.");
        }

        SetRefreshTokenCookie(result);
        return Ok(new AuthResponse(result.AccessToken, result.AccessTokenExpiresAt));
    }

    // Uses the refresh token cookie to issue a new access token (and rotates the cookie).
    // Called by the frontend when the access token expires, so it doesn't require [Authorize]
    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> Refresh()
    {
        try
        {
            var result = await _authService.RefreshAsync(Request.Cookies[RefreshTokenCookie]);
            SetRefreshTokenCookie(result);
            return Ok(new AuthResponse(result.AccessToken, result.AccessTokenExpiresAt));
        }
        catch (UnauthorizedAccessException)
        {
            // An invalid cookie is useless: remove it, then let GlobalExceptionHandler return the 401
            DeleteRefreshTokenCookie();
            throw;
        }
    }

    // Revokes the refresh token and removes the cookie. The current access token stays valid
    // until it expires (max 15 min), so the frontend must also discard it from memory
    [HttpPost("logout")]
    public async Task<ActionResult> Logout()
    {
        await _authService.LogoutAsync(Request.Cookies[RefreshTokenCookie]);
        DeleteRefreshTokenCookie();
        return NoContent();
    }

    // httpOnly: JavaScript can't read it (protects against XSS).
    // SameSite=Strict: only sent by pages of the same site (frontend on localhost:5173 counts as the same site).
    // Secure only over HTTPS, so it still works on http://localhost during development.
    private void SetRefreshTokenCookie(AuthResult result)
    {
        Response.Cookies.Append(RefreshTokenCookie, result.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Strict,
            Path = RefreshTokenCookiePath,
            Expires = result.RefreshTokenExpiresAt
        });
    }

    private void DeleteRefreshTokenCookie()
    {
        Response.Cookies.Delete(RefreshTokenCookie, new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Strict,
            Path = RefreshTokenCookiePath
        });
    }
}