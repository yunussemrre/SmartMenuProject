using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMenu.API.Auth;
using SmartMenu.API.Data;
using SmartMenu.API.Dtos;

namespace SmartMenu.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ITokenService _tokenService;
        private readonly ILogger<AuthController> _logger;

        public AuthController(AppDbContext context, ITokenService tokenService, ILogger<AuthController> logger)
        {
            _context = context;
            _tokenService = tokenService;
            _logger = logger;
        }

        // POST: api/Auth/login
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == request.Username);
            if (user == null)
            {
                return Unauthorized(new { message = "Kullanıcı adı veya şifre hatalı." });
            }

            bool passwordOk;
            if (PasswordHasher.IsHashed(user.Password))
            {
                passwordOk = PasswordHasher.Verify(request.Password, user.Password);
            }
            else
            {
                // Eski kayıtlar: şifre düz metin tutulmuş. Doğruysa ilk girişte hash'e çevir.
                passwordOk = FixedTimeEquals(request.Password, user.Password);
                if (passwordOk)
                {
                    user.Password = PasswordHasher.Hash(request.Password);
                    await _context.SaveChangesAsync();
                    _logger.LogInformation("Kullanıcı {Username} için düz metin şifre BCrypt hash'e taşındı.", user.Username);
                }
            }

            if (!passwordOk)
            {
                return Unauthorized(new { message = "Kullanıcı adı veya şifre hatalı." });
            }

            var (token, expiresAt) = _tokenService.CreateToken(user);
            return Ok(new LoginResponse(token, expiresAt, new UserDto(user.Id, user.Username, user.Role)));
        }

        // GET: api/Auth/me  (token geçerli mi, kim giriş yapmış?)
        [HttpGet("me")]
        [Authorize]
        public ActionResult<UserDto> Me()
        {
            var id = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);
            var username = User.Identity!.Name!;
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)!.Value;
            return Ok(new UserDto(id, username, role));
        }

        private static bool FixedTimeEquals(string a, string b)
            => CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
    }
}
