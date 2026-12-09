# Backend - El Pequeño Queso Trabaja

API en ASP.NET Core (.NET 10) con Entity Framework Core y PostgreSQL.
Separada en Controllers -> Services -> Repositories, con un archivo por clase:

```
LittleCheeseWorks.Api/
├─ Controllers/    solo rutas y respuesta HTTP (AuthController, CuartosController, PuntosController, EntregasController, AlertasController)
├─ Services/       reglas de negocio (AuthService, CuartoService, PuntoService, EntregaService, AlertaService, TokenService)
├─ Repositories/   único acceso a la base de datos con EF Core
├─ Models/ Dtos/ Data/ Middleware/
LittleCheeseWorks.Tests/   pruebas de los Services con repositorios falsos en memoria (no necesitan PostgreSQL)
```

Cada interfaz (`ICuartoService`, `ICuartoRepository`...) vive en el mismo archivo que su clase.

## Qué tiene (semana 2)

- 7 tablas creadas con la migración `Inicial`: Usuarios, Cuartos, PuntosGuardados, Robots, Entregas, ObjetosDetectados y Alertas.
- Registro e inicio de sesión con contraseña en BCrypt y token JWT de 60 minutos.
- CRUD de cuartos y de puntos guardados. Cada usuario solo ve lo suyo.
- Respuestas con la misma forma (`exito`, `mensaje`, `datos`, `errores`) y middleware de errores.

## Qué se agregó: robot conectado e IA

- **Robot conectado:** el robot manda su estado a `POST /api/dispositivo/telemetria` con su clave en `X-Robot-Key`, y la API lo reenvía en tiempo real por SignalR en `/hubs/robots` (método `Seguir(robotId)`, evento `telemetria`).
- **Administración (RF-13):** robots en `/api/robots` y usuarios en `/api/admin/usuarios` (solo rol Administrador).
- **Análisis de datos:** `GET /api/analisis/metricas` (sin IA) y `POST /api/analisis/ia` (Claude lee las métricas y regresa hallazgos y recomendaciones).
- **Tablero de la feria:** http://localhost:5150/feria/ (mapa en vivo, métricas y el análisis con IA).
- **Robot virtual:** `python herramientas/robot_virtual.py --clave <clave>` manda telemetría como si fuera el ESP32.

Los detalles y las decisiones están en la §4.6 de `docs/especificaciones.md`.

## Cómo correrlo

```bash
cd backend/LittleCheeseWorks.Api
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=littlecheeseworks;Username=postgres;Password=<tu clave>"
dotnet user-secrets set "Jwt:Secret" "<una clave de 32 caracteres o más>"
# Opcional: el primer administrador (tu correo) y la clave para el análisis con IA
dotnet user-secrets set "Admin:CorreoInicial" "<tu correo>"
dotnet user-secrets set "Anthropic:ApiKey" "<clave de console.anthropic.com>"
dotnet run --launch-profile http
```

Sin `Anthropic:ApiKey` todo funciona menos `POST /api/analisis/ia`, que responde 503 con las instrucciones.
El análisis usa `claude-opus-5-5`; se puede cambiar con `Anthropic:Modelo`. Cada análisis cuesta centavos de dólar
(manda unos 4,000 caracteres de métricas y recibe un reporte corto).

### Conectar el robot a la API

1. Entrar con la cuenta de administrador y generar la clave: `POST /api/robots/1/clave` (se ve una sola vez).
2. En `firmware/robot_mini/credenciales.h` poner `URL_API` (la IP de esta computadora vista desde el robot) y `CLAVE_API`.
3. En `robot_mini.ino` poner `USAR_API = true`, compilar y subir. En el Monitor Serie debe salir `API: conectada (HTTP 200)`.
4. En la feria, sin red de casa: conectar la laptop a la red `RobotCarga`; la laptop suele quedar en `192.168.4.2`, así que `URL_API` es `http://192.168.4.2:5150`. El botón de IA necesita internet (por ejemplo, el celular compartiendo datos por cable).

Al arrancar aplica las migraciones solo. Swagger queda en http://localhost:5150.

La API escucha en todas las interfaces (`0.0.0.0:5150`) para que el celular la encuentre en la red WiFi.
En la app se escribe la IP de la computadora (`ipconfig` > Dirección IPv4), por ejemplo `http://192.168.1.70:5150`.
La primera vez Windows pregunta si deja pasar a la API por el firewall: hay que aceptar en redes privadas.

## Pruebas

```bash
cd backend/LittleCheeseWorks.Tests
dotnet test
```

41 pruebas de los services: reglas de cuartos, puntos, entregas (estados y transiciones), alertas y login. Usan repositorios falsos, así que no necesitan base de datos.
