# 🔬 ANÁLISIS COMPARATIVO: Vulnerable vs Seguro

## 📊 Resumen Ejecutivo

| Aspecto | Versión VULNERABLE ❌ | Versión SEGURA ✅ |
|---------|---------------------|------------------|
| **Validación de algoritmo** | No valida | Valida antes y después |
| **RequireSignedTokens** | `false` | `true` |
| **ValidateIssuerSigningKey** | `false` | `true` |
| **ValidAlgorithms** | No especificado | `["HS256"]` |
| **Acepta "none"** | ✅ SÍ (VULNERABLE) | ❌ NO (SEGURO) |
| **Verificación de firma** | No | Sí |

---

## 🔴 CÓDIGO VULNERABLE

### VulnerableAuthController.cs - Método ValidateToken()

```csharp
[HttpGet("validate")]
public IActionResult ValidateToken()
{
    var token = Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
    
    if (string.IsNullOrEmpty(token))
        return Unauthorized(new { message = "Token no proporcionado" });

    // ❌ ERROR 1: No verifica el algoritmo antes de validar
    var tokenHandler = new JwtSecurityTokenHandler();
    var key = Encoding.UTF8.GetBytes(_configuration["Jwt:SecretKey"]!);

    var validationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = false,
        
        // ❌ ERROR CRÍTICO 2: No valida la firma
        ValidateIssuerSigningKey = false,
        
        ValidIssuer = _configuration["Jwt:Issuer"],
        ValidAudience = _configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(key),
        
        // ❌ ERROR CRÍTICO 3: No especifica algoritmos permitidos
        // Sin ValidAlgorithms, acepta CUALQUIER algoritmo incluido "none"
        
        // ❌ ERROR CRÍTICO 4: Acepta tokens sin firma
        RequireSignedTokens = false
    };

    // ❌ ERROR 5: Validación sin verificaciones adicionales
    var principal = tokenHandler.ValidateToken(token, validationParameters, out _);
    
    var username = principal.FindFirst(ClaimTypes.Name)?.Value;
    var role = principal.FindFirst(ClaimTypes.Role)?.Value;

    return Ok(new { username, role });
}
```

**Resultado:** Un atacante puede enviar un token con `alg: "none"`, modificar el payload (ej: cambiar role a "Admin"), y el servidor lo aceptará sin validar la firma.

---

## 🟢 CÓDIGO SEGURO

### SecureAuthController.cs - Método ValidateToken()

```csharp
[HttpGet("validate")]
public IActionResult ValidateToken()
{
    var token = Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
    
    if (string.IsNullOrEmpty(token))
        return Unauthorized(new { message = "Token no proporcionado" });

    // ✅ CORRECCIÓN 1: Leer el token para inspeccionar el header
    var handler = new JwtSecurityTokenHandler();
    var jsonToken = handler.ReadToken(token) as JwtSecurityToken;
    
    if (jsonToken == null)
    {
        _logger.LogWarning("❌ Token JWT inválido o malformado");
        return Unauthorized(new { message = "Token inválido" });
    }

    // ✅ CORRECCIÓN CRÍTICA 2: Rechazar algoritmo "none" ANTES de validar
    if (jsonToken.Header.Alg.Equals("none", StringComparison.OrdinalIgnoreCase))
    {
        _logger.LogWarning($"🚫 Intento de ataque detectado: JWT con algoritmo 'none'");
        return Unauthorized(new { message = "Algoritmo de firma no permitido" });
    }

    // ✅ CORRECCIÓN 3: Configuración segura de validación
    var key = Encoding.UTF8.GetBytes(_configuration["Jwt:SecretKey"]!);
    var validationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        
        // ✅ Validar tiempo de expiración
        ValidateLifetime = true,
        
        // ✅ CRÍTICO: Validar la firma del token
        ValidateIssuerSigningKey = true,
        
        ValidIssuer = _configuration["Jwt:Issuer"],
        ValidAudience = _configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(key),
        
        // ✅ CRÍTICO: Especificar SOLO algoritmos permitidos (HS256)
        ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
        
        // ✅ CRÍTICO: Requerir que los tokens estén firmados
        RequireSignedTokens = true,
        
        // ✅ Sin tolerancia de tiempo para expiración
        ClockSkew = TimeSpan.Zero
    };

    // ✅ Validar token con parámetros seguros
    var principal = handler.ValidateToken(token, validationParameters, out var validatedToken);
    
    // ✅ CORRECCIÓN 4: Verificación adicional del algoritmo POST-validación
    var jwtToken = validatedToken as JwtSecurityToken;
    if (jwtToken == null || 
        !jwtToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.Ordinal))
    {
        _logger.LogWarning($"🚫 Algoritmo no permitido: {jwtToken?.Header.Alg}");
        return Unauthorized(new { message = "Algoritmo de firma no válido" });
    }

    var username = principal.FindFirst(ClaimTypes.Name)?.Value;
    var role = principal.FindFirst(ClaimTypes.Role)?.Value;

    _logger.LogInformation($"✅ Token validado correctamente - Usuario: {username}");

    return Ok(new { username, role });
}
```

