# 🌐 GUÍA FRONTEND - Ataque JWT Paso a Paso

## 🎯 Acceso a la Interfaz

1. **Iniciar servidor:**
   ```bash
   cd JwtSecurityDemo
   dotnet run
   ```

2. **Abrir navegador:**
   ```
   http://localhost:5000
   ```

---

## 📖 TUTORIAL PASO A PASO

### FASE 1: 📝 Login como Usuario Normal

**¿Qué vas a hacer?**
- Iniciar sesión con credenciales de usuario normal
- Obtener un token JWT legítimo

**Pasos:**
1. La interfaz muestra por defecto: `usuario / 123456`
2. Haz clic en **"🔓 Login Vulnerable"**
3. Verás el token JWT generado

**Resultado:**
- ✅ Token legítimo obtenido
- El token tiene `role: "User"`
- Está firmado con algoritmo `HS256`

---

### FASE 2: 🚪 Intentar Acceder al Panel Admin

**¿Qué vas a hacer?**
- Intentar acceder al panel de administración
- Con el token de usuario normal (debe fallar)

**Pasos:**
1. Después del login, se habilitará el botón **"🚪 Intentar Acceso como User"**
2. Haz clic en el botón

**Resultado esperado:**
- ❌ Acceso denegado (403 Forbidden)
- El servidor verifica que no eres Admin
- **Esto es correcto** - la seguridad está funcionando

---

### FASE 3: 🔨 Crear Token Malicioso

**¿Qué vas a hacer?**
- Crear un token JWT con algoritmo "none"
- Modificar el payload para tener role "Admin"
- Sin firma válida

**Pasos:**
1. En la Fase 3, verás campos para:
   - Usuario: `usuario` (puedes dejarlo)
   - Role: `Admin` (seleccionar del dropdown)
2. Haz clic en **"🔨 Crear Token Malicioso"**

**Resultado:**
- ⚠️ Token malicioso creado
- Header: `{"alg":"none","typ":"JWT"}`
- Payload: `{"role":"Admin"}`
- Firma: **VACÍA** (solo un punto al final)

**Análisis visual:**
La interfaz te mostrará:
- Token completo
- Header decodificado (verás `alg: "none"`)
- Payload decodificado (verás `role: "Admin"`)
- Explicación de cada parte

---

### FASE 4: 🚨 EXPLOTAR VULNERABILIDAD

**¿Qué vas a hacer?**
- Usar el token malicioso para acceder al panel admin
- En el endpoint VULNERABLE

**Pasos:**
1. Se habilitará el botón grande rojo **"🚨 EXPLOTAR VULNERABILIDAD"**
2. Haz clic (verás una animación pulsante)

**Resultado:**
- 🚨 **¡VULNERABILIDAD EXPLOTADA!**
- El servidor ACEPTA el token sin verificar la firma
- Recibes acceso al panel de administración
- Verás datos sensibles: usuarios, ingresos, pedidos

**Lo que acabas de hacer:**
- ✅ Modificaste el payload (role: "Admin")
- ✅ Cambiaste el algoritmo a "none"
- ✅ Eliminaste la firma
- ✅ El servidor vulnerable lo aceptó
- ❌ **Sin conocer la clave secreta**

---

### FASE 5: 🛡️ Probar Endpoint Seguro

**¿Qué vas a hacer?**
- Intentar el MISMO ataque en el endpoint seguro
- Ver cómo se bloquea

**Pasos:**
1. Haz clic en **"🛡️ Probar Endpoint Seguro"**
2. Usa el mismo token malicioso de la Fase 3

**Resultado:**
- ✅ **ATAQUE BLOQUEADO**
- Error: "🚫 Algoritmo de firma no permitido"
- Status: 401 Unauthorized

**Por qué se bloqueó:**
- ✅ El servidor verifica el algoritmo ANTES de procesar
- ✅ Rechaza tokens con `alg: "none"`
- ✅ Solo acepta `HS256`
- ✅ Requiere firma válida

---

### FASE 6: ✅ Acceso Legítimo como Admin

