# 📑 ÍNDICE - JWT Security Demo

## 🎯 Inicio Rápido
1. **[INICIO_RAPIDO.md](INICIO_RAPIDO.md)** ⚡ - Empieza aquí
   - Ejecución en 2 pasos
   - Acceso por navegador web

## 🌐 Interfaz Web Interactiva
2. **[GUIA_FRONTEND.md](GUIA_FRONTEND.md)** 🖥️ - Tutorial paso a paso del frontend
   - Instrucciones detalladas de cada fase
   - Cómo usar la interfaz web
   - Qué esperar en cada paso
   - **⭐ RECOMENDADO PARA PRINCIPIANTES**

## 📚 Documentación Principal
3. **[README.md](README.md)** 📖 - Documentación completa
   - Descripción detallada de la vulnerabilidad
   - Estructura del proyecto
   - Instrucciones completas de uso
   - Mejores prácticas de seguridad

4. **[COMPARACION.md](COMPARACION.md)** 🔬 - Análisis técnico
   - Comparación lado a lado del código
   - Diferencias línea por línea
   - Checklist de seguridad

5. **[GUIA_PRUEBAS.md](GUIA_PRUEBAS.md)** 🧪 - Scripts y pruebas
   - Opción 1: Interfaz Web (Recomendado)
   - Opción 2: Ejemplos con cURL
   - Script Python para generar tokens
   - Script PowerShell de testing

## 🛠️ Herramientas
5. **[Test-JwtVulnerability.ps1](Test-JwtVulnerability.ps1)** - Script automatizado
   - Prueba completa de la vulnerabilidad
   - Comparación vulnerable vs seguro
   - Ejecutar: `.\Test-JwtVulnerability.ps1`

## 📂 Estructura del Código

### Controladores
- **[VulnerableAuthController.cs](Controllers/VulnerableAuthController.cs)** ❌
  - Login vulnerable
  - Validación que acepta "alg: none"
  
- **[SecureAuthController.cs](Controllers/SecureAuthController.cs)** ✅
  - Login seguro
  - Validación que rechaza "alg: none"
  
- **[AdminController.cs](Controllers/AdminController.cs)** 🎯
  - Rutas protegidas de prueba
  - `/api/admin/vulnerable` - Endpoint vulnerable
  - `/api/admin/secure` - Endpoint seguro

### Modelos
- **[LoginRequest.cs](Models/LoginRequest.cs)** - Modelo de login
- **[User.cs](Models/User.cs)** - Modelo de usuario
- **[AuthResponse.cs](Models/AuthResponse.cs)** - Respuesta de autenticación

### Configuración
- **[Program.cs](Program.cs)** - Configuración del servidor
- **[appsettings.json](appsettings.json)** - Configuración JWT
- **[JwtSecurityDemo.csproj](JwtSecurityDemo.csproj)** - Proyecto .NET

## 🚀 Flujo de Aprendizaje Recomendado

### Para principiantes:
1. Lee [INICIO_RAPIDO.md](INICIO_RAPIDO.md)
2. Ejecuta `dotnet run` y prueba con el token malicioso
3. Lee [README.md](README.md) sección "¿Cuál es el problema?"

### Para nivel intermedio:
1. Lee [COMPARACION.md](COMPARACION.md)
2. Compara [VulnerableAuthController.cs](Controllers/VulnerableAuthController.cs) vs [SecureAuthController.cs](Controllers/SecureAuthController.cs)
3. Ejecuta `.\Test-JwtVulnerability.ps1`

### Para nivel avanzado:
1. Lee todo [README.md](README.md)
2. Estudia [GUIA_PRUEBAS.md](GUIA_PRUEBAS.md)
3. Modifica el código y experimenta
4. Prueba con Burp Suite o jwt.io

## 🎓 Conceptos Cubiertos

### Vulnerabilidades
- ✅ JWT con algoritmo "none"
- ✅ Falta de validación de firma
- ✅ Configuración insegura de `TokenValidationParameters`
- ✅ Escalada de privilegios

