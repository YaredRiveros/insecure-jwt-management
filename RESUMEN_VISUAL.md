# 🎯 JWT Security Demo - Resumen Visual

```
╔══════════════════════════════════════════════════════════════════════════════╗
║                     JWT SECURITY VULNERABILITY DEMO                          ║
║                    Algoritmo "none" - Bypass de Firma                        ║
╚══════════════════════════════════════════════════════════════════════════════╝
```

## 🔴 LA VULNERABILIDAD

```
┌─────────────────────────────────────────────────────────────────┐
│  ATAQUE: JWT con Algoritmo "none"                               │
├─────────────────────────────────────────────────────────────────┤
│                                                                  │
│  1. Atacante obtiene un JWT válido:                            │
│     eyJhbGci...HS256...                                         │
│                                                                  │
│  2. Decodifica y modifica el payload:                          │
│     {"role": "User"} → {"role": "Admin"}                       │
│                                                                  │
│  3. Cambia el algoritmo en el header:                          │
│     {"alg": "HS256"} → {"alg": "none"}                         │
│                                                                  │
│  4. Elimina la firma (tercera parte):                          │
│     header.payload.signature → header.payload.                  │
│                                                                  │
│  5. Backend vulnerable ACEPTA el token sin validar firma       │
│                                                                  │
│  ✅ RESULTADO: Acceso concedido como Admin                     │
│                                                                  │
└─────────────────────────────────────────────────────────────────┘
```

## ❌ CÓDIGO VULNERABLE

```csharp
// ❌ TRES ERRORES CRÍTICOS:

var validationParameters = new TokenValidationParameters
{
    ValidateIssuerSigningKey = false,    // ❌ 1. No valida la firma
    // Sin ValidAlgorithms                // ❌ 2. Acepta cualquier algoritmo
    RequireSignedTokens = false          // ❌ 3. Acepta tokens sin firma
};

// ❌ Sin verificación previa del algoritmo
var principal = tokenHandler.ValidateToken(token, validationParameters, out _);
```

## ✅ CÓDIGO SEGURO

```csharp
// ✅ TRES CORRECCIONES CRÍTICAS:

// 1️⃣ Verificar algoritmo ANTES de validar
var jsonToken = handler.ReadToken(token) as JwtSecurityToken;
if (jsonToken.Header.Alg.Equals("none", StringComparison.OrdinalIgnoreCase))
{
    return Unauthorized("Algoritmo no permitido");
}

// 2️⃣ Configuración segura
var validationParameters = new TokenValidationParameters
{
    ValidateIssuerSigningKey = true,                         // ✅ Validar firma
    ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 }, // ✅ Solo HS256
    RequireSignedTokens = true                               // ✅ Requerir firma
};

var principal = handler.ValidateToken(token, validationParameters, out var validatedToken);

// 3️⃣ Verificar algoritmo DESPUÉS de validar
var jwtToken = validatedToken as JwtSecurityToken;
if (!jwtToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256))
{
    return Unauthorized("Algoritmo inválido");
}
```

## 📊 COMPARACIÓN DE RESULTADOS

```
┌───────────────────────────┬──────────────────────┬────────────────────┐
│      ENDPOINT             │  TOKEN MALICIOSO     │     RESULTADO      │
├───────────────────────────┼──────────────────────┼────────────────────┤
│  /api/admin/vulnerable    │  alg: "none"         │  ✅ ACEPTA (🚨)   │
│  /api/admin/secure        │  alg: "none"         │  ❌ RECHAZA (✅)  │
└───────────────────────────┴──────────────────────┴────────────────────┘
```

## 🚀 DEMO RÁPIDA (3 pasos)

### 1️⃣ Iniciar servidor
```bash
cd JwtSecurityDemo
dotnet run
```

### 2️⃣ Token malicioso (role=Admin, sin firma)
```
eyJhbGciOiJub25lIiwidHlwIjoiSldUIn0.eyJ1bmlxdWVfbmFtZSI6InVzdWFyaW8iLCJyb2xlIjoiQWRtaW4ifQ.
```

### 3️⃣ Probar vulnerabilidad
```bash
# ❌ Endpoint vulnerable - ACCESO CONCEDIDO
curl http://localhost:5000/api/admin/vulnerable \
  -H "Authorization: Bearer eyJhbGciOiJub25lIi...

# ✅ Endpoint seguro - ACCESO DENEGADO
curl http://localhost:5000/api/admin/secure \
  -H "Authorization: Bearer eyJhbGciOiJub25lIi...
```

## 📁 ARCHIVOS DEL PROYECTO

```
JwtSecurityDemo/
├── 📖 INDICE.md                    ← Índice completo del proyecto
├── ⚡ INICIO_RAPIDO.md             ← Empieza aquí
├── 📚 README.md                    ← Documentación completa
├── 🔬 COMPARACION.md               ← Análisis técnico detallado
├── 🧪 GUIA_PRUEBAS.md              ← Scripts y pruebas
├── 🛠️ Test-JwtVulnerability.ps1    ← Testing automatizado
│
├── Controllers/
│   ├── ❌ VulnerableAuthController.cs  ← Implementación vulnerable
│   ├── ✅ SecureAuthController.cs      ← Implementación segura
│   └── 🎯 AdminController.cs           ← Rutas protegidas
│
├── Models/
│   ├── LoginRequest.cs
│   ├── User.cs
│   └── AuthResponse.cs
│
└── Program.cs                      ← Configuración del servidor
```

## 🎓 FLUJO DE APRENDIZAJE