**¿Qué vas a hacer?**
- Hacer login correcto como admin
- Acceder al endpoint seguro legítimamente

**Pasos:**
1. En la Fase 6, verás credenciales de admin: `admin / admin123`
2. Haz clic en **"✅ Login Seguro como Admin"**
3. Verás el token legítimo generado
4. Haz clic en **"✅ Acceder con Token Legítimo"**

**Resultado:**
- ✅ Acceso concedido correctamente
- Token firmado con HS256
- Firma verificada por el servidor
- Este es el flujo correcto

---

## 📊 Tabla de Resumen

Al final de la página verás una tabla con todos los resultados:

| Endpoint | Token | Resultado |
|----------|-------|-----------|
| /api/admin/vulnerable | Legítimo (User) | ❌ 403 Forbidden |
| /api/admin/vulnerable | Malicioso (none) | ✅ 200 OK - VULNERABLE 🚨 |
| /api/admin/secure | Malicioso (none) | ❌ 401 Unauthorized - SEGURO ✅ |
| /api/admin/secure | Legítimo (Admin) | ✅ 200 OK - LEGÍTIMO ✅ |

---

## 🎓 ¿Qué Aprendiste?

### ❌ El Problema del Backend Vulnerable

```csharp
var validationParameters = new TokenValidationParameters
{
    ValidateIssuerSigningKey = false,  // ❌ No valida firma
    // Sin ValidAlgorithms               // ❌ Acepta cualquier algoritmo
    RequireSignedTokens = false         // ❌ Acepta tokens sin firma
};
```

### ✅ La Solución del Backend Seguro

```csharp
// 1. Verificar algoritmo ANTES
if (jsonToken.Header.Alg.Equals("none")) 
    return Unauthorized();

// 2. Configuración segura
ValidateIssuerSigningKey = true
ValidAlgorithms = ["HS256"]
RequireSignedTokens = true

// 3. Verificar DESPUÉS
if (!jwtToken.Header.Alg.Equals("HS256"))
    return Unauthorized();
```

---

## 💡 Consejos de Uso

### Colores en la Interfaz

- 🟣 **Morado/Azul** - Login y autenticación
- 🟡 **Amarillo** - Advertencias y pruebas
- 🔴 **Rojo** - Vulnerabilidades y ataques
- 🔵 **Azul claro** - Endpoints seguros
- 🟢 **Verde** - Confirmaciones y seguridad

### Elementos Interactivos

- **Tokens decodificados:** Haz scroll para ver header, payload y firma
- **Resultados:** Aparecen justo debajo de cada botón
- **Animaciones:** Los botones cambian de color al pasar el mouse
- **Scroll automático:** La página se desplaza a los resultados

### Si Algo Sale Mal

**Error de conexión:**
- Verifica que el servidor esté corriendo
- Debe mostrar: `Now listening on: http://localhost:5000`

**Botones deshabilitados:**
- Completa las fases en orden
- Cada fase habilita la siguiente

**Token no se genera:**
- Verifica las credenciales
- Revisa la consola del navegador (F12)

---

## 🔄 Reiniciar la Demo

Para volver a probar:
1. Recarga la página (F5)
2. Empieza desde la Fase 1
3. Todos los botones se resetean

---

## 📚 Más Información

- **Código fuente:** Ver archivos en `/Controllers/`
- **Documentación:** [README.md](README.md)
- **Comparación:** [COMPARACION.md](COMPARACION.md)
- **Terminal:** [GUIA_PRUEBAS.md](GUIA_PRUEBAS.md) - Opción 2

---

## 🎯 Objetivo Final

Al completar todas las fases, habrás:

✅ **Comprendido** cómo funciona el ataque JWT con algoritmo "none"  
✅ **Explotado** un backend vulnerable en tiempo real  
✅ **Verificado** cómo un backend seguro bloquea el ataque  
✅ **Comparado** flujo vulnerable vs seguro  
✅ **Aprendido** las correcciones necesarias  

---

**¡Disfruta la demostración interactiva!** 🚀