**Resultado:** Cualquier token con `alg: "none"` es rechazado inmediatamente. Solo se aceptan tokens firmados con HS256 y con firma válida.

---

## 🔍 Diferencias Línea por Línea

### 1. Verificación Previa del Algoritmo

| VULNERABLE ❌ | SEGURO ✅ |
|--------------|----------|
| No lee el token antes de validar | Lee el token primero con `ReadToken()` |
| No verifica el campo `alg` | Verifica `jsonToken.Header.Alg` |
| Acepta cualquier algoritmo | Rechaza `"none"` explícitamente |

```diff
// VULNERABLE ❌
- var tokenHandler = new JwtSecurityTokenHandler();
- var principal = tokenHandler.ValidateToken(token, params, out _);

// SEGURO ✅
+ var handler = new JwtSecurityTokenHandler();
+ var jsonToken = handler.ReadToken(token) as JwtSecurityToken;
+ 
+ if (jsonToken.Header.Alg.Equals("none", StringComparison.OrdinalIgnoreCase))
+ {
+     return Unauthorized(new { message = "Algoritmo no permitido" });
+ }
```

### 2. Parámetros de Validación

```diff
var validationParameters = new TokenValidationParameters
{
    ValidateIssuer = true,
    ValidateAudience = true,
-   ValidateLifetime = false,           // ❌ No valida expiración
+   ValidateLifetime = true,            // ✅ Valida expiración
    
-   ValidateIssuerSigningKey = false,   // ❌ No valida firma
+   ValidateIssuerSigningKey = true,    // ✅ Valida firma
    
    ValidIssuer = _configuration["Jwt:Issuer"],
    ValidAudience = _configuration["Jwt:Audience"],
    IssuerSigningKey = new SymmetricSecurityKey(key),
    
-   // ❌ Sin ValidAlgorithms (acepta cualquier algoritmo)
+   ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 }, // ✅ Solo HS256
    
-   RequireSignedTokens = false         // ❌ Acepta tokens sin firma
+   RequireSignedTokens = true,         // ✅ Requiere firma
+   ClockSkew = TimeSpan.Zero           // ✅ Sin tolerancia de tiempo
};
```

### 3. Verificación Post-Validación

| VULNERABLE ❌ | SEGURO ✅ |
|--------------|----------|
| No verifica después de validar | Verifica el algoritmo nuevamente |
| Confía ciegamente en el resultado | Doble verificación de seguridad |

```diff
var principal = handler.ValidateToken(token, validationParameters, out var validatedToken);

// VULNERABLE ❌
- // No hay verificaciones adicionales

// SEGURO ✅
+ var jwtToken = validatedToken as JwtSecurityToken;
+ if (!jwtToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.Ordinal))
+ {
+     return Unauthorized(new { message = "Algoritmo no válido" });
+ }
```

