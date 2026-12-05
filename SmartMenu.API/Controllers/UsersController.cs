using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartMenu.API.Auth;
using SmartMenu.API.Data;
using SmartMenu.API.Dtos;
using SmartMenu.API.Models;

namespace SmartMenu.API.Controllers
{
    /// <summary>
    /// Personel yönetimi. Sadece Admin erişebilir; şifreler hiçbir yanıtta dönmez.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = Roles.Admin)]
    public class UsersController : ControllerBase
    {
        private readonly AppDbContext _context;

        public UsersController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Users
        [HttpGet]
        public async Task<ActionResult<IEnumerable<UserDto>>> GetUsers()
        {
            return await _context.Users
                .AsNoTracking()
                .Select(u => new UserDto(u.Id, u.Username, u.Role))
                .ToListAsync();
        }

        // GET: api/Users/5
        [HttpGet("{id}")]
        public async Task<ActionResult<UserDto>> GetUser(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();
            return ToDto(user);
        }

        // POST: api/Users
        [HttpPost]
        public async Task<ActionResult<UserDto>> PostUser(CreateUserRequest request)
        {
            if (!Roles.IsValid(request.Role))
                return BadRequest(new { message = $"Geçersiz rol: {request.Role}" });

            if (await _context.Users.AnyAsync(u => u.Username == request.Username))
                return Conflict(new { message = "Bu kullanıcı adı zaten kullanılıyor." });

            var user = new User
            {
                Username = request.Username,
                Password = PasswordHasher.Hash(request.Password),
                Role = request.Role
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetUser), new { id = user.Id }, ToDto(user));
        }

        // PUT: api/Users/5
        [HttpPut("{id}")]
        public async Task<IActionResult> PutUser(int id, UpdateUserRequest request)
        {
            if (!Roles.IsValid(request.Role))
                return BadRequest(new { message = $"Geçersiz rol: {request.Role}" });

            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            if (await _context.Users.AnyAsync(u => u.Username == request.Username && u.Id != id))
                return Conflict(new { message = "Bu kullanıcı adı zaten kullanılıyor." });

            user.Username = request.Username;
            user.Role = request.Role;
            if (!string.IsNullOrWhiteSpace(request.Password))
            {
                user.Password = PasswordHasher.Hash(request.Password);
            }

            await _context.SaveChangesAsync();
            return NoContent();
        }

        // DELETE: api/Users/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            // Admin kendi hesabını silip sistemi kilitlemesin
            var currentUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (currentUserId == id.ToString())
                return BadRequest(new { message = "Kendi hesabınızı silemezsiniz." });

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        private static UserDto ToDto(User user) => new(user.Id, user.Username, user.Role);
    }
}
