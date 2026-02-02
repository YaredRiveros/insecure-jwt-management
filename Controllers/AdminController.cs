using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace JwtSecurityDemo.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AdminController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<AdminController> _logger;

        public AdminController(IConfiguration configuration, ILogger<AdminController> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        /// <summary>
        /// ❌ VULNERABLE: Ruta de administrador con validación vulnerable
        /// Acepta tokens con algoritmo "none"
        /// </summary>
        [HttpGet("vulnerable")]
        public IActionResult VulnerableAdmin()
        {
            try
            {
                var token = Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
                
                if (string.IsNullOrEmpty(token))
                {
                    return Unauthorized(new { message = "❌ Token no proporcionado" });
                }

                // ❌ VALIDACIÓN VULNERABLE (igual que VulnerableAuthController)
                var tokenHandler = new JwtSecurityTokenHandler();
                var key = Encoding.UTF8.GetBytes(_configuration["Jwt:SecretKey"]!);

                var validationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = false,
                    ValidateIssuerSigningKey = false, // ❌ VULNERABLE
                    ValidIssuer = _configuration["Jwt:Issuer"],
                    ValidAudience = _configuration["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    RequireSignedTokens = false // ❌ VULNERABLE: Acepta "none"
                };

                var principal = tokenHandler.ValidateToken(token, validationParameters, out var validatedToken);
                var username = principal.FindFirst(ClaimTypes.Name)?.Value;
                var role = principal.FindFirst(ClaimTypes.Role)?.Value;
                
                // Leer el claim "sub" directamente del JWT decodificado
                var jwtToken = validatedToken as JwtSecurityToken;
                var sub = jwtToken?.Claims.FirstOrDefault(c => c.Type == "sub")?.Value;
                
                // Si no se encuentra "sub", buscar en el principal
                if (string.IsNullOrEmpty(sub))
                {
                    sub = principal.Claims.FirstOrDefault(c => c.Type == "sub")?.Value;
                }
                
                // Log para debugging
                _logger.LogInformation($"📋 Claims del JWT: {string.Join(", ", jwtToken?.Claims.Select(c => $"{c.Type}={c.Value}") ?? new[] { "none" })}");
                _logger.LogInformation($"🔍 Valor de 'sub' encontrado: '{sub}'");

                // Verificar que el "sub" sea "administrator"
                if (sub != "administrator")
                {
                    _logger.LogWarning($"⚠️  Acceso denegado: sub='{sub}' intentó acceder sin ser administrator");
                    return StatusCode(403, new { 
                        message = $"❌ Acceso denegado. Tu JWT tiene sub: \"{sub}\", necesitas sub: \"administrator\"",
                        jwtClaims = jwtToken?.Claims.Select(c => new { c.Type, c.Value }).ToList()
                    });
                }

                _logger.LogWarning($"🚨 [VULNERABLE] Acceso admin concedido a {username} con sub='{sub}' - ¡Validación insegura!");

                return Ok(new
                {
                    message = "✅ Bienvenido al panel de administración (VULNERABLE)",
                    username = username,
                    role = role,
                    sub = sub,
                    data = new
                    {
                        users = 150,
                        revenue = "$125,000",
                        orders = 1234
                    },
                    warning = "⚠️ Este endpoint es VULNERABLE a JWT con algoritmo 'none'"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error al validar token: {ex.Message}");
                return Unauthorized(new { message = "❌ Token inválido" });
            }
        }

        /// <summary>
        /// ✅ SEGURO: Ruta de administrador con validación segura
        /// Rechaza tokens con algoritmo "none"
        /// </summary>
        [HttpGet("secure")]
        public IActionResult SecureAdmin()
        {
            try
            {
                var token = Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
                
                if (string.IsNullOrEmpty(token))
                {
                    return Unauthorized(new { message = "❌ Token no proporcionado" });
                }

                // ✅ VALIDACIÓN SEGURA
                var handler = new JwtSecurityTokenHandler();
                var jsonToken = handler.ReadToken(token) as JwtSecurityToken;
                
                if (jsonToken == null)
                {
                    return Unauthorized(new { message = "❌ Token inválido" });
                }

                // ✅ Rechazar algoritmo "none"
                if (jsonToken.Header.Alg.Equals("none", StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning($"🚫 ATAQUE BLOQUEADO: Intento de acceso con JWT algoritmo 'none'");
                    return Unauthorized(new { message = "🚫 Algoritmo de firma no permitido" });
                }

                var key = Encoding.UTF8.GetBytes(_configuration["Jwt:SecretKey"]!);
                var validationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true, // ✅ SEGURO
                    ValidIssuer = _configuration["Jwt:Issuer"],
                    ValidAudience = _configuration["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 }, // ✅ SEGURO
                    RequireSignedTokens = true, // ✅ SEGURO
                    ClockSkew = TimeSpan.Zero
                };

                var principal = handler.ValidateToken(token, validationParameters, out var validatedToken);
                
                // ✅ Verificación adicional del algoritmo
                var jwtToken = validatedToken as JwtSecurityToken;
                if (jwtToken == null || 
                    !jwtToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.Ordinal))
                {
                    _logger.LogWarning($"🚫 Algoritmo no permitido: {jwtToken?.Header.Alg}");
                    return Unauthorized(new { message = "🚫 Algoritmo de firma no válido" });
                }

                var username = principal.FindFirst(ClaimTypes.Name)?.Value;
                var role = principal.FindFirst(ClaimTypes.Role)?.Value;

                // Verificar rol de admin
                if (role != "Admin")
                {
                    _logger.LogWarning($"⚠️  Acceso denegado: {username} intentó acceder sin rol Admin");
                    return Forbid();
                }

                _logger.LogInformation($"✅ [SEGURO] Acceso admin concedido a {username}");

                return Ok(new
                {
                    message = "✅ Bienvenido al panel de administración (SEGURO)",
                    username = username,
                    role = role,
                    data = new
                    {
                        users = 150,
                        revenue = "$125,000",
                        orders = 1234
                    },
                    security = "✅ Este endpoint valida correctamente el algoritmo JWT"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError($"❌ Error al validar token: {ex.Message}");
                return Unauthorized(new { message = "❌ Token inválido", error = ex.Message });
            }
        }

        /// <summary>
        /// Endpoint para obtener información del usuario actual
        /// </summary>
        [HttpGet("whoami/vulnerable")]
        public IActionResult WhoAmIVulnerable()
        {
            try
            {
                var token = Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
                
                if (string.IsNullOrEmpty(token))
                {
                    return Unauthorized(new { message = "Token no proporcionado" });
                }

                // ❌ Validación vulnerable
                var tokenHandler = new JwtSecurityTokenHandler();
                var key = Encoding.UTF8.GetBytes(_configuration["Jwt:SecretKey"]!);

                var validationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = false,
                    ValidateIssuerSigningKey = false,
                    ValidIssuer = _configuration["Jwt:Issuer"],
                    ValidAudience = _configuration["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    RequireSignedTokens = false
                };

                var principal = tokenHandler.ValidateToken(token, validationParameters, out _);
                var username = principal.FindFirst(ClaimTypes.Name)?.Value;
                var role = principal.FindFirst(ClaimTypes.Role)?.Value;

                return Ok(new { username, role, endpoint = "vulnerable" });
            }
            catch (Exception ex)
            {
                return Unauthorized(new { message = "Token inválido", error = ex.Message });
            }
        }

        /// <summary>
        /// Endpoint para obtener información del usuario actual (versión segura)
        /// </summary>
        [HttpGet("whoami/secure")]
        public IActionResult WhoAmISecure()
        {
            try
            {
                var token = Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
                
                if (string.IsNullOrEmpty(token))
                {
                    return Unauthorized(new { message = "Token no proporcionado" });
                }

                // ✅ Validación segura
                var handler = new JwtSecurityTokenHandler();
                var jsonToken = handler.ReadToken(token) as JwtSecurityToken;
                
                if (jsonToken == null || jsonToken.Header.Alg.Equals("none", StringComparison.OrdinalIgnoreCase))
                {
                    return Unauthorized(new { message = "Algoritmo no permitido" });
                }

                var key = Encoding.UTF8.GetBytes(_configuration["Jwt:SecretKey"]!);
                var validationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = _configuration["Jwt:Issuer"],
                    ValidAudience = _configuration["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                    RequireSignedTokens = true,
                    ClockSkew = TimeSpan.Zero
                };

                var principal = handler.ValidateToken(token, validationParameters, out _);
                var username = principal.FindFirst(ClaimTypes.Name)?.Value;
                var role = principal.FindFirst(ClaimTypes.Role)?.Value;

                return Ok(new { username, role, endpoint = "secure" });
            }
            catch (Exception ex)
            {
                return Unauthorized(new { message = "Token inválido", error = ex.Message });
            }
        }
    }
}
