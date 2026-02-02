using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using JwtSecurityDemo.Models;

namespace JwtSecurityDemo.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VulnerableAuthController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<VulnerableAuthController> _logger;

        // Usuarios de prueba (en producción estarían en BD)
        private static readonly List<User> Users = new()
        {
            new User { Id = 1, Username = "usuario", Password = "123456", Role = "User" },
            new User { Id = 2, Username = "admin", Password = "admin123", Role = "Admin" }
        };

        public VulnerableAuthController(IConfiguration configuration, ILogger<VulnerableAuthController> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        /// <summary>
        /// ❌ VULNERABLE: Login que genera JWT sin validaciones adicionales
        /// </summary>
        [HttpPost("login")]
        public IActionResult Login([FromBody] LoginRequest request)
        {
            _logger.LogInformation($"🔓 [VULNERABLE] Intento de login: {request.Username}");

            // Validar credenciales
            var user = Users.FirstOrDefault(u => u.Username == request.Username && u.Password == request.Password);
            
            if (user == null)
            {
                return Unauthorized(new AuthResponse 
                { 
                    Success = false, 
                    Message = "Credenciales inválidas" 
                });
            }

            // Generar JWT
            var token = GenerateJwtToken(user);

            _logger.LogInformation($"✅ Token generado para {user.Username} (Role: {user.Role})");
            _logger.LogWarning($"⚠️  ATENCIÓN: Este endpoint es VULNERABLE a manipulación de JWT");

            return Ok(new AuthResponse
            {
                Success = true,
                Message = $"Login exitoso como {user.Username}",
                Token = token
            });
        }

        /// <summary>
        /// ❌ VULNERABLE: Validación de JWT que ACEPTA algoritmo "none"
        /// Este es el PUNTO CRÍTICO de la vulnerabilidad
        /// </summary>
        [HttpGet("validate")]
        public IActionResult ValidateToken()
        {
            try
            {
                var token = Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
                
                if (string.IsNullOrEmpty(token))
                {
                    return Unauthorized(new { message = "Token no proporcionado" });
                }

                // ❌ ERROR CRÍTICO: Configuración que PERMITE el algoritmo "none"
                var tokenHandler = new JwtSecurityTokenHandler();
                var key = Encoding.UTF8.GetBytes(_configuration["Jwt:SecretKey"]!);

                var validationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = false,
                    ValidateIssuerSigningKey = false, // ❌ VULNERABLE: No valida la firma
                    ValidIssuer = _configuration["Jwt:Issuer"],
                    ValidAudience = _configuration["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    
                    // ❌ CRÍTICO: Esta configuración permite el algoritmo "none"
                    // Al no especificar ValidAlgorithms, acepta CUALQUIER algoritmo incluido "none"
                    RequireSignedTokens = false // ❌ VULNERABLE: Acepta tokens sin firma
                };

                var principal = tokenHandler.ValidateToken(token, validationParameters, out var validatedToken);
                var username = principal.FindFirst(ClaimTypes.Name)?.Value;
                var role = principal.FindFirst(ClaimTypes.Role)?.Value;

                _logger.LogWarning($"⚠️  [VULNERABLE] Token validado sin verificar algoritmo - Usuario: {username}, Role: {role}");

                return Ok(new 
                { 
                    message = "✅ Token válido (Validación VULNERABLE)",
                    username = username,
                    role = role,
                    warning = "⚠️ Este endpoint NO valida el algoritmo del JWT"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error al validar token: {ex.Message}");
                return Unauthorized(new { message = "Token inválido", error = ex.Message });
            }
        }

        private string GenerateJwtToken(User user)
        {
            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:SecretKey"]!));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim("sub", user.Username), // Usuario normal tiene "sub": "user" o su username
                new Claim(ClaimTypes.Role, user.Role),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.Now.AddHours(1),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