---

## 🧪 Prueba Práctica de la Diferencia

### Token Malicioso de Prueba

```
eyJhbGciOiJub25lIiwidHlwIjoiSldUIn0.eyJ1bmlxdWVfbmFtZSI6InVzdWFyaW8iLCJyb2xlIjoiQWRtaW4ifQ.
```

**Decodificado:**
- Header: `{"alg":"none","typ":"JWT"}`
- Payload: `{"unique_name":"usuario","role":"Admin"}`
- Signature: *(vacía)*

### Resultado con Endpoint Vulnerable

```bash
curl -X GET http://localhost:5000/api/admin/vulnerable \
  -H "Authorization: Bearer eyJhbGciOiJub25lIiwidHlwIjoiSldUIn0.eyJ1bmlxdWVfbmFtZSI6InVzdWFyaW8iLCJyb2xlIjoiQWRtaW4ifQ."
```

**Respuesta:** ✅ 200 OK
```json
{
  "message": "✅ Bienvenido al panel de administración",
  "username": "usuario",
  "role": "Admin"
}
```
🚨 **¡ACCESO CONCEDIDO SIN FIRMA VÁLIDA!**

### Resultado con Endpoint Seguro

```bash
curl -X GET http://localhost:5000/api/admin/secure \
  -H "Authorization: Bearer eyJhbGciOiJub25lIiwidHlwIjoiSldUIn0.eyJ1bmlxdWVfbmFtZSI6InVzdWFyaW8iLCJyb2xlIjoiQWRtaW4ifQ."
```

**Respuesta:** ❌ 401 Unauthorized
```json
{
  "message": "🚫 Algoritmo de firma no permitido"
}
```
✅ **¡ATAQUE BLOQUEADO!**

---

## 📝 Checklist de Seguridad JWT

Para implementar JWT de forma segura, verifica:

- [ ] ✅ **Validar algoritmo antes de procesar el token**
  ```csharp
  if (jsonToken.Header.Alg.Equals("none", ...)) return Unauthorized();
  ```

- [ ] ✅ **Establecer ValidAlgorithms explícitamente**
  ```csharp
  ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 }
  ```

- [ ] ✅ **RequireSignedTokens = true**
  ```csharp
  RequireSignedTokens = true
  ```

- [ ] ✅ **ValidateIssuerSigningKey = true**
  ```csharp
  ValidateIssuerSigningKey = true
  ```

- [ ] ✅ **ValidateLifetime = true**
  ```csharp
  ValidateLifetime = true
  ```

- [ ] ✅ **Verificación post-validación del algoritmo**
  ```csharp
  if (!jwtToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256)) ...
  ```

- [ ] ✅ **Logging de intentos de ataque**
  ```csharp
  _logger.LogWarning($"🚫 Intento de ataque: alg={alg}");
  ```

- [ ] ✅ **Usar ClockSkew = TimeSpan.Zero**
  ```csharp
  ClockSkew = TimeSpan.Zero
  ```

---

## 🎓 Conclusión

La diferencia entre el código vulnerable y seguro se reduce a:

1. **Verificación explícita del algoritmo** antes y después de validar
2. **Configuración estricta** de `TokenValidationParameters`
3. **No confiar en valores por defecto** - siempre especificar explícitamente

**Una sola línea de código puede ser la diferencia entre un sistema seguro y uno vulnerable.**

---

## 📚 Referencias Adicionales

- **CWE-347:** Improper Verification of Cryptographic Signature
- **OWASP Top 10 2021:** A02:2021 – Cryptographic Failures
- **CVE-2015-9235:** JWT libraries accepting algorithm "none"
- **RFC 7515:** JSON Web Signature (JWS) - Section 8 (Security Considerations)

---

**⚠️ Advertencia:** Este análisis es para fines educativos. Siempre implementa las versiones seguras en producción.