### Correcciones
- ✅ Validación de algoritmo pre-procesamiento
- ✅ `ValidAlgorithms` explícito
- ✅ `RequireSignedTokens = true`
- ✅ `ValidateIssuerSigningKey = true`
- ✅ Verificación post-validación

## 📊 Endpoints Disponibles

### Autenticación Vulnerable ❌
| Método | Endpoint | Descripción |
|--------|----------|-------------|
| POST | `/api/vulnerableauth/login` | Login que genera JWT |
| GET | `/api/vulnerableauth/validate` | Valida JWT (acepta "none") |

### Autenticación Segura ✅
| Método | Endpoint | Descripción |
|--------|----------|-------------|
| POST | `/api/secureauth/login` | Login que genera JWT |
| GET | `/api/secureauth/validate` | Valida JWT (rechaza "none") |

### Rutas Protegidas 🎯
| Método | Endpoint | Requiere Role | Acepta "none" |
|--------|----------|---------------|---------------|
| GET | `/api/admin/vulnerable` | Admin | ✅ SÍ (VULNERABLE) |
| GET | `/api/admin/secure` | Admin | ❌ NO (SEGURO) |
| GET | `/api/admin/whoami/vulnerable` | - | ✅ SÍ (VULNERABLE) |
| GET | `/api/admin/whoami/secure` | - | ❌ NO (SEGURO) |

## 👥 Usuarios de Prueba

| Username | Password | Role |
|----------|----------|------|
| usuario | 123456 | User |
| admin | admin123 | Admin |

## 🔑 Token Malicioso de Ejemplo

```
eyJhbGciOiJub25lIiwidHlwIjoiSldUIn0.eyJuYW1laWQiOiIxIiwidW5pcXVlX25hbWUiOiJ1c3VhcmlvIiwicm9sZSI6IkFkbWluIiwianRpIjoiMTIzIn0.
```

**Decodificado:**
- Header: `{"alg":"none","typ":"JWT"}`
- Payload: `{"nameid":"1","unique_name":"usuario","role":"Admin","jti":"123"}`
- Signature: *(vacía)*

## 🛠️ Comandos Útiles

### Iniciar servidor
```bash
dotnet run
```

### Ejecutar testing automatizado
```powershell
.\Test-JwtVulnerability.ps1
```

### Login rápido
```bash
curl -X POST http://localhost:5000/api/vulnerableauth/login \
  -H "Content-Type: application/json" \
  -d "{\"username\":\"usuario\",\"password\":\"123456\"}"
```

### Explotar vulnerabilidad
```bash
curl http://localhost:5000/api/admin/vulnerable \
  -H "Authorization: Bearer eyJhbGciOiJub25lIiwidHlwIjoiSldUIn0.eyJuYW1laWQiOiIxIiwidW5pcXVlX25hbWUiOiJ1c3VhcmlvIiwicm9sZSI6IkFkbWluIiwianRpIjoiMTIzIn0."
```

## 📖 Referencias Externas

- **JWT.io** - https://jwt.io - Decodificador de tokens
- **CWE-347** - https://cwe.mitre.org/data/definitions/347.html
- **OWASP JWT Cheat Sheet** - https://cheatsheetseries.owasp.org/cheatsheets/JSON_Web_Token_for_Java_Cheat_Sheet.html
- **RFC 7515** - https://tools.ietf.org/html/rfc7515

## ❓ Preguntas Frecuentes

### ¿Por qué existe el algoritmo "none"?
Para casos de uso donde no se requiere firma (ej: tokens públicos sin información sensible).

### ¿Es común esta vulnerabilidad?
Sí, ha afectado a múltiples bibliotecas JWT en diferentes lenguajes (CVE-2015-9235).

### ¿Cómo prevenirla?
Siempre validar el algoritmo explícitamente antes de procesar el token.

### ¿Es suficiente con `RequireSignedTokens = true`?
No, también debes validar el algoritmo manualmente y usar `ValidAlgorithms`.

## ⚠️ Advertencia

Este proyecto es **solo para fines educativos**. No usar el código vulnerable en producción.

---

**Creado para demostración de vulnerabilidades de seguridad en aplicaciones .NET**
