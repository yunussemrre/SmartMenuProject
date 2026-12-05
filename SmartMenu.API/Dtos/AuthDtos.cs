using System.ComponentModel.DataAnnotations;

namespace SmartMenu.API.Dtos
{
    public record LoginRequest(
        [Required] string Username,
        [Required] string Password);

    public record LoginResponse(string Token, DateTime ExpiresAt, UserDto User);

    /// <summary>Kullanıcının dışarıya açılan hali. Şifre (hash dahil) asla dönülmez.</summary>
    public record UserDto(int Id, string Username, string Role);

    public record CreateUserRequest(
        [Required, StringLength(50, MinimumLength = 3)] string Username,
        [Required, StringLength(100, MinimumLength = 4)] string Password,
        [Required] string Role);

    /// <summary>Password boş bırakılırsa mevcut şifre korunur.</summary>
    public record UpdateUserRequest(
        [Required, StringLength(50, MinimumLength = 3)] string Username,
        [Required] string Role,
        [StringLength(100, MinimumLength = 4)] string? Password);
}
