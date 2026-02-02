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
    public class SecureAuthController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<SecureAuthController> _logger;

        // Usuarios de prueba (en producción estarían en BD)
        private static readonly List<User> Users = new()
        {
            new User { Id = 1, Username = "usuario", Password = "123456", Role = "User" },
            new User { Id = 2, Username = "admin", Password = "admin123", Role = "Admin" }
        };

        public SecureAuthController(IConfiguration configuration, ILogger<SecureAuthController> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        /// <summary>
        /// ✅ SEGURO: Login que genera JWT con todas las validaciones
        /// </summary>
        [HttpPost("login")]
        public IActionResult Login([FromBody] LoginRequest request)
        {
            _logger.LogInformation($"🔒 [SEGURO] Intento de login: {request.Username}");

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

            // Generar JWT firmado correctamente
            var token = GenerateJwtToken(user);

            _logger.LogInformation($"✅ Token seguro generado para {user.Username} (Role: {user.Role})");

            return Ok(new AuthResponse
            {
                Success = true,
                Message = $"Login exitoso como {user.Username}",
                Token = token
            });
        }

        /// <summary>
        /// ✅ SEGURO: Validación de JWT que RECHAZA algoritmo "none"
        /// Esta es la implementación CORRECTA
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

                // ✅ CORRECCIÓN 1: Verificar el algoritmo ANTES de validar
                var handler = new JwtSecurityTokenHandler();
                var jsonToken = handler.ReadToken(token) as JwtSecurityToken;
                
                if (jsonToken == null)
                {
                    _logger.LogWarning("❌ Token JWT inválido o malformado");
                    return Unauthorized(new { message = "Token inválido" });
                }

                // ✅ CORRECCIÓN CRÍTICA: Rechazar algoritmo "none"
                if (jsonToken.Header.Alg.Equals("none", StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning($"🚫 Intento de ataque detectado: JWT con algoritmo 'none' rechazado");
                    return Unauthorized(new { message = "Algoritmo de firma no permitido" });
                }

                // ✅ CORRECCIÓN 2: Configuración segura de validación
                var key = Encoding.UTF8.GetBytes(_configuration["Jwt:SecretKey"]!);
                var validationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true, // ✅ CRÍTICO: Validar la firma
                    ValidIssuer = _configuration["Jwt:Issuer"],
                    ValidAudience = _configuration["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    
                    // ✅ CRÍTICO: Especificar SOLO algoritmos permitidos
                    ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                    
                    // ✅ CRÍTICO: Requerir tokens firmados
                    RequireSignedTokens = true,
                    
                    // ✅ Tiempo de tolerancia para expiración
                    ClockSkew = TimeSpan.Zero
                };

                var principal = handler.ValidateToken(token, validationParameters, out var validatedToken);
                
                // ✅ CORRECCIÓN 3: Verificación adicional del algoritmo después de validar
                var jwtToken = validatedToken as JwtSecurityToken;
                if (jwtToken == null || 
                    !jwtToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.Ordinal))
                {
                    _logger.LogWarning($"🚫 Algoritmo no permitido detectado: {jwtToken?.Header.Alg}");
                    return Unauthorized(new { message = "Algoritmo de firma no válido" });
                }

                var username = principal.FindFirst(ClaimTypes.Name)?.Value;
                var role = principal.FindFirst(ClaimTypes.Role)?.Value;

                _logger.LogInformation($"✅ [SEGURO] Token validado correctamente - Usuario: {username}, Role: {role}");

                return Ok(new 
                { 
                    message = "✅ Token válido y seguro",
                    username = username,
                    role = role,
                    algorithm = jwtToken.Header.Alg,
                    security = "✅ Este endpoint valida correctamente el algoritmo del JWT"
                });
            }
            catch (SecurityTokenExpiredException)
            {
                _logger.LogWarning("⏰ Token expirado");
                return Unauthorized(new { message = "Token expirado" });
            }
            catch (SecurityTokenInvalidSignatureException)
            {
                _logger.LogWarning("🚫 Firma de token inválida");
                return Unauthorized(new { message = "Firma de token inválida" });
            }
            catch (Exception ex)
            {
                _logger.LogError($"❌ Error al validar token: {ex.Message}");
                return Unauthorized(new { message = "Token inválido", error = ex.Message });
            }
        }

        private string GenerateJwtToken(User user)
        {
            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:SecretKey"]!));
            
            // ✅ Usar SOLO HS256 (HmacSha256)
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString())
            };

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(1),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
