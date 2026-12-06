using Finance.DTOs;
using Finance.DTOs.Auth;
using Finance.DTOs.User;
using Finance.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Controllers;
[ApiController]
[Route("api/[controller]")] // URL will be: api/user
public class UserController : ControllerBase
{
    private readonly IUserService _userService;

    public UserController(IUserService userService)
    {
        _userService = userService;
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
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [Authorize]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UserResponse>> GetById(Guid id)
    {
        var result = await _userService.GetByIdAsync(id);
        if (result == null)
        {
            return NotFound();
        }
        return Ok(result);
    }

    [Authorize]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UserResponse>> Update(Guid id, [FromBody] UpdateUserRequest request)
    {
        var result = await _userService.UpdateByIdAsync(id,  request);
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

    [HttpPost("login")]
    public async Task<ActionResult> Login([FromBody] LoginRequest request)
    {
        var token = await _userService.LoginAsync(request.Email, request.Password);

        if (token == null)
        {
            return Unauthorized("E-mail ou senha inválidos.");
        }
        return Ok(new { token });
    }
}