using GameHub.Data;
using GameHub.DTOs;
using GameHub.Models;
using GameHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.IdentityModel.Tokens.Jwt;

namespace GameHub.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly GameHubDbContext _context;

        private readonly IPasswordHasher<User> _passwordHasher;

        private readonly JwtService _jwtService;

        public AuthController(
            GameHubDbContext context,
            IPasswordHasher<User> passwordHasher,
            JwtService jwtService)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _jwtService = jwtService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterDto dto)
        {
            // 1. 检查用户名是否存在
            bool exists = await _context.Users
                .AnyAsync(u => u.Username == dto.Username);

            if (exists)
            {
                return Conflict("用户名已存在");
            }

            // 2. 创建用户实体
            var user = new User
            {
                Username = dto.Username,
                Nickname = dto.Nickname
            };

            // 3. 生成密码哈希
            user.PasswordHash = _passwordHasher
                .HashPassword(user, dto.Password);

            // 4. 添加用户实体
            _context.Users.Add(user);

            // 5. 保存到数据库
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sqlEx
                      && (sqlEx.Number == 2601 ||
                          sqlEx.Number == 2627))
            {
                return Conflict("用户名已存在");
            }

            // 6. 返回注册结果
            return StatusCode(201, new
            {
                user.Id,
                user.Username,
                user.Nickname,
                user.CreatedAt
            });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDto dto)
        {
            // 1. 根据用户名查询用户
            var user = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Username == dto.Username);

            if (user == null)
            {
                return Unauthorized("用户名或密码错误");
            }

            // 2. 验证密码
            var result = _passwordHasher
                .VerifyHashedPassword(
                    user,
                    user.PasswordHash,
                    dto.Password);

            if (result == PasswordVerificationResult.Failed)
            {
                return Unauthorized("用户名或密码错误");
            }

            // 3. 检查账号状态
            if (user.IsDisabled)
            {
                return StatusCode(403, "账号已被禁用");
            }

            // 4. 生成 JWT
            var Token = _jwtService.GenerateToken(user);

            // 5. 返回登录结果
            return Ok(new
            {
                user.Id,
                user.Username,
                user.Nickname,
                user.CreatedAt,
                token = Token
            });
        }

        [Authorize]
        [HttpGet("me")]
        public IActionResult GetCurrentUser()
        {
            var userId = User.FindFirst(
                JwtRegisteredClaimNames.Sub)?.Value;

            var username = User.FindFirst(
                JwtRegisteredClaimNames.UniqueName)?.Value;

            return Ok(new
            {
                userId,
                username
            });
        }
    }
}