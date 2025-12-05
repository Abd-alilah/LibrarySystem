using LibrarySystem.BLL.DTOs;
using LibrarySystem.BLL.DTOs.User;
using LibrarySystem.BLL.Interfaces;
using LibrarySystem.DAL.Data;
using LibrarySystem.DAL.Models;
using LibrarySystem.DAL.UnitOfWork;
using LibrarySystem.DAL.UnitOfWork;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BC = BCrypt.Net.BCrypt;

public class AuthService : IAuthService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IConfiguration _config;

    public AuthService(IUnitOfWork unitOfWork, IConfiguration config)
    {
        _unitOfWork = unitOfWork;
        _config = config;
    }

    public async Task<AuthResultDto> RegisterAsync(RegisterRequestDto model)
    {
        var emptyResponse = new AuthResponseDto();

        if ((await _unitOfWork.Users.FindAsync(u => u.Email == model.Email)).Any())
            return new AuthResultDto { Success = false, Message = "Email already exists", Data = emptyResponse };

        var user = new LibraryUser
        {
            Name = model.Name,
            Email = model.Email,
            PasswordHash = BC.HashPassword(model.Password),
            Role = model.Role,
            JoinDate = DateTime.UtcNow
        };

        await _unitOfWork.Users.AddAsync(user);
        await _unitOfWork.CompleteAsync();

        return new AuthResultDto
        {
            Success = true,
            Message = "Registration successful",
            Data = GenerateJwtToken(user)
        };
    }

    public async Task<AuthResultDto> LoginAsync(LoginRequestDto model)
    {
        var emptyResponse = new AuthResponseDto();
        var user = (await _unitOfWork.Users.FindAsync(u => u.Email == model.Email)).FirstOrDefault();

        if (user == null)
            return new AuthResultDto { Success = false, Message = "Email not found", Data = emptyResponse };

        if (!BC.Verify(model.Password, user.PasswordHash))
            return new AuthResultDto { Success = false, Message = "Incorrect password", Data = emptyResponse };

        return new AuthResultDto
        {
            Success = true,
            Message = "Login successful",
            Data = GenerateJwtToken(user)
        };
    }

    private AuthResponseDto GenerateJwtToken(LibraryUser user)
    {
        var jwt = _config.GetSection("Jwt");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Name),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim("UserId", user.Id.ToString()),
            new Claim("Role", user.Role)
        };

        var expireMinutes = double.TryParse(jwt["ExpireMinutes"], out var m) ? m : 60;

        var token = new JwtSecurityToken(
            issuer: jwt["Issuer"],
            audience: jwt["Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expireMinutes),
            signingCredentials: creds
        );

        return new AuthResponseDto
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            UserId = user.Id,
            Name = user.Name,
            Email = user.Email,
            Role = user.Role
        };
    }
}
