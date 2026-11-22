using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using BCrypt.Net;

using XuanTiepApi.Src.Services;
using XuanTiepApi.Src.Models;
using Microsoft.AspNetCore.RateLimiting;

namespace XuanTiepApi.Src.Controllers;

[Authorize]
[ApiController]
[Route("auth")]
public class AuthController  : ControllerBase
{
	private readonly Jwt _jwt;
	private readonly ConnectionsStrings _connStr;

	public AuthController(
		IOptions<Jwt> jwt,
		IOptions<ConnectionsStrings> connStr)
	{
		_jwt = jwt.Value;
		_connStr = connStr.Value;
		Password.SetConn(_connStr.Default ?? "");
	}

	[AllowAnonymous]
	[HttpPost("login")]
	[EnableRateLimiting("login")]
	public IActionResult Login([FromBody] LoginRequest request)
	{
		if (!Password.Compare(request, out Guid? id, out string? role)) { return NotFound(new { message = "Invalid Credentials" }); }

		var token = Authentication.GenerateJwtToken(request.Username, id!.Value, role!, _jwt);
		var refreshToken = Authentication.GenerateRefreshToken();
		Authentication.SaveRefreshToken(_connStr.Default!, refreshToken, id.Value);
		SetAuthCookies(token, refreshToken);

		return Ok(new { message = "Logged in" });
	}

	[AllowAnonymous]
	[HttpPost("refresh")]
	[EnableRateLimiting("login")]
	public IActionResult Refresh()
	{
		var oldToken = Request.Cookies["refresh_token"];
		DeleteAuthCookies();
		if (oldToken is null)
		{
			return Unauthorized(new { message = "Login expired" });
		}
		try
		{
			Users.GetUserData(_connStr.Default!, oldToken, out Guid? id, out string? role, out string? username);
			var newRefreshToken = Authentication.GenerateRefreshToken();
			Authentication.UpdateRefreshToken(_connStr.Default!, oldToken, newRefreshToken, id!.Value);
			var newToken = Authentication.GenerateJwtToken(username!, id.Value, role!, _jwt);
			SetAuthCookies(newToken, newRefreshToken);
		}
		catch
		{
			return Unauthorized(new { message = "Login expired" });
		}

		return Ok(new { message = "Token refreshened" });
	}

	[AllowAnonymous]
	[HttpPost("logout")]
	[EnableRateLimiting("login")]
	public IActionResult LogOut()
	{
		var refreshToken = Request.Cookies["refresh_token"];
		DeleteAuthCookies();
		if (refreshToken is null)
		{
			return Ok(new { message = "Logged out" });
		}

		try
		{
			Authentication.DeleteRefreshToken(_connStr.Default!, refreshToken);
		}
		catch
		{
			return Unauthorized(new { message = "Login expired" });
		}
		return Ok(new { message = "Logged out" });
	}

	[HttpGet("verify")]
	public IActionResult Verify()
	{
		return Ok(new { message = "Valid" });
	}

	private void SetAuthCookies(string token, string refreshToken)
	{
		var expires = DateTimeOffset.UtcNow.AddDays(30);
		Response.Cookies.Append("token", token, new CookieOptions
		{
			HttpOnly = true,
			Secure = true,
			SameSite = SameSiteMode.Lax,
			Expires = expires
		});
		Response.Cookies.Append("refresh_token", refreshToken, new CookieOptions
		{
			HttpOnly = true,
			Secure = true,
			SameSite = SameSiteMode.Lax,
			Path = $"{Request.PathBase}/auth",
			Expires = expires
		});
	}

	private void DeleteAuthCookies()
	{
		Response.Cookies.Delete("token", new CookieOptions
		{
			HttpOnly = true,
			Secure = true,
			SameSite = SameSiteMode.Lax
		});
		Response.Cookies.Delete("refresh_token", new CookieOptions
		{
			HttpOnly = true,
			Secure = true,
			SameSite = SameSiteMode.Lax,
			Path = $"{Request.PathBase}/auth"
		});
	}

}

