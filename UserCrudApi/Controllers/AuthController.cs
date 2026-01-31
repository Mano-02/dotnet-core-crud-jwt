using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using UserCrudApi.Data;
using UserCrudApi.Models;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace UserCrudApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly PasswordHasher<AuthUser> _passwordHasher;
        private readonly IConfiguration _configuration;

        public AuthController(AppDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
            _passwordHasher = new PasswordHasher<AuthUser>();
        }

        // --------------------
        // SIGNUP (UNCHANGED LOGIC)
        // --------------------
        [HttpPost("signup")]
        public async Task<IActionResult> Signup(SignupRequest request)
        {
            var existingUser = await _context.AuthUsers
                .FirstOrDefaultAsync(u => u.email == request.Email);

            if (existingUser != null)
            {
                return BadRequest("User already exists, please login");
            }

            var user = new AuthUser
            {
                email = request.Email
            };

            user.PasswordHash =
                _passwordHasher.HashPassword(user, request.Password);

            _context.AuthUsers.Add(user);
            await _context.SaveChangesAsync();

            return Ok("Signup successful, please login");
        }

        // --------------------
        // LOGIN + JWT
        // --------------------
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequest request)
        {
            var user = await _context.AuthUsers
                .FirstOrDefaultAsync(u => u.email == request.Email);

            if (user == null)
            {
                return BadRequest("Please signup first");
            }

            var result = _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                request.Password
            );

            if (result == PasswordVerificationResult.Failed)
            {
                return BadRequest("Invalid credentials");
            }

            // ====================
            // JWT TOKEN CREATION
            // ====================
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.id.ToString()),
                new Claim(ClaimTypes.Email, user.email)
            };

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!)
            );

            var credentials =
                new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.Now.AddMinutes(
                    Convert.ToDouble(_configuration["Jwt:ExpireMinutes"])
                ),
                signingCredentials: credentials
            );

            var jwtToken =
                new JwtSecurityTokenHandler().WriteToken(token);

            return Ok(new
            {
                message = "Login successful",
                token = jwtToken
            });
        }
    }
}