```
┌──────────────┐
│  PRINCIPIANTE │
└──────┬───────┘
       │
       ├─► 1. INICIO_RAPIDO.md
       │       └─► Ejecutar dotnet run
       │           └─► Probar con token malicioso
       │
       ├─► 2. README.md (sección "Vulnerabilidad")
       │       └─► Entender el concepto
       │
       └─► 3. Test-JwtVulnerability.ps1
               └─► Ver la demo automatizada

┌──────────────┐
│  INTERMEDIO  │
└──────┬───────┘
       │
       ├─► 1. COMPARACION.md
       │       └─► Estudiar diferencias del código
       │
       ├─► 2. VulnerableAuthController.cs vs SecureAuthController.cs
       │       └─► Análisis línea por línea
       │
       └─► 3. GUIA_PRUEBAS.md
               └─► Pruebas avanzadas

┌──────────────┐
│   AVANZADO   │
└──────┬───────┘
       │
       ├─► 1. Documentación completa (README.md)
       │
       ├─► 2. Modificar código y experimentar
       │
       ├─► 3. Probar con herramientas (Burp Suite, jwt.io)
       │
       └─► 4. Implementar correcciones en proyectos propios
```

## 🔑 CONCEPTO CLAVE

```
╔════════════════════════════════════════════════════════════════════╗
║                                                                    ║
║  El algoritmo "none" permite crear tokens JWT SIN FIRMA           ║
║                                                                    ║
║  Si el backend NO VALIDA el algoritmo explícitamente,             ║
║  un atacante puede:                                               ║
║                                                                    ║
║  ✓ Modificar el payload (cambiar role, permisos, etc.)           ║
║  ✓ Eliminar la firma                                              ║
║  ✓ Acceder a recursos protegidos                                  ║
║  ✓ Todo sin conocer la clave secreta                             ║
║                                                                    ║
╚════════════════════════════════════════════════════════════════════╝
```

## 🛡️ SOLUCIÓN (3 pasos)

```
┌─────────────────────────────────────────────────────────────────┐
│  PASO 1: Verificar algoritmo ANTES de procesar                  │
├─────────────────────────────────────────────────────────────────┤
│  if (jsonToken.Header.Alg.Equals("none")) return Unauthorized(); │
└─────────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────────┐
│  PASO 2: Configurar validación segura                           │
├─────────────────────────────────────────────────────────────────┤
│  ValidateIssuerSigningKey = true                                │
│  ValidAlgorithms = ["HS256"]                                    │
│  RequireSignedTokens = true                                     │
└─────────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────────┐
│  PASO 3: Verificar algoritmo DESPUÉS de validar                │
├─────────────────────────────────────────────────────────────────┤
│  if (!jwtToken.Header.Alg.Equals("HS256")) return Unauthorized();│
└─────────────────────────────────────────────────────────────────┘
```

## 📞 ENDPOINTS DE LA API

### Autenticación
```
❌ VULNERABLE                        ✅ SEGURO
POST /api/vulnerableauth/login    POST /api/secureauth/login
GET  /api/vulnerableauth/validate GET  /api/secureauth/validate
```

### Rutas Protegidas
```
❌ VULNERABLE                        ✅ SEGURO
GET  /api/admin/vulnerable         GET  /api/admin/secure
GET  /api/admin/whoami/vulnerable  GET  /api/admin/whoami/secure
```

## 👥 CREDENCIALES DE PRUEBA

```
┌──────────┬──────────┬───────┐
│ Usuario  │ Password │ Role  │
├──────────┼──────────┼───────┤
│ usuario  │ 123456   │ User  │
│ admin    │ admin123 │ Admin │
└──────────┴──────────┴───────┘
```

## 🎯 RESULTADOS ESPERADOS

### ❌ Endpoint Vulnerable
```json
{
  "message": "✅ Bienvenido al panel de administración (VULNERABLE)",
  "username": "usuario",
  "role": "Admin",
  "warning": "⚠️ Este endpoint es VULNERABLE"
}
```
**→ 🚨 Acceso concedido sin firma válida**

### ✅ Endpoint Seguro
```json
{
  "message": "🚫 Algoritmo de firma no permitido"
}
```
**→ ✅ Ataque bloqueado correctamente**

## 📚 REFERENCIAS

- **CWE-347:** Improper Verification of Cryptographic Signature
- **OWASP:** JSON Web Token Security Cheat Sheet
- **RFC 7515:** JSON Web Signature (JWS)
- **jwt.io:** Herramienta para decodificar tokens

## ⚠️ ADVERTENCIA

```
╔══════════════════════════════════════════════════════════════╗
║  Este proyecto es SOLO para fines EDUCATIVOS                ║
║                                                              ║
║  ⚠️  NO usar el código vulnerable en producción            ║
║                                                              ║
║  ✅ Siempre implementar las versiones seguras              ║
╚══════════════════════════════════════════════════════════════╝
```

---

## 🚀 EMPEZAR AHORA

### 🌐 Opción 1: Interfaz Web (Más Fácil)
```bash
# 1. Iniciar servidor
cd JwtSecurityDemo
dotnet run

# 2. Abrir navegador en:
http://localhost:5000

# 3. Seguir las fases en pantalla
```

### 💻 Opción 2: Terminal
```bash
# 1. Ir al directorio
cd JwtSecurityDemo

# 2. Compilar y ejecutar
dotnet run

# 3. En otra terminal, ejecutar testing
.\Test-JwtVulnerability.ps1
```

---

**Proyecto creado para demostración de vulnerabilidades de seguridad en .NET**
