# Guía del desarrollador — LittleCheeseWorks ("El Pequeño Queso Trabaja")

> Documento de referencia técnica de **todo** el repositorio: qué hace cada carpeta, cada archivo y cada bloque de código, cómo se relacionan las piezas y por qué están hechas así.
> Escrito contra el commit `cc1a257` (rama `main`, 9 de diciembre de 2026). Si el código cambia, los números de línea pueden moverse; los nombres de funciones y archivos se mantienen.
>
> Hay una guía hermana, más didáctica, para quien está aprendiendo: [`GUIA_ESTUDIANTE.md`](GUIA_ESTUDIANTE.md).

---

## Índice

0. [Cómo leer esta guía](#0-cómo-leer-esta-guía)
1. [Qué es el sistema](#1-qué-es-el-sistema)
2. [Arquitectura general](#2-arquitectura-general)
3. [Mapa completo del repositorio](#3-mapa-completo-del-repositorio)
4. [Backend (ASP.NET Core + PostgreSQL)](#4-backend-aspnet-core--postgresql)
5. [App móvil (React Native + Expo)](#5-app-móvil-react-native--expo)
6. [Firmware del robot mini (ESP32)](#6-firmware-del-robot-mini-esp32)
7. [Contratos entre las partes](#7-contratos-entre-las-partes)
8. [Flujos de punta a punta](#8-flujos-de-punta-a-punta)
9. [Criterios de evaluación](#9-criterios-de-evaluación) — estructura, separación de responsabilidades, UI/UX, secretos (también por separado en [`EVALUACION.md`](EVALUACION.md))
10. [Debilidades conocidas y recomendaciones](#10-debilidades-conocidas-y-recomendaciones)
11. [Cómo correr, probar y extender](#11-cómo-correr-probar-y-extender)
12. [Documentación que ya no coincide con el código](#12-documentación-que-ya-no-coincide-con-el-código)

---

## 0. Cómo leer esta guía

- Las rutas de archivo van relativas a la raíz del repo. `Program.cs:61` quiere decir "archivo `Program.cs`, línea 61".
- Cuando un archivo sigue un **patrón** que se repite (por ejemplo, los cinco controllers CRUD), se explica el patrón línea por línea una vez y después solo lo que cambia en cada archivo.
- Los recuadros **¿Por qué?** explican la decisión de diseño detrás del código, que es lo que normalmente se pregunta en una revisión.
- Los términos técnicos se explican la primera vez que aparecen.

---

## 1. Qué es el sistema

Un robot pequeño (ESP32 con dos motores) lleva un objeto ligero desde una **base** hasta un punto que el usuario toca en el mapa de una **app móvil**. Alrededor del robot hay cuatro programas:

| Programa | Tecnología | Carpeta | Qué hace |
|---|---|---|---|
| **Firmware** | C++ (Arduino) en ESP32 | `firmware/robot_mini/` | Mueve los motores, calcula su posición, detecta obstáculos, habla con la app por WebSocket y (opcional) manda su estado a la API. |
| **App móvil** | React Native + Expo (TypeScript) | `app/` | Login, mapa del cuarto, mandar el robot, puntos guardados, historial de entregas, alertas y análisis con IA. Incluye un **robot simulado**. |
| **API** | ASP.NET Core (.NET 10) + Entity Framework Core + PostgreSQL | `backend/` | Usuarios, cuartos, puntos, entregas, alertas, telemetría del robot, tiempo real con SignalR y análisis con IA (Claude). |
| **Tablero de la feria** | HTML + JavaScript plano, servido por la API | `backend/LittleCheeseWorks.Api/wwwroot/feria/` | Pantalla grande con el robot en vivo, métricas y el análisis con IA. |

Además: un **robot virtual** en Python (`backend/herramientas/robot_virtual.py`) que finge ser el ESP32, sketches de prueba de cableado (`firmware/prueba_*`), documentos del proyecto (`docs/`) y un workflow de GitHub Actions que compila el APK (`.github/workflows/apk.yml`).

---

## 2. Arquitectura general

```
                    ┌──────────────────────────── Red WiFi "RobotCarga" (la crea el ESP32) ──────────────────────────┐
                    │                                                                                                 │
  ┌─────────────┐   │  WebSocket ws://192.168.4.1:81                ┌───────────────────────────────┐                 │
  │  App móvil  │◄──┼──── estado cada 250 ms, eventos ─────────────►│  ESP32 (firmware robot_mini)  │                 │
  │ React Native│───┼──── comandos: calibrate/goto/unload/stop/reset│  · máquina de estados         │                 │
  │  (Expo)     │   │                                                │  · odometría por tiempo       │                 │
  └──────┬──────┘   │                                                │  · sonar HC-SR04P             │                 │
         │          │                                                │  · página web de control :80  │                 │
         │ HTTP     │                                                └──────────────┬────────────────┘                 │
         │ REST+JWT │                                                               │ HTTP POST cada 1 s (opcional)   │
         ▼          │                                                               │ encabezado X-Robot-Key           │
  ┌────────────────────────────────────────────────────────────────────────────────▼───┐                             │
  │ API ASP.NET Core  (http://0.0.0.0:5150)                                            │                             │
  │  Controllers → Services → Repositories → EF Core → PostgreSQL                       │                             │
  │  SignalR /hubs/robots  ──► reenvía telemetría y alertas a quien "siga" al robot     │                             │
  │  /feria/ (archivos estáticos)   ·   Swagger en /                                    │                             │
  │  AnalisisService ──HTTPS──► API de Anthropic (Claude)                               │                             │
  └─────────────────────────────────────────────────────────────────────────────────────┘
```

Dos ideas clave:

1. **Las órdenes al robot nunca pasan por la API.** La app habla directo con el ESP32 por WebSocket. La API solo *guarda* (entregas, alertas, telemetría) y *reenvía* (SignalR). Si la API se cae, el robot sigue funcionando.
2. **La app tiene dos "modos" de sesión.** En modo `api` todo se guarda en el servidor; en modo `demo` todo se guarda en el teléfono con las mismas reglas. Cada feature tiene dos implementaciones del mismo contrato (patrón *Repository*), y el contexto escoge una según la sesión.

---

## 3. Mapa completo del repositorio

```
LittleCheeseWorks/
├─ README.md                    Portada: qué es, tabla de enlaces y estado actual.
├─ TODO.md                      Pendientes priorizados (entrega, pruebas, calidad).
├─ ritual.md                    Flujo de trabajo del equipo: reglas, cómo compilar, notas de cierre por sesión.
├─ .github/workflows/apk.yml    CI: revisa tipos, corre pruebas, compila el APK y lo publica en Releases.
│
├─ app/                         ── APP MÓVIL ──
│  ├─ package.json              Dependencias y scripts (start, android, typecheck, test).
│  ├─ package-lock.json         Versiones exactas instaladas (lo usa `npm ci`).
│  ├─ app.json                  Configuración de Expo: nombre, paquete Android, plugins, rutas tipadas.
│  ├─ tsconfig.json             TypeScript estricto y alias `@/` → `src/`.
│  ├─ .npmrc                    `legacy-peer-deps=true` (evita choques de versiones entre paquetes de Expo).
│  ├─ .gitignore                No sube node_modules, .expo, android/, ios/ generados ni APKs.
│  ├─ README.md                 Resumen de la app (parcialmente desactualizado, ver §12).
│  ├─ pruebas/                  Pruebas con `node --test` (sin React): protocolo, simulador, reducer, entregas, análisis.
│  └─ src/
│     ├─ app/                   PANTALLAS y RUTAS (Expo Router: cada archivo es una ruta).
│     │  ├─ _layout.tsx         Raíz: providers + rutas protegidas según la sesión.
│     │  ├─ index.tsx           Redirige a /mapa o /login.
│     │  ├─ (auth)/             Grupo sin pestañas: login.tsx, registro.tsx, _layout.tsx.
│     │  └─ (tabs)/             Grupo con barra de pestañas: mapa, robot, alertas, historial/, perfil.
│     ├─ features/              LÓGICA por dominio (estado + acceso a datos), sin JSX de pantallas.
│     │  ├─ auth/               Sesión: tipos, reducer, servicio, contexto.
│     │  ├─ cuarto/             Medidas del cuarto y puntos guardados (API o local).
│     │  ├─ robot/              Protocolo, robot simulado, cliente WebSocket, reducer, contexto.
│     │  ├─ entregas/           Historial, alertas y la lógica que crea/cierra entregas.
│     │  └─ analisis/           Cliente de métricas e IA y funciones de formato.
│     ├─ shared/
│     │  ├─ api/                Cliente HTTP (axios), dirección del servidor, formato de errores.
│     │  └─ components/         Componentes visuales reutilizables (botones, mapa, ratón, etc.).
│     └─ constants/Theme.ts     Sistema de diseño: colores, radios, sombras, encabezado.
│
├─ backend/                     ── API ──
│  ├─ README.md                 Cómo correr la API, qué tiene, cómo conectar el robot.
│  ├─ .gitignore                No sube bin/, obj/, *.user, .vs/.
│  ├─ herramientas/robot_virtual.py   Simula al ESP32 mandando telemetría.
│  ├─ LittleCheeseWorks.Api/
│  │  ├─ LittleCheeseWorks.Api.csproj  Paquetes NuGet y el UserSecretsId.
│  │  ├─ Program.cs             Arranque: inyección de dependencias, JWT, Swagger, CORS, pipeline.
│  │  ├─ appsettings.json       Configuración no secreta (los secretos dicen VA_EN_USER_SECRETS).
│  │  ├─ Properties/launchSettings.json   Perfil `http`: escucha en 0.0.0.0:5150.
│  │  ├─ Controllers/           Rutas HTTP. Solo reciben y responden.
│  │  ├─ Services/              Reglas de negocio.
│  │  ├─ Repositories/          Único acceso a la base de datos.
│  │  ├─ Models/                Entidades (tablas).
│  │  ├─ Dtos/                  Objetos de entrada/salida de la API (con validaciones).
│  │  ├─ Data/                  AppDbContext (mapeo a tablas) y Migrations/ (historial del esquema).
│  │  ├─ Middleware/            Manejo global de errores.
│  │  ├─ Filters/               Autenticación del robot por clave.
│  │  ├─ Hubs/                  Hub de SignalR (tiempo real).
│  │  └─ wwwroot/feria/         Tablero web (index.html + signalr.min.js).
│  └─ LittleCheeseWorks.Tests/  Pruebas xUnit de los services con repositorios falsos.
│
├─ firmware/                    ── ROBOT ──
│  ├─ robot_mini/               Firmware real del robot mini.
│  │  ├─ robot_mini.ino         Todo el control del robot.
│  │  ├─ conexion_api.h         Tarea que manda la telemetría a la API (núcleo 0).
│  │  ├─ credenciales.ejemplo.h Plantilla de secretos (WiFi de casa, URL y clave de la API).
│  │  └─ .gitignore             Ignora credenciales.h y build/.
│  ├─ prueba_mini/              Sketch para probar el cableado del robot mini pieza por pieza.
│  └─ prueba_conexiones/        Igual, para el robot grande (IMU, 3 sonares, encoders, buzzer).
│
└─ docs/                        ── DOCUMENTACIÓN ──
   ├─ especificaciones.md/.docx/.pdf   Especificación (requisitos, protocolo §4.3, robot conectado §4.6).
   ├─ robot_mini_2x2.md         Versión de clase: lista de compras, pines, armado, pruebas.
   ├─ tutorial_conexion.md      Armado y cableado del robot grande.
   ├─ presupuesto.md            Presupuesto con enlaces y reparto.
   ├─ img/                      Renders del prototipo y del mini.
   ├─ modelo/                   Scripts de Blender que generan los modelos 3D y los .blend.
   ├─ semana-3/, semana-4/      Documentos de avance entregados.
   ├─ GUIA_DESARROLLADOR.md     (este documento)
   └─ GUIA_ESTUDIANTE.md        Guía didáctica.
```

**¿Por qué así?** Cada carpeta de primer nivel es un programa independiente que se compila y se despliega por separado (app → APK, backend → servidor, firmware → ESP32). Lo que los une son **contratos** (formatos JSON y rutas HTTP) que están escritos en `docs/especificaciones.md` §4.3 y §4.6 y replicados en el código (ver §7). La regla 6 de `ritual.md` obliga a cambiar los dos lados del contrato a la vez.

---

## 4. Backend (ASP.NET Core + PostgreSQL)

### 4.1 Capas y regla de dependencia

```
 Petición HTTP
     │
     ▼
 ManejoErroresMiddleware ── atrapa excepciones y las convierte en ApiResponse
     │
     ▼
 Autenticación JWT / filtro ClaveRobot ── ¿quién llama?
     │
     ▼
 Controller  ── lee la ruta, el cuerpo (DTO) y el usuario del token; llama al service; arma la respuesta HTTP
     │  (solo conoce interfaces I…Service)
     ▼
 Service     ── reglas de negocio: validaciones, transiciones, permisos; convierte entidades ↔ DTOs
     │  (solo conoce interfaces I…Repository)
     ▼
 Repository  ── consultas LINQ con EF Core; siempre filtra por usuario
     │
     ▼
 AppDbContext ── mapeo de clases a tablas de PostgreSQL
```

Reglas que se cumplen en todo el backend:

- Un controller **nunca** toca `AppDbContext`. Un service **nunca** toca `AppDbContext` (usa repositorios). Solo los repositorios lo hacen.
- Las dependencias se piden por **interfaz** en el constructor (inyección de dependencias). Por eso las pruebas pueden pasar repositorios falsos.
- Los errores de negocio se lanzan como `ReglaNegocioException(códigoHTTP, mensaje)` y el middleware los convierte en respuesta. Así ningún controller tiene `try/catch`.
- **Todas** las respuestas tienen la forma `{ exito, mensaje, datos, errores }` (`ApiResponse<T>`), incluso los 401/403/400 automáticos.

### 4.2 Proyecto y configuración

**`LittleCheeseWorks.Api.csproj`**

| Línea | Qué es | Por qué |
|---|---|---|
| 1 | `Sdk="Microsoft.NET.Sdk.Web"` | Proyecto web: trae Kestrel (servidor HTTP), MVC, archivos estáticos. |
| 4 | `net10.0` | Versión de .NET. |
| 5 | `Nullable enable` | El compilador avisa si algo puede ser `null`; por eso hay `?` en `Robot?` y `!` en algunos accesos. |
| 6 | `ImplicitUsings` | No hay que escribir `using System;`, `using System.Linq;`, etc. |
| 7-8 | `GenerateDocumentationFile` + `NoWarn 1591` | Genera el XML con los comentarios `/// <summary>` para que Swagger los muestre; 1591 apaga el aviso "falta comentario" en lo que no lo tiene. |
| 9 | `UserSecretsId` | Identificador de la carpeta donde `dotnet user-secrets` guarda los secretos de desarrollo (fuera del repo). |
| 13 | `Anthropic 13.18.0` | SDK oficial para llamar a Claude. |
| 14 | `BCrypt.Net-Next` | Hash de contraseñas. |
| 15 | `JwtBearer` | Validación de tokens JWT. |
| 16-19 | `EntityFrameworkCore.Design` (PrivateAssets all) | Solo para las herramientas `dotnet ef migrations`; no se publica con la app. |
| 20 | `Npgsql.EntityFrameworkCore.PostgreSQL` | Proveedor de EF Core para PostgreSQL. |
| 21 | `Swashbuckle.AspNetCore` | Genera Swagger (documentación interactiva de la API). |

**`appsettings.json`** — configuración **no secreta**. Los valores secretos aparecen como `VA_EN_USER_SECRETS` a propósito: si alguien olvida configurarlos, `Program.cs:61` detecta ese texto y no deja arrancar (para el JWT). `MinutosVigencia: 60` es la duración del token. `Logging` baja a `Warning` el registro de SQL para que la consola no se llene. `AllowedHosts: *` acepta cualquier nombre de host.

**`Properties/launchSettings.json`** — perfil `http` con `applicationUrl: http://0.0.0.0:5150`. `0.0.0.0` significa "escuchar en todas las tarjetas de red", necesario para que el **celular** (otra máquina) llegue a la API por la IP de la computadora. `launchBrowser: false` evita abrir el navegador cada vez.

### 4.3 `Program.cs` línea por línea

`Program.cs` usa *top-level statements* (no hay clase `Program` explícita). Se divide en 5 bloques marcados con comentarios.

**Líneas 1-14 — `using`.** Importa los espacios de nombres del propio proyecto (`Data`, `Dtos`, `Hubs`, `Models`, `Middleware`, `Repositories`, `Services`) y de ASP.NET (JWT, MVC, EF Core, tokens, OpenAPI).

**Línea 16 — `WebApplication.CreateBuilder(args)`.** Crea el "constructor" de la app: lee `appsettings.json`, variables de entorno, argumentos y, en Development, **user-secrets**. Todo eso queda en `builder.Configuration`.

**Bloque 1, líneas 22-23 — base de datos.**
```csharp
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
```
Registra `AppDbContext` con tiempo de vida *scoped* (una instancia por petición HTTP) y le dice que use PostgreSQL con la cadena `ConnectionStrings:Default`. La cadena real (con contraseña) viene de user-secrets, que pisa la de `appsettings.json`.

**Bloque 2, líneas 28-44 — inyección de dependencias.** Cada `AddScoped<IInterfaz, Clase>()` le dice al contenedor: "cuando alguien pida `IInterfaz`, crea una `Clase` nueva por petición". Se registran 7 repositorios (`Usuario`, `Cuarto`, `Punto`, `Entrega`, `Alerta`, `Robot`, `Admin`, `Analisis`) y 9 services (`Token`, `Auth`, `Cuarto`, `Punto`, `Entrega`, `Alerta`, `Robot`, `Admin`, `Analisis`).
> **¿Por qué *scoped*?** Porque dependen de `AppDbContext`, que es scoped. Un `DbContext` no es seguro entre hilos y lleva el registro de cambios de una sola operación.

**Líneas 48-51 — cliente de IA.**
```csharp
var claveIA = builder.Configuration["Anthropic:ApiKey"] ?? Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
builder.Services.AddSingleton(new ClienteIA(
    string.IsNullOrWhiteSpace(claveIA) ? null : new AnthropicClient { ApiKey = claveIA },
    builder.Configuration["Anthropic:Modelo"] ?? "claude-opus-5-5"));
```
- Busca la clave en user-secrets/config y, si no, en la variable de entorno estándar.
- Si no hay clave, guarda `null`: la API **arranca igual** y solo el endpoint de IA responde 503 (`AnalisisService.cs:231`).
- Es *singleton* (una instancia para toda la vida del servidor) porque el cliente HTTP de Anthropic está pensado para reutilizarse.
- `ClienteIA` es un `record` (definido en `AnalisisService.cs:23`) que envuelve el cliente y el nombre del modelo, para inyectarlos juntos.

**Línea 54 — `AddSignalR()`.** Activa SignalR, la librería de tiempo real (usa WebSocket por debajo).

**Bloque 3, líneas 59-63 — validación del secreto JWT.**
```csharp
if (string.IsNullOrWhiteSpace(secreto) || secreto == "VA_EN_USER_SECRETS" || secreto.Length < 32)
    throw new InvalidOperationException("Falta Jwt:Secret. ...");
```
Falla **al arrancar** si el secreto no existe, sigue con el texto de relleno o mide menos de 32 caracteres (HMAC-SHA256 necesita al menos 256 bits = 32 bytes). Es mejor que el servidor no arranque a que firme tokens con una clave débil o conocida.

**Líneas 65-79 — configuración de JWT.**
- `RequireHttpsMetadata = false`: permite HTTP sin TLS (necesario en la red local del laboratorio; ver §10).
- `ValidateIssuer/Audience/Lifetime/IssuerSigningKey = true`: el token debe venir de esta API (`Issuer`), estar dirigido a la app (`Audience`), no estar vencido y tener una firma válida con nuestra llave.
- `ClockSkew = TimeSpan.Zero`: por defecto .NET da 5 minutos de tolerancia al vencimiento; aquí se quita para que 60 minutos sean exactamente 60.

**Líneas 81-105 — eventos de JWT.**
- `OnMessageReceived` (84-90): un WebSocket del navegador **no puede mandar encabezados**, así que SignalR manda el token en la URL como `?access_token=`. Solo para rutas que empiezan con `/hubs` se toma de ahí.
- `OnChallenge` (91-99): cuando falta el token o no sirve, en lugar del 401 vacío que da ASP.NET por defecto, escribe un `ApiResponse` con un mensaje en español. `ctx.HandleResponse()` evita que ASP.NET escriba su propia respuesta encima.
- `OnForbidden` (100-104): igual para el 403 (rol sin permiso).

**Línea 107 — `AddAuthorization()`.** Habilita `[Authorize]` y `[Authorize(Roles = ...)]`.

**Líneas 110-117 — errores de validación con el mismo formato.** Por defecto, cuando un DTO no pasa sus `[Required]`, `[Range]`, etc., ASP.NET responde con un "ProblemDetails". Aquí se reemplaza por un `ApiResponse` con la lista de mensajes (`errores`). La app lee `errores` en `errores.ts:16`.

**Bloque 4, líneas 122-150 — Swagger.**
- `SwaggerDoc` con título, versión y una descripción con los 3 pasos para probar.
- `AddSecurityDefinition("Bearer")` + `AddSecurityRequirement`: agrega el botón **Authorize** donde se pega el token.
- 148-149: si existe el XML de documentación, lo incluye (por eso los `/// <summary>` de los controllers aparecen en Swagger).

**Línea 153 — CORS.** `AllowAnyOrigin/AnyHeader/AnyMethod`: cualquier página web puede llamar a la API. Necesario para Expo web en desarrollo; es una debilidad para producción (§10).

**Bloque 5, línea 158 — `builder.Build()`.** A partir de aquí ya no se registran servicios; se arma el *pipeline* (orden en que pasa cada petición).

**Líneas 161-179 — migraciones y primer administrador.**
```csharp
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
```
- Crea un *scope* manual (fuera de una petición no hay uno) para pedir el `DbContext`.
- `MigrateAsync()` aplica las migraciones pendientes: la base se crea/actualiza sola al arrancar.
- 168-178: si está configurado `Admin:CorreoInicial` y ese usuario ya existe y no es administrador, lo sube a `Administrador`. Resuelve el problema "huevo y gallina": para dar roles hace falta un administrador.

**Línea 181 — `UseMiddleware<ManejoErroresMiddleware>()`.** Va **primero** para envolver todo lo demás: cualquier excepción en cualquier capa termina aquí.

**Líneas 183-187 — redirección `/feria` → `/feria/`.** Sin la diagonal final, el navegador resolvería `signalr.min.js` como `/signalr.min.js` (ruta equivocada).

**Líneas 188-189 — archivos estáticos.** `UseDefaultFiles` convierte `/feria/` en `/feria/index.html`; `UseStaticFiles` sirve lo que hay en `wwwroot/`.

**Líneas 190-196 — Swagger UI en la raíz** (`RoutePrefix = string.Empty`): abrir `http://localhost:5150` muestra la documentación.

**Líneas 197-199 — CORS, autenticación, autorización**, en ese orden obligatorio: primero se decide si el origen puede llamar, luego *quién* es (autenticación), luego *qué puede hacer* (autorización).

**Líneas 200-201 — rutas.** `MapControllers()` activa las rutas de los atributos `[Route]`; `MapHub<RobotHub>("/hubs/robots")` publica el hub de SignalR.

**Línea 203 — `app.Run()`.** Empieza a escuchar.

### 4.4 Modelos (`Models/`)

**`Entidades.cs`**

- `Roles` (5-9) y `EstadosEntrega` (11-18): clases estáticas con constantes `string`. Se usan en lugar de escribir `"Administrador"` a mano en cada lugar (evita errores de dedo) y coinciden con los `CHECK` de la base (`AppDbContext.cs:23, 77`).
- `Usuario` (20-32): `PasswordHash` (nunca la contraseña), `Rol` por defecto `Operador`, `Activo` (para desactivar cuentas sin borrarlas), `FechaCreacion` en UTC. `Cuartos` y `Entregas` son *propiedades de navegación* (EF Core las llena con `Include`).
- `Cuarto` (34-46): medidas en `decimal` (precisión exacta, sin errores de redondeo binario) y la posición de la base (`BaseX`, `BaseY`) **medida desde la esquina superior izquierda**.
- `PuntoGuardado` (48-58): punto con nombre dentro de un cuarto, también desde la esquina.
- `Robot` (60-73): `ClaveHash` (SHA-256 de la clave del robot), `ClavePista` (los últimos 4 caracteres, para reconocerla sin revelarla) y `UltimaConexion` (para saber si está "en línea").
- `Entrega` (75-93): un viaje. `PuntoId` es opcional (se puede ir a una coordenada libre). `EsDemo` marca datos de demostración. `FechaFin` es `null` mientras está abierta.
- `ObjetoDetectado` (95-106) y `Alerta` (108-120). La alerta **no** tiene `UsuarioId`: se sabe de quién es por su entrega (ver `AlertaRepository.cs:21`).

**`Telemetria.cs`**

- `Telemetria` (6-23): una lectura del robot. `Id` es `long` porque llega una por segundo y crece rápido. `Rumbo` en radianes. `Bateria` está marcada como **obsoleta** (el robot ya no la mide; la columna queda hasta una migración que la borre, pendiente en `TODO.md`). `DistanciaCm` es nullable: `null` = el sonar no vio nada.
- `AnalisisIA` (26-40): un reporte de la IA. Guarda las métricas enviadas y el resultado como JSON (`jsonb` en PostgreSQL) y los tokens consumidos (para saber el costo).

### 4.5 `Data/AppDbContext.cs` y migraciones

`AppDbContext` hereda de `DbContext` y usa un *constructor primario* (`(DbContextOptions<AppDbContext> options) : DbContext(options)`), sintaxis de C# 12.

- Líneas 8-16: un `DbSet<T>` por tabla. `=> Set<T>()` evita advertencias de nulabilidad.
- `OnModelCreating` (18-132) configura cada tabla con la *Fluent API*:

| Tabla | Configuración | Por qué |
|---|---|---|
| Usuarios | `CHECK Rol IN ('Operador','Administrador')`, `Email` único, longitudes máximas, `FechaCreacion DEFAULT now()` | La base garantiza la regla aunque alguien escriba con SQL directo. El índice único evita dos cuentas con el mismo correo aunque dos registros lleguen al mismo tiempo. |
| Cuartos | `CHECK AnchoM > 0 AND LargoM > 0`, `CHECK base dentro del cuarto`, `HasPrecision(5,2)` | Hasta 999.99 m con 2 decimales (centímetros). Borrar un usuario borra sus cuartos (`Cascade`). |
| PuntosGuardados | Índice único `(CuartoId, Nombre)` | No se repite el nombre dentro del mismo cuarto. Borrar un cuarto borra sus puntos. |
| Robots | Nombre único, `HasData(Robot 1 "Queso-01")` | *Seed*: siempre existe el robot 1, que es el que usan las entregas por defecto. |
| Entregas | `CHECK Estado IN (...)`, `Restrict` hacia Usuario y Robot, `SetNull` hacia Punto | No se puede borrar un usuario/robot con historial; si se borra un punto, la entrega se queda en el historial sin punto. |
| ObjetosDetectados | `Cascade` desde Entrega | Los objetos no tienen sentido sin su entrega. |
| Alertas | `Restrict` hacia Robot, `SetNull` hacia Entrega | |
| Telemetrias | Índice `(RobotId, Fecha)` | Casi todas las consultas son "lecturas de este robot desde tal fecha". |
| AnalisisIA | Columnas `jsonb`, índice `(UsuarioId, Fecha)` | `jsonb` permite consultar dentro del JSON si algún día hace falta. |

**Migraciones (`Data/Migrations/`)** — archivos generados por `dotnet ef migrations add`. **No se editan a mano.**

- `20261123080404_Inicial.cs`: crea las 7 tablas originales.
- `20261208044632_RobotConectadoIA.cs`: agrega `ClaveHash`, `ClavePista`, `UltimaConexion` a Robots, `EsDemo` a Entregas, crea `Telemetrias` y `AnalisisIA` con sus índices.
- `*.Designer.cs`: foto del modelo en ese momento (la usa EF internamente).
- `AppDbContextModelSnapshot.cs`: foto del modelo actual; EF la compara con las clases para generar la siguiente migración.

### 4.6 DTOs (`Dtos/`)

Un **DTO** (*Data Transfer Object*) es la forma en que los datos entran o salen por HTTP. Se separan de las entidades para:
1. No exponer campos internos (por ejemplo `PasswordHash` o `ClaveHash`).
2. Validar la entrada con atributos.
3. Poder cambiar la base sin romper el contrato con la app.

**`Dtos.cs`**
- `ApiResponse<T>` (6-18): la forma única de respuesta. `Ok(datos, mensaje)` y `Error(mensaje, errores)` son *métodos fábrica* estáticos para no repetir `new ApiResponse { ... }`.
- `RegistroDto` (21-35): `[Required]`, `[EmailAddress]`, `[StringLength(64, MinimumLength = 8)]` para la contraseña. Los `ErrorMessage` están en español porque llegan tal cual a la pantalla.
- `LoginDto`, `UsuarioDto` (record inmutable, sin hash), `LoginRespuestaDto` (token + vencimiento + usuario).
- `CuartoGuardarDto` (48-62): `[Range(0.5, 999.99)]` para medidas. `CuartoDto` incluye `TotalPuntos` (calculado).
- `PuntoGuardarDto`, `PuntoDto`.

Las clases de **entrada** son `class` con `{ get; set; }` (el *model binder* necesita poder asignar); las de **salida** son `record` (inmutables, concisos).

**`EntregaDtos.cs`** — `EntregaCrearDto` (destino, cuarto, punto opcional, robot opcional), `EntregaEstadoDto`, `ObjetoCrearDto` (rango negativo permitido porque un objeto puede detectarse fuera de lo esperado), `EntregaDto` (fila del historial con `DuracionSegundos`, `TotalObjetos`, `TotalAlertas` ya calculados), `EntregaDetalleDto`, `ResumenEntregasDto`, `AlertaCrearDto`, `AlertaDto`.

**`RobotYAnalisisDtos.cs`** — DTOs del robot (`RobotGuardarDto`, `RobotDto` con `EnLinea`, `RobotClaveDto` que es la **única** vez que la clave completa sale de la API), de lo que manda el robot (`TelemetriaEntradaDto` con rangos de seguridad: x/y entre -100 y 100 m, rumbo entre -10 y 10 rad), de administración (`UsuarioAdminDto`, `CambiarRolDto`, `CambiarActivoDto`), de métricas (`MetricasDto` y sus partes) y de IA (`AnalisisIADto`, que lleva el resultado como `JsonElement` para pasarlo tal cual).

### 4.7 `Middleware/ManejoErroresMiddleware.cs`

```csharp
public class ReglaNegocioException(int codigo, string mensaje) : Exception(mensaje)
{
    public int Codigo { get; } = codigo;
    public static ReglaNegocioException NoEncontrado(string que) => new(404, $"{que} no existe o no es tuyo.");
    public static ReglaNegocioException Conflicto(string mensaje) => new(409, mensaje);
    public static ReglaNegocioException Invalido(string mensaje) => new(400, mensaje);
}
```
- Una excepción propia que **lleva el código HTTP**. Los services lanzan `ReglaNegocioException.NoEncontrado("El cuarto")` sin saber nada de HTTP más allá del número.
- El mensaje "no existe **o no es tuyo**" es deliberado: no se revela si un recurso de otro usuario existe (evita enumerar ids ajenos).

`InvokeAsync` (20-38): envuelve `await next(context)` en `try`. Si es `ReglaNegocioException`, responde con su código y mensaje. Cualquier otra excepción se **registra en el log** con la ruta y se responde 500 con un mensaje genérico (nunca se manda el *stack trace* al cliente).

### 4.8 `Filters/ClaveRobotAttribute.cs`

El robot no tiene usuario ni contraseña: se identifica con una **clave larga aleatoria** en el encabezado `X-Robot-Key`.

- Línea 13: es un `Attribute` (se pone como `[ClaveRobot]` encima del controller) y un `IAsyncActionFilter` (código que corre antes de la acción).
- Líneas 17-18: `Hash(clave)` = SHA-256 en hexadecimal minúsculas. Lo usa también `RobotService` al generar la clave.
- 22-27: si falta el encabezado → 401 con `ApiResponse`.
- 30-31: pide el repositorio al contenedor (`RequestServices`) porque un atributo no puede recibir dependencias por constructor; busca un robot **activo** con ese hash.
- 32-36: si no existe → 401.
- 37: guarda el robot en `HttpContext.Items["Robot"]` para que el controller lo use sin volver a consultarlo.
> **¿Por qué SHA-256 y no BCrypt?** BCrypt es lento a propósito (~100 ms) para frenar ataques de fuerza bruta sobre contraseñas *humanas* (cortas, adivinables). La clave del robot tiene 48 caracteres hexadecimales aleatorios (192 bits): no se puede adivinar, y el robot llama una vez por segundo, así que BCrypt solo gastaría CPU. Para claves aleatorias largas un hash rápido es suficiente.

### 4.9 `Hubs/RobotHub.cs`

- `[Authorize]`: solo con token JWT válido (llega por `?access_token=`, ver §4.3).
- `Grupo(robotId)` → `"robot-1"`. SignalR permite agrupar conexiones.
- `Seguir(robotId)`: el cliente se une al grupo; desde ese momento recibe `telemetria` y `alerta` de ese robot.
- `DejarDeSeguir(robotId)`: sale del grupo.
- Quien **emite** no es el hub sino `RobotService`, usando `IHubContext<RobotHub>` (`RobotService.cs:110, 122, 140`). El hub solo administra suscripciones.

### 4.10 Controllers (`Controllers/`)

**`BaseController.cs`** — clase abstracta de la que heredan los controllers con usuario:
```csharp
protected int UsuarioId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
```
Lee el id del usuario **del token** (claim `NameIdentifier`, lo pone `TokenService.cs:28`). **Nunca** se acepta un `usuarioId` en el cuerpo o en la URL: así nadie puede pedir datos de otro cambiando un número.

**Patrón de un controller CRUD** (ejemplo `CuartosController.cs`):

| Líneas | Código | Por qué |
|---|---|---|
| 9 | `[ApiController]` | Valida el DTO automáticamente (responde 400 sin entrar al método) y toma el cuerpo como JSON. |
| 10 | `[Authorize]` | Todo el controller requiere token. |
| 11 | `[Route("api/cuartos")]` | Ruta base. |
| 12 | `[Tags("2. Cuartos")]` | Agrupa y ordena en Swagger. |
| 13 | `CuartosController(ICuartoService servicio) : BaseController` | Constructor primario: recibe el service por interfaz. |
| 15-17 | `[HttpGet] Listar()` → `Ok(ApiResponse.Ok(await servicio.ListarAsync(UsuarioId)))` | Una línea: delega y envuelve. |
| 19-21 | `[HttpGet("{id:int}")]` | `:int` es una *restricción de ruta*: `/api/cuartos/abc` da 404 sin llegar al método. |
| 23-29 | `[HttpPost] Crear` → `CreatedAtAction(nameof(Obtener), new { id }, ...)` | Responde **201 Created** con el encabezado `Location` apuntando al nuevo recurso (REST correcto). |
| 31-33 | `[HttpPut("{id:int}")] Editar` | Reemplazo completo. |
| 35-40 | `[HttpDelete("{id:int}")] Eliminar` | Responde con el id borrado. |

Ningún controller tiene reglas, `if`, ni acceso a datos. Eso es la **separación de responsabilidades** en el backend.

**Resumen de endpoints:**

| Controller (archivo) | Método y ruta | Quién | Qué hace |
|---|---|---|---|
| Auth (`AuthController.cs`) | `POST /api/auth/registro` | Público | Crea cuenta Operador (201). |
| | `POST /api/auth/login` | Público | Regresa token JWT de 60 min. |
| | `GET /api/auth/perfil` | Token | Datos del dueño del token. |
| Cuartos | `GET/POST /api/cuartos`, `GET/PUT/DELETE /api/cuartos/{id}` | Token | CRUD de cuartos del usuario. |
| Puntos | `GET /api/puntos?cuartoId=`, `GET/PUT/DELETE /api/puntos/{id}`, `POST /api/puntos` | Token | CRUD de puntos. |
| Entregas | `GET /api/entregas?estado=&dias=&limite=` | Token | Historial (más nuevas primero). |
| | `GET /api/entregas/resumen` | Token | Totales por estado y promedio. |
| | `GET /api/entregas/{id}` | Token | Detalle con objetos y alertas. |
| | `POST /api/entregas` | Token | Registra salida (cancela la anterior abierta). |
| | `PATCH /api/entregas/{id}/estado` | Token | Entregada/Cancelada/Fallida. |
| | `POST /api/entregas/{id}/objetos` | Token | Objeto encontrado en ruta. |
| Alertas | `GET /api/alertas?soloPendientes=&limite=` | Token | Alertas del usuario. |
| | `POST /api/alertas` | Token | Guarda una alerta ligada a una entrega. |
| | `PATCH /api/alertas/{id}/atender`, `PATCH /api/alertas/atender-todas` | Token | Marcar atendidas. |
| Robots (`RobotYAnalisisControllers.cs`) | `GET /api/robots`, `GET /api/robots/{id}`, `GET /api/robots/{id}/telemetria?minutos=` | Token | Lista con última lectura y "en línea". |
| | `POST /api/robots`, `PUT /api/robots/{id}`, `POST /api/robots/{id}/clave` | **Administrador** | Alta/edición y generación de clave (RF-13). |
| Dispositivo | `POST /api/dispositivo/telemetria`, `POST /api/dispositivo/eventos` | **Clave del robot** (`[AllowAnonymous][ClaveRobot]`) | Lo llama el ESP32. |
| Admin | `GET /api/admin/usuarios`, `PATCH .../{id}/rol`, `PATCH .../{id}/activo` | **Administrador** | Gestión de usuarios. |
| Análisis | `GET /api/analisis/metricas?dias=&global=&incluirDemo=` | Token (`global` solo admin) | Métricas sin IA. |
| | `POST /api/analisis/ia`, `GET /api/analisis/ia/ultimo`, `GET /api/analisis/ia` | Token | Reporte con Claude, último, historial. |
| | `POST/DELETE /api/analisis/datos-demo` | Token | Crea/borra datos de demostración. |
| (Hub) | `/hubs/robots` | Token | `Seguir(id)`, eventos `telemetria` y `alerta`. |

Detalles a notar en `RobotYAnalisisControllers.cs`:
- `DispositivoController` hereda de `ControllerBase` (no de `BaseController`) porque **no hay usuario**; usa `Robot => (Robot)HttpContext.Items["Robot"]!` (línea 61), que dejó el filtro.
- Línea 67: pasa la IP del robot (`RemoteIpAddress.MapToIPv4()`) para guardarla.
- `AnalisisController.EsAdmin` (107): `global && EsAdmin` (116, 123) — si un operador manda `global=true`, se ignora en silencio: solo ve lo suyo.

### 4.11 Services (`Services/`)

Cada archivo define una **interfaz** (`IAuthService`) y su **implementación** (`AuthService`) juntas.

**`TokenService.cs`** — genera el JWT:
- 22: llave simétrica con el secreto.
- 23: vencimiento = ahora + `MinutosVigencia` (60 por defecto).
- 26-32: *claims* (datos dentro del token): id, email, nombre, rol. Con el rol funciona `[Authorize(Roles=...)]`.
- 34-38: firma HMAC-SHA256 con issuer y audience.
- **Importante:** un JWT está **firmado, no cifrado**. Cualquiera que lo tenga puede leer los claims (están en Base64). Por eso no se mete nada secreto en él.

**`AuthService.cs`**
- `RegistrarAsync` (21-39): normaliza el correo (`Trim().ToLowerInvariant()`) para que `Ana@X.com` y `ana@x.com` sean el mismo; 409 si existe; **`BCrypt.HashPassword`** (línea 34) genera hash con *salt* aleatorio incluido; el rol es `Operador` salvo que el correo sea `Admin:CorreoInicial`.
- `LoginAsync` (41-53): busca por correo normalizado; `BCrypt.Verify` compara; **mismo mensaje** para correo inexistente y contraseña equivocada (línea 45-47) para no revelar qué correos están registrados; 403 si la cuenta está desactivada; genera el token.
- `PerfilAsync`: lee por id.
- `AUsuarioDto`: convierte la entidad a DTO **sin** el hash.

**`CuartoService.cs`** — `ValidarBase` (base dentro del cuarto); en `EditarAsync` (34-48) revisa que al achicar el cuarto **ningún punto quede afuera** y dice cuáles; `BuscarAsync` lanza 404 si no existe o es de otro.

**`PuntoService.cs`** — `ValidarAsync` (53-66): el cuarto es del usuario, las coordenadas caen dentro, el nombre no se repite (ignorando mayúsculas, y excluyendo el propio punto al editar con `idActual`).

**`EntregaService.cs`** — el más importante del dominio.
- `Transiciones` (24-31): **máquina de estados** como diccionario. `Pendiente → EnRuta|Cancelada`; `EnRuta → Entregada|Cancelada|Fallida`; los finales no salen.
- `PuedeCambiar` (33-34): consulta el diccionario; es `public static` para probarlo directo.
- `HistorialAsync` (36-47): valida el filtro de estado, limita `limite` a 1..200 (`Math.Clamp`, evita pedir un millón de filas), convierte `dias` en fecha, y cuenta alertas por entrega **en una sola consulta** (`ContarPorEntregaAsync`) para no hacer una consulta por fila (problema N+1).
- `ResumenAsync` (49-61): totales y promedio de duración solo de las entregadas con fecha fin.
- `CrearAsync` (73-113): verifica cuarto y robot; si viene `PuntoId`, **el destino es el del punto** (no el que mandó la app) y el punto debe ser del mismo cuarto; valida que el destino caiga dentro; **cancela las entregas abiertas** del usuario (el robot solo lleva una carga a la vez); crea la nueva ya `EnRuta`; vuelve a leerla con `Include` para tener el nombre del robot y del punto.
- `CambiarEstadoAsync` (115-129): estado inexistente → 400; mismo estado → no hace nada (idempotente: si la app reintenta, no falla); transición inválida → 409; si el nuevo estado es final (no tiene salidas), pone `FechaFin`.
- `RegistrarObjetoAsync`: solo si va `EnRuta`.
- `ADto` (143-147): calcula `DuracionSegundos`.

**`AlertaService.cs`** — `Descripciones` (19-25): texto en español para cada código conocido; `DescripcionDe` da uno genérico para códigos nuevos. Lo reutilizan `RobotService` y los datos demo. `CrearAsync` normaliza el código a mayúsculas.

**`RobotService.cs`** (contiene también `AdminService`)
- `VentanaEnLinea = 10 s`: un robot está "en línea" si mandó algo en los últimos 10 s.
- `VentanaDuplicado = 60 s`: la misma alerta en la misma entrega en menos de 60 s no se guarda dos veces (puede llegar del robot **y** de la app).
- `GenerarClaveAsync` (70-80): `lcw_<id>_<48 hex>` con `RandomNumberGenerator` (generador **criptográfico**, no `Random`); guarda solo el hash y la pista `...abcd`; la clave completa se devuelve una sola vez con un aviso.
- `RecibirTelemetriaAsync` (89-112): normaliza el estado, convierte `-1` del sonar en `null`, actualiza `UltimaConexion`, versión e IP del robot, guarda (un solo `SaveChanges` guarda la lectura y los cambios del robot, porque el robot viene rastreado del filtro) y **emite** `telemetria` al grupo SignalR.
- `RecibirEventoAsync` (114-142): busca la entrega `EnRuta` (no demo) del robot; si no hay, solo avisa en tiempo real; si ya existe la misma alerta reciente, no duplica; si no, la guarda y emite `alerta`.
- `AdminService` (160-197): cambiar rol o activar/desactivar; `RevisarQueQuedeOtroAdmin` impide quitarse el rol a sí mismo y dejar el sistema sin administradores activos.

**`AnalisisService.cs`** (415 líneas) — tres partes:

1. **Métricas sin IA** (`MetricasAsync`, 35-119):
   - `Zona = America/Mazatlan` (28-29): las horas se agrupan en hora de Culiacán, no en UTC (si no, "las 10 am" saldría como "las 5 pm").
   - Totales y `TasaExito = entregadas / cerradas`.
   - Duración: promedio, mediana, percentil 90, mínimo y máximo (`Percentil` con interpolación lineal, 393-400).
   - Conteo por hora (24 casillas), por día de la semana (7) y por fecha.
   - Destinos agrupados por nombre de punto o por coordenada redondeada, top 12.
   - Alertas por código.
   - **Zonas problema** (101-113): divide el cuarto en celdas de 0.5 × 0.5 m (`Celda`) y cuenta cuántas entregas terminaron mal (fallidas, canceladas o con alerta) en cada una; top 8.
   - Telemetría (`MetricasTelemetriaAsync`, 122-154): suma distancia entre lecturas consecutivas **descartando saltos** (más de 1 m o más de 10 s, que significan reinicio o recalibración), minutos en movimiento y veces que apareció un obstáculo.
2. **IA** (`GenerarIAAsync`, 229-295):
   - 503 si no hay cliente; 400 si hay menos de 3 entregas (`MinimoEntregasIA`).
   - `Instrucciones` (157-176): *system prompt* en español para público de feria, prohíbe inventar números, pide citar evidencia y avisar si hay datos demo.
   - `Esquema` (179-227): **JSON Schema** de la respuesta (`titular`, `resumen`, `hallazgos[]`, `recomendaciones[]`, `alertasClave[]`, `calidadDatos`, `datoCurioso`). Con *salida estructurada* (`BetaJsonOutputFormat`) el modelo está obligado a respetar esa forma, así la app y el tablero pueden leer los campos sin parsear texto libre.
   - `Effort.Medium`, `MaxTokens = 16000`, y `Fallbacks = new Default()` con la beta `server-side-fallback`: si un filtro rechaza la petición, Anthropic reintenta con otro modelo.
   - Errores mapeados: excepción de la API → 502; `Refusal` → 502; `MaxTokens` → 502; JSON inválido → 502 (y se registra el texto).
   - Guarda en `AnalisisIA` el modelo que **realmente** respondió (`NombreModelo`, puede ser el de respaldo), las métricas, el resultado y los tokens.
   - Solo se mandan **métricas agregadas**, no nombres ni correos (privacidad).
3. **Datos demo** (`CrearDemoAsync`, 310-383): genera de 1 a 60 días de viajes con patrones realistas (más viajes entre semana, horas pico, el destino más lejano es "difícil" con 22 % de fallas y obstáculos, más cancelaciones después de las 18 h). Acepta `semilla` para que sea reproducible. Todo con `EsDemo = true`; las alertas de más de 2 días quedan atendidas.

### 4.12 Repositories (`Repositories/`)

Cada repositorio recibe `AppDbContext` y expone métodos con nombres del dominio. Patrones comunes:
- `AsNoTracking()` en lecturas que no se van a modificar: EF no guarda copia para detectar cambios (más rápido, menos memoria).
- Sin `AsNoTracking()` cuando el service va a modificar la entidad y luego llamar `GuardarCambiosAsync()` (EF detecta qué cambió y genera el `UPDATE`).
- **Filtro por usuario en la consulta**, no después: `CuartoRepository.ObtenerAsync` busca `c.Id == id && c.UsuarioId == usuarioId`. `PuntoRepository` filtra por `p.Cuarto!.UsuarioId` (el punto no tiene usuario; lo hereda del cuarto). `AlertaRepository.DelUsuario` (21-22) filtra por `a.Entrega.UsuarioId`.
- `ContarPorEntregaAsync` usa `GroupBy` en SQL.
- `RobotRepository.UltimasAsync` (39-48): la última lectura de cada robot con `GroupBy` + `OrderByDescending().First()`.
- `TelemetriaAsync` (50-56): toma las `limite` más nuevas y luego las reordena de vieja a nueva (para dibujar el rastro en orden).
- `AnalisisRepository.AgregarDemoAsync` (164-171): guarda primero las entregas para obtener sus `Id` y luego asigna `EntregaId` a las alertas.
- `BorrarDemoAsync` (173-179): `ExecuteDeleteAsync` borra en SQL directo sin cargar las filas; primero las alertas porque su relación con Entrega es `SetNull`, no `Cascade`.

### 4.13 Pruebas (`LittleCheeseWorks.Tests/`)

- `LittleCheeseWorks.Tests.csproj`: xUnit, referencia al proyecto de la API, `using Xunit` global.
- **`Fakes.cs`**: implementaciones en memoria de `ICuartoRepository`, `IPuntoRepository`, `IEntregaRepository`, `IAlertaRepository`, `IUsuarioRepository` y `ITokenService`. Imitan el filtro por usuario de los reales. `FakeTokens` devuelve `"token-<id>"`.
  > Estas pruebas existen **gracias** a la separación por interfaces: el service no sabe si habla con PostgreSQL o con una lista.
- 41 casos: `AlertaServiceTests` (5), `AuthServiceTests` (8: operador por defecto, admin inicial, correo repetido sin importar mayúsculas, login correcto, mismo 401 para correo o contraseña mal, cuenta desactivada 403), `CuartoServiceTests` (5), `EntregaServiceTests` (18: transiciones, destino del punto, cancelar la anterior, objetos solo en ruta, resumen, no tocar entregas ajenas), `PuntoServiceTests` (5).
- No hay pruebas de `RobotService`, `AdminService`, `AnalisisService` ni de integración de controllers (pendiente en `TODO.md`).

### 4.14 Robot virtual (`backend/herramientas/robot_virtual.py`)

Script Python sin dependencias externas (solo biblioteca estándar) que hace lo mismo que el ESP32 con `USAR_API = true`:
- `publicar()` (23-33): POST JSON con `X-Robot-Key`, tiempo máximo 3 s; regresa el código HTTP o `None`.
- `enviar()` (49-57): arma la lectura como el firmware y espera 1 s; si recibe 401 termina con un mensaje.
- `ir()` (59-71): avanza 0.15 m por segundo en línea recta; con 30 % de probabilidad simula un obstáculo cerca del destino.
- Ciclo principal (73-83): `ESPERANDO_CARGA` → `LISTO` → `EN_RUTA` → `ENTREGANDO` → `REGRESANDO` → repetir con el siguiente destino.
- Uso: probar `/feria/` sin el robot físico o como respaldo el día de la feria.

### 4.15 Tablero de la feria (`wwwroot/feria/index.html`)

Una sola página HTML con CSS y JS embebidos (329 líneas) más `signalr.min.js` (cliente oficial de SignalR).
- Login propio (formulario, líneas 139-147) contra `/api/auth/login`; el token se guarda en `sessionStorage` (se borra al cerrar la pestaña).
- `api()` (160+): `fetch` con `Authorization: Bearer`; si recibe 401 llama `salir()`.
- `iniciar()` (300-321): carga el primer cuarto y sus puntos, escoge el robot (en línea, o con clave, o el primero), trae la telemetría de los últimos 5 minutos para el rastro, carga métricas y el último análisis, y abre SignalR.
- `conectarTiempoReal()` (323-334): `HubConnectionBuilder().withUrl('/hubs/robots', { accessTokenFactory })`, escucha `telemetria` (pinta al robot) y `alerta` (recarga métricas), se re-suscribe al reconectar.
- `escapar()` (260): convierte texto en HTML seguro antes de insertarlo; evita que un texto con `<script>` (por ejemplo, devuelto por la IA o un nombre de punto) se ejecute (protección XSS).
- Dibuja el mapa en SVG, la gráfica por hora, la tabla de destinos y el reporte de IA. Botones "Analizar con IA" y "Datos demo".
- Sigue mostrando un chip de **Batería** aunque el robot ya no la mide (ver §12).

---

## 5. App móvil (React Native + Expo)

### 5.1 Stack y configuración

**`package.json`**
- `"main": "expo-router/entry"`: el punto de entrada no es un `App.tsx`; Expo Router arma la navegación a partir de los archivos de `src/app/`.
- Scripts: `start` (servidor de desarrollo de Expo), `android`, `typecheck` (`tsc --noEmit`: revisa tipos sin generar archivos) y `test` (`node --import ./pruebas/register.mjs --test "pruebas/*.test.mjs"`: corre las pruebas con el *test runner* integrado de Node, sin Jest).
- Dependencias clave: `expo-router` (navegación por archivos), `expo-secure-store` (almacenamiento **cifrado**), `@react-native-async-storage/async-storage` (almacenamiento simple, sin cifrar), `axios` (HTTP), `react-native-svg` (mapa y dibujos), `@expo/vector-icons` (iconos Ionicons), `react-native-safe-area-context` (respetar la muesca y la barra de estado), `expo-splash-screen`, `expo-status-bar`, `expo-build-properties`.

**`app.json`**
- `name: "Pequeño Queso"`, `slug`, `scheme: "pequenoqueso"` (para enlaces profundos), `orientation: portrait`, `userInterfaceStyle: light` (solo tema claro).
- `android.package: mx.uadeo.littlecheeseworks` (identificador único en Android).
- Plugins: `expo-router`, `expo-secure-store`, `expo-splash-screen`, `expo-status-bar` y `expo-build-properties` con **`usesCleartextTraffic: true`**: Android 9+ bloquea HTTP sin cifrar por defecto; se habilita porque la API y el robot están en la red local sin HTTPS (`http://` y `ws://`). Es una concesión consciente (§10).
- `experiments.typedRoutes: true`: TypeScript revisa que `router.push('/historial/5')` apunte a una ruta que existe.

**`tsconfig.json`** — extiende la base de Expo, `strict: true` (máxima revisión de tipos) y el alias `@/*` → `./src/*`, para importar `@/features/auth/AuthContext` en lugar de `../../../features/auth/AuthContext`.

**`.npmrc`** — `legacy-peer-deps=true`: algunos paquetes declaran versiones de React distintas; sin esto `npm install` se niega a instalar.

### 5.2 Organización por capas

```
 src/app/…          PANTALLAS (UI): qué se ve, estado local de formularios, navegación.
     │  usa hooks: useAuth(), useCuarto(), useRobot(), useEntregas()  (y analisisApi en Análisis)
     ▼
 src/features/…     LÓGICA por dominio:
     ├─ *Context.tsx   estado global de la feature + acciones (Provider + hook)
     ├─ *Reducer.ts    cómo cambia el estado (función pura)
     ├─ *Api.ts        acceso a datos: implementación API y local (mismo contrato)
     ├─ *Service.ts    operaciones (auth) o interfaz (robot)
     └─ modelo / seguimiento / formato   lógica pura sin React ni red (probada con node --test)
     ▼
 src/shared/api/…   infraestructura HTTP (axios + token + servidor + errores)
 src/shared/components/…   piezas visuales reutilizables, sin lógica de negocio
 src/constants/Theme.ts    tokens de diseño
```

Reglas que se cumplen:
- **Las pantallas no importan `axiosInstance`.** Solo `login`, `registro` y `perfil` importan `shared/api/servidor` (para mostrar o guardar la dirección del servidor) y `errores` (para el mensaje). Se movió así a propósito el 08/12 (nota de cierre en `ritual.md`).
- **Las features no tienen JSX de pantalla.** Los `*Context.tsx` solo devuelven `<X.Provider>`.
- **La lógica difícil es pura** (`modelo.ts`, `seguimiento.ts`, `robotReducer.ts`, `RobotSimulado.ts`, `formato.ts`): no importa React ni hace red, por eso se prueba con Node directamente.
- La excepción es `historial/analisis.tsx`, que llama `analisisApi` directo (no hay `AnalisisContext`). Es aceptable porque `analisisApi` ya es la capa de servicio y el estado es local a esa pantalla.

### 5.3 Árbol de providers (`src/app/_layout.tsx`)

```tsx
<AuthProvider>            ① sesión (todo lo demás depende de saber si hay usuario y en qué modo)
  <CuartoProvider>        ② usa useAuth() para elegir cuartoApi o cuartoLocal
    <RobotProvider>       ③ usa useCuarto() para que el simulador conozca las medidas
      <EntregasProvider>  ④ usa useAuth(), useCuarto() y useRobot() para registrar entregas
        <StatusBar style="dark" />
        <Navegacion />
```
**El orden importa:** un provider solo puede usar el hook de los que están **afuera** de él. `EntregasProvider` está más adentro porque depende de los otros tres.

`Navegacion` (líneas 12-35):
- `SplashScreen.preventAutoHideAsync()` (línea 10, fuera del componente): mantiene la pantalla de carga mientras se revisa si hay sesión guardada.
- Mientras `estado === 'checking'` devuelve `null` (no dibuja nada) y luego oculta el splash.
- `Stack.Protected guard={estado === 'authenticated'}` envuelve `(tabs)`: si no hay sesión, esas rutas **no existen**, aunque alguien intente navegar a ellas. Lo inverso para `(auth)`. Al cambiar el estado (login/logout) Expo Router redirige solo.
- `src/app/index.tsx`: la ruta `/` redirige a `/mapa` o `/login`.

### 5.4 `shared/api/` — infraestructura HTTP

**`servidor.ts`** — dónde está la API.
- `SERVIDOR_POR_DEFECTO = 'http://10.0.2.2:5150'`: en el emulador de Android, `10.0.2.2` es la computadora anfitriona.
- Variable de módulo `servidor` (en memoria) para no leer el almacenamiento en cada petición.
- `cargarServidor()`: lee de `AsyncStorage` la última dirección usada.
- `guardarServidor(url)` (16-20): quita espacios y diagonales finales y, si falta, antepone `http://`. Así el usuario puede escribir `192.168.1.70:5150`.
- `servidorActual()`: lectura síncrona.

**`axiosInstance.ts`** — el cliente HTTP único de la app.
- Variables de módulo `token` y `alExpirar` (4-5): el token vive en memoria; `ponerToken` lo actualiza; `registrarAlExpirarSesion` recibe la función que cierra la sesión (la registra `AuthContext`).
  > **¿Por qué así y no importando `AuthContext`?** Para no crear un import circular (Auth usa axios, axios usaría Auth). Es *inversión de dependencias*: la capa de abajo expone un "gancho" y la de arriba lo llena.
- `axios.create({ timeout: 8000 })`: ninguna petición espera más de 8 s.
- Interceptor de petición (17-21): a cada petición le pone `baseURL = servidor + '/api'` (así cambiar el servidor en el login afecta todo) y `Authorization: Bearer <token>` si hay sesión.
- Interceptor de respuesta (24-27): si llega **401** y había token, llama `alExpirar()` → la sesión se cierra y la app vuelve al login. Después reenvía el error para que la pantalla también lo vea.

**`errores.ts`**
- `ApiResponse<T>`: el mismo tipo que el backend (`exito`, `mensaje`, `datos`, `errores`).
- `mensajeDeError(e)` (13-22): convierte **cualquier** error en texto para la pantalla, por prioridad: lista `errores` de validación → `mensaje` del backend → "no se pudo conectar con <servidor>… misma red WiFi" si no hubo respuesta → "el servidor respondió con error N" → mensaje de la excepción → genérico. Centralizar esto evita que cada pantalla invente su propio manejo.

### 5.5 `features/auth/`

**`types.ts`** — `Usuario`, `ModoSesion = 'api' | 'demo'`, `Sesion` (modo, usuario, token, expira), `LoginDto`, `RegistroDto extends LoginDto` (agrega nombre).

**`authReducer.ts`** — *reducer*: función pura `(estado, acción) → nuevo estado`.
- Estados: `checking` (al abrir, revisando), `authenticated`, `not-authenticated`.
- `SESION_RESTAURADA` y `SIGN_IN` → autenticado con la sesión; `SIN_SESION` y `SIGN_OUT` → no autenticado.
- `default: return state` para acciones desconocidas.
> **¿Por qué un reducer y no varios `useState`?** Porque `estado` y `sesion` cambian **juntos**; con un reducer nunca queda `authenticated` con `sesion = null`.

**`authService.ts`** — operaciones de sesión, sin React.
- Líneas 9-15: en **web** no existe `expo-secure-store`, así que se crea un adaptador con la misma forma sobre `AsyncStorage` (solo para pruebas en navegador). En Android/iOS se usa `SecureStore` real.
- `CLAVE_SESION = 'sesion_v1'`: el `_v1` permite cambiar el formato en el futuro sin leer datos viejos incompatibles.
- `guardar(s)` (28-31): pone el token en axios y guarda la sesión (JSON) **cifrada**.
- `signIn` (34-47): `POST /auth/login`, arma la `Sesion` con `modo: 'api'` y la guarda.
- `signUp` (50-57): `POST /auth/registro` y enseguida `signIn` con los mismos datos (el usuario no tiene que volver a escribirlos).
- `entrarDemo` (59-68): sesión `modo: 'demo'` sin token, usuario ficticio.
- `restaurarSesion` (71-82): carga el servidor guardado, lee la sesión, y si es de API y **ya venció** (`expira <= ahora`) la borra y regresa `null`; si sirve, pone el token en axios.
- `signOut`: quita el token de memoria y borra la sesión guardada.
- Detalle de estilo: los `import` de las líneas 16-17 quedaron después de la constante `SecureStore`; funciona igual (los imports se elevan), pero lo normal es tenerlos todos arriba.

**`AuthContext.tsx`**
- `useReducer(authReducer, estadoInicial)`.
- Efecto 1 (22-33): al montar, `restaurarSesion()`; la bandera `activo` evita hacer `dispatch` si el componente ya se desmontó (patrón de limpieza para promesas).
- Efecto 2 (36-42): registra en axios la función que se ejecuta con un 401: borra la sesión y despacha `SIGN_OUT`. Al desmontar la quita.
- `value` con `useMemo` (44-53): expone el estado y las acciones (`signIn`, `signUp`, `entrarDemo`, `logOut`). `useMemo` evita que todos los consumidores se vuelvan a dibujar si el estado no cambió.
- `useAuth()` (58-62): lanza un error claro si se usa fuera del provider.

### 5.6 `features/cuarto/` — cuarto y puntos guardados

**El problema de las coordenadas.** La API y la base de datos miden **desde la esquina superior izquierda** del cuarto (0..ancho). El robot y la app miden **desde la base** (la base es 0,0; puede haber valores negativos). `modelo.ts:56-57` define las conversiones:
```ts
aCoordenadasPared = (c, p) => ({ x: p.x + c.baseX, y: p.y + c.baseY });
aCoordenadasBase  = (c, p) => ({ x: p.x - c.baseX, y: p.y - c.baseY });
```
Cada vez que un punto **sale** hacia la API se convierte a pared; cada vez que **llega** se convierte a base. Así el resto de la app nunca piensa en la esquina.

**`cuartoApi.ts`**
- Tipos `PuntoGuardado` y `CuartoGuardado` (como los usa la app).
- `CuartoRepo` (20-28): **interfaz** con 7 operaciones. Hay dos implementaciones:
  - `cuartoApi` (46-81): habla con el backend. `obtenerCuarto` toma el primer cuarto del usuario y, si no tiene ninguno, **crea uno** con medidas estándar (el usuario nunca ve un estado vacío). `deDto/aDto` traducen nombres (`anchoM` ↔ `ancho`). `redondear` deja 2 decimales (la base guarda `numeric(5,2)`).
  - `cuartoLocal` (104-140): modo demo, en `AsyncStorage` con claves `demo_cuarto` y `demo_puntos`. `validar` (94-102) aplica **las mismas reglas que el backend** (nombre obligatorio, dentro del cuarto, nombre no repetido) para que el demo se comporte igual.
> Esto es el **patrón Repository** del lado del cliente: el contexto no sabe si guarda en la nube o en el teléfono.

**`CuartoContext.tsx`**
- Línea 37: `const repo = sesion?.modo === 'api' ? cuartoApi : cuartoLocal;` — el único lugar donde se decide.
- `CUARTO_VACIO` mientras carga.
- `conMensaje` (27-33): envuelve cada operación para que el error llegue como texto legible.
- `recargar` (43-56): lee cuarto y puntos; guarda el error si falla.
- Efecto (58-64): recarga al iniciar sesión y limpia al cerrarla.
- `guardarCuarto` valida con `cuartoValido` (1 a 20 m por lado, base adentro) antes de llamar al repo.
- `crearPunto/editarPunto/eliminarPunto` actualizan la lista local después de la respuesta (ordenada por nombre).

### 5.7 `features/robot/` — protocolo, simulador y conexión

**`modelo.ts`** — el **contrato** con el firmware (regla 6 de `ritual.md`).
- `Punto`, `distancia`.
- `Cuarto`, `CUARTO_ESTANDAR` (6×4 m, base a 0.5 m) y `CUARTO_CLASE` (2×2 m, base a 0.25 m), `LADO_MIN/MAX`.
- `limites(c)`: en coordenadas de base, el cuarto va de `-baseX` a `ancho - baseX`.
- `cuartoValido`, `dentroDelCuarto`, `ajustarAlCuarto` (recorta un punto a los límites).
- `EstadoRobot` (8 estados, iguales a los del firmware) y `ETIQUETA_ESTADO` (texto en español para la UI).
- `esFalla` (ERROR o PARO), `enMovimiento`.
- `StatusRobot` y `STATUS_INICIAL`.
- `EVENTOS` (códigos de alerta) y `describirEvento`.
- `Comando` (App → Robot): `calibrate`, `goto{x,y}`, `unload`, `stop`, `reset`. Es una *unión discriminada*: TypeScript sabe que solo `goto` lleva `x` e `y`.
- `MensajeRobot` (Robot → App): `status`, `evento`, `objeto`, `objetoQuitado`.
- **`leerMensaje(texto)`** (146-187): el traductor del protocolo.
  - `JSON.parse` en `try`; si no es JSON o no es un objeto → `null` (se ignora).
  - Si trae `state` es un estado: traduce `heading→rumbo`, `load→conCarga`, `calibrated→calibrado`, `target→destino`, `obstacle→obstaculo`. Un estado desconocido se toma como `ERROR` (lo más seguro). `num()` convierte cualquier valor raro en 0.
  - Si trae `event`: `error`, `object` (con tamaño por defecto 0.3 m) u `object_gone`.
  - El firmware habla en inglés corto (ahorra bytes en el ESP32); la app traduce a español en un solo lugar.

**`RobotService.ts`** — **interfaz** común: `conectar()`, `enviar(comando)`, `cerrar()` y opcional `reintentarYa()`. `OyentesRobot`: `alMensaje` y `alCambiarConexion`. El contexto trabaja con la interfaz y no le importa si el robot es real o simulado (patrón *Strategy*).

**`RobotSimulado.ts`** — el robot de mentiras, con el mismo comportamiento que el firmware.
- Opciones con valores por defecto (37-40): tick de 100 ms, 0.5 m/s, 2.5 rad/s de giro, sensor de 1.2 m, se detiene a 0.5 m de un objeto, espera 60 s el retiro y 30 s ante un obstáculo.
- `conectar()` avisa conexión, emite el estado y arranca un `setInterval` que llama `paso()`.
- `enviar(c)` (58-87) implementa la **misma máquina de estados** que el firmware: `calibrate` solo desde `ESPERANDO_CARGA` (pone origen 0,0 y carga); `goto` solo si está calibrado y con números válidos, ajusta el destino al cuarto y acepta cambiar de destino en cualquier momento; `unload` solo en `ENTREGANDO`; `stop` → `PARO`; `reset` solo desde una falla.
- Controles exclusivos de simulación: `colocarObjeto`, `quitarUltimoObjeto`, `perderUbicacion` (provoca `LOCALIZATION_LOST` y descalibra).
- `paso()` (109-131) es **público** para probarlo sin temporizador.
- `manejar(dt)` (133-162): gira hacia el destino a velocidad limitada; si el error de ángulo es mayor a 0.2 rad solo gira; si el camino está bloqueado pasa a `OBSTACULO`; si no, avanza.
- `caminoBloqueado()` (179-191): proyecta cada objeto sobre la dirección del robot (`frente` = producto punto, `lateral` = producto cruz) y revisa si está adelante, cerca y dentro del ancho del robot.
- `sensar()` (193-206): avisa objetos nuevos dentro del alcance y objetos que desaparecieron.
- `envolver(a)`: deja un ángulo entre -π y π.

**`RobotWebSocket.ts`** — el cliente del robot real.
- Constantes: 5 s sin mensajes = conexión perdida (`SILENCIO_MS`), reintentos de 1 s a 4 s.
- `conectar()` (30-37): intenta abrir; si falla **no lanza**, programa un reintento. "Nunca se rinde".
- `abrir()` (48-88): crea el `WebSocket`, pone un temporizador de 5 s para el primer contacto, y en `onopen` marca `arriba`, reinicia fallos, avisa conexión y arranca el **vigilante**. `onmessage` reinicia el vigilante y pasa el mensaje por `leerMensaje`. `onerror`/`onclose` después de abrir llaman `perdida()`.
- `reiniciarVigilante()` (90-93): si en 5 s no llega nada (el firmware manda estado cada 250 ms) se da por perdida. Detecta conexiones "zombis" que el sistema operativo no cerró.
- `perdida()` (95-105): protegida contra llamarse varias veces por la misma caída; avisa desconexión, genera la alerta `CONNECTION_LOST` y programa el reintento.
- `programarReintento()` (107-114): *backoff exponencial* `1 s × 2^fallos`, tope 4 s.
- `reintentarYa()` (40-46): lo llama el contexto cuando la app vuelve a primer plano.
- `enviar()` (117-119): si no hay conexión el comando **se descarta**; no se encola. Es intencional: un `goto` viejo que llegue tarde sería peligroso; además el firmware frena solo al perder la app.
- `cerrar()`: marca `cerrado` para que ningún reintento pendiente vuelva a abrir.

**`robotReducer.ts`** — estado del robot en la app.
- `RobotState`: `conectado`, `reconectando`, `simulado`, `status`, `objetos`, `alertas` (máximo 200), `sinLeer` (para la burbuja roja de la pestaña), `recorrido` (para dibujar el rastro).
- `INICIAR` reinicia todo **menos las alertas**; si es real empieza con `reconectando: true`.
- `CONEXION`: solo el real se marca como "reconectando" al caerse.
- `MENSAJE/status` (55-64): si no está calibrado o volvió a la base, el recorrido se vacía; si se movió al menos 3 cm desde el último punto, se agrega (máximo 600 puntos). Así el mapa no se llena de puntos repetidos.
- `MENSAJE/objeto`: agrega el objeto y una alerta informativa.

**`RobotContext.tsx`**
- `servicio = useRef<RobotService>` (37): la instancia del robot vive en una *ref* (cambiarla no provoca redibujos).
- Efecto (41-43): si cambian las medidas del cuarto, el simulador las recibe.
- Efecto (45): al desmontar, cierra la conexión.
- Efecto (48-53): `AppState` → al volver a `active` llama `reintentarYa()`.
- `oyentes` (55-58) con `useMemo`: traducen eventos del servicio en `dispatch`.
- `iniciar(nuevo, simulado)` (60-72): cierra el anterior, guarda el nuevo, despacha `INICIAR` y conecta; si falla, limpia y relanza el error para que la pantalla lo muestre.
- `conectarReal(ip)` guarda la IP en `AsyncStorage` (`robot_ip`) para sugerirla la próxima vez y crea `RobotWebSocket('ws://IP:81')`.
- `irA(p)` (90-95): **nunca manda un destino que no sea número** y lo redondea a centímetros.
- `colocarObjeto`, `quitarUltimoObjeto`, `perderUbicacion` solo funcionan si el servicio es `RobotSimulado` (`sim()`).

### 5.8 `features/entregas/` — historial y alertas

**`seguimiento.ts`** — lógica pura que decide **cuándo** crear y cerrar una entrega mirando los cambios de estado del robot.
- `detectarCambio(antes, ahora, hayActiva)` (27-40):
  - Si ahora va `EN_RUTA` con destino: es un viaje **nuevo** si antes no iba (`!yendo(antes)`) o si el destino cambió más de 2 cm → `crear`. Si es el mismo destino (por ejemplo, después de un obstáculo) → nada.
  - Si no hay entrega activa o el estado no cambió → nada.
  - `ENTREGANDO` → cerrar como `Entregada`; `ERROR` → `Fallida`; `PARO` → `Cancelada`.
- `puntoDelDestino`: si el destino coincide (±2 cm) con un punto guardado, se asocia.
- `formatoDuracion`: `"42 s"`, `"1 min 05 s"`, `"—"`.
- `ETIQUETA_ENTREGA`: textos en español.
> **¿Por qué la app y no el robot crea las entregas?** El robot no sabe de usuarios ni cuartos. La app sabe quién lo mandó y a qué punto guardado. El robot solo cambia de estado; la app *observa* esos cambios.

**`entregasApi.ts`** — interfaz `EntregasRepo` (10 operaciones) y dos implementaciones, igual que en cuarto:
- `entregasApi` (84-131): convierte destinos y objetos entre coordenadas de base y de pared; `crear` manda `cuartoId`, `puntoId` y destino; `cerrar` hace `PATCH /entregas/{id}/estado`.
- `entregasLocal` (161-236): en `AsyncStorage` con las mismas reglas: al crear cancela la abierta, un estado final no cambia a otro, calcula duraciones.

**`EntregasContext.tsx`** — conecta el robot con el historial.
- Usa `useAuth`, `useCuarto` y `useRobot`.
- `repo` según el modo de sesión.
- Refs (53-60): valores que se leen dentro de tareas asíncronas sin recrear los efectos: entrega activa, estado anterior, última alerta procesada, objetos ya vistos, alertas ya guardadas, la **cola** y el contexto actual (`ctx.current` se actualiza en cada render).
- **`encolar(tarea)`** (63-65): encadena cada tarea a la promesa anterior (`cola = cola.then(tarea)`). Garantiza que "cerrar la entrega" nunca llegue a la API antes que "crearla", aunque el robot cambie de estado muy rápido. Los errores se guardan en `errorRegistro` y no rompen la cadena.
- Efecto 1 (73-99): en cada cambio de estado llama `detectarCambio` y encola crear o cerrar.
- Efecto (102-110): si el usuario se desconecta del robot (y no está reconectando) con una entrega abierta, se cierra como `Cancelada`.
- Efecto 2 (113-124): registra en la entrega activa cada objeto nuevo.
- Efecto 3 (127-150): toma las alertas nuevas (hasta la última procesada), descarta las de "objeto detectado" (ya se registran como objetos) y guarda las fallas en la entrega activa. Sin entrega activa se quedan solo en el teléfono.
- `alertas` (168-180): une las guardadas en la API con las locales que todavía no se guardaron, ordenadas por fecha. Cada una con `clave` única para la lista.
- `atender`: si es local, la marca en memoria; si es de la API, hace la petición.

### 5.9 `features/analisis/`

- `analisisApi.ts`: tipos `Metricas`, `ResultadoIA`, `AnalisisIA` (espejo de los DTOs del backend) y el objeto `analisisApi` con `metricas`, `generar` (tiempo máximo de **120 s** porque la IA tarda), `ultimo`, `crearDemo`, `borrarDemo`. `pedir()` convierte los errores con `mensajeDeError`.
- `formato.ts`: `porcentaje(0.85) → "85 %"` y `horaPico` (la hora con más entregas; en empate gana la primera).

### 5.10 Pantallas (`src/app/`)

**`(auth)/_layout.tsx`** — `Stack` sin encabezado.

**`(auth)/login.tsx`**
- Estado local del formulario: email, password, servidor, errores por campo, error general, cargando.
- Al montar carga la dirección guardada del servidor.
- `entrar()` (28-43): valida en el cliente (correo con expresión regular, contraseña no vacía) **antes** de llamar; guarda el servidor; `signIn`. Si falla muestra el mensaje y apaga el "cargando". Si funciona no hace nada más: el cambio de sesión hace que `Stack.Protected` lleve a las pestañas.
- UI: `HeroMarca` (cabecera amarilla con el ratón), `Aviso` de error, dos `CampoTexto`, un desplegable "Servidor: …" que muestra el campo de la dirección solo si se toca (la mayoría de los usuarios no lo necesita), botón primario "Entrar", enlace a registro, separador y botón de contorno "Probar sin servidor (modo demo)" con una nota explicando qué implica.
- `KeyboardAvoidingView` + `ScrollView` con `keyboardShouldPersistTaps="handled"`: el teclado no tapa el formulario y tocar un botón con el teclado abierto sí funciona.

**`(auth)/registro.tsx`** — mismas reglas que el `RegistroDto` del backend (nombre ≥ 2, correo válido, contraseña ≥ 8, confirmar igual). Muestra a qué servidor se va a registrar. Avisa que la cuenta nueva es Operador. (Sus estilos `titulo` y `subtitulo` quedaron sin uso tras el rediseño.)

**`(tabs)/_layout.tsx`** — barra inferior con 5 pestañas: **Mapa, Robot, Alertas, Historial, Perfil**.
- `icono(activo, inactivo)` (11-15): icono relleno sobre una píldora amarilla cuando está activa; contorno cuando no.
- `headerRight: <BotonParo />` en todas las pestañas.
- La pestaña Alertas muestra una burbuja con `sinLeer` y al enfocarse marca las alertas como leídas.
- Historial tiene `headerShown: false` porque tiene su propio `Stack` interno.
- Barra con esquinas superiores redondeadas y sombra.

**`(tabs)/mapa.tsx`** — pantalla principal.
- `BandaReconexion` arriba (solo aparece si se perdió el robot).
- `EstadoRapido`: tarjeta que dice qué pasa con el robot y qué sigue; tocarla lleva a la pestaña Robot.
- `MapaCuarto` con el robot (solo si está conectado), objetos, puntos, recorrido y el punto seleccionado. En simulación, mantener presionado pone un objeto.
- Tarjeta de destino: etiqueta "PASO 1" o "DESTINO", coordenadas y distancia al robot.
- Botón "Llevar aquí" (o "Reanudar" si está en PARO/ERROR), deshabilitado si no está conectado y calibrado; debajo dice **por qué** está deshabilitado (`motivo`, 28-32).
- "Guardar lugar" si el punto seleccionado aún no está guardado (abre `GuardarLugar` en línea).
- Lista "Mis lugares" (`ListaLugares`): tocar uno lo selecciona.

**`(tabs)/robot.tsx`**
- Tarjeta de conexión: indicador (girando si busca, palomita si está conectado), campo de IP con la última usada, botón "Conectar al robot", botón "Modo simulación", o "Desconectar".
- Si está conectado: tarjeta "Preparar el robot" con los 3 pasos de calibración y el botón "Ya puse la carga: Calibrar"; tarjeta oscura de **estado** (con huecos de queso animados) con estado, posición y distancia al destino; objetos detectados y aviso de obstáculo; "Ya retiré la carga" solo en `ENTREGANDO`; "Reiniciar" solo en falla; controles de simulación solo en modo simulado.
- Patrón: **solo se muestra el botón que tiene sentido en el estado actual** (divulgación progresiva).
- Los estilos `barra` y `relleno` (líneas 152-153) son restos de la barra de batería que se quitó.

**`(tabs)/alertas.tsx`** — `FlatList` con *pull to refresh*, recarga al enfocar (`useFocusEffect`), interruptor "Ver también las atendidas", "Atender todas", estado vacío con el ratón, cada fila con icono y color por tipo (`apariencia`), hora, enlace a la entrega y botón "Atender". Las alertas locales dicen "fuera de una entrega, solo en este teléfono".

**`(tabs)/historial/_layout.tsx`** — `Stack` con tres pantallas: lista, detalle `[id]` y análisis.

**`(tabs)/historial/index.tsx`** — tarjeta oscura que lleva a "Análisis con IA", resumen con 4 cifras, filtros en píldoras horizontales (Todas, Entregada, En ruta, Cancelada, Fallida), lista con destino, fecha, duración, objetos/alertas y `ChipEstado`. Recarga al enfocar y cuando cambia la entrega activa.

**`(tabs)/historial/[id].tsx`** — ruta dinámica: `useLocalSearchParams` lee el id. Tarjeta con los datos (destino, salida, fin, duración), mini mapa con el destino y los objetos, lista de objetos y de alertas.

**`(tabs)/historial/analisis.tsx`**
- Solo funciona en modo API; en demo muestra un aviso explicando por qué.
- Filtros 7/30/90 días y botón "Demo" (crea o borra datos de demostración, con confirmación).
- Cifras: entregas, éxito, tiempo típico (mediana), hora pico.
- Gráfica de barras **hecha con `View`** (sin librería): altura proporcional y la parte roja es la proporción fallida.
- Destinos con tasa de éxito en rojo si es menor a 80 %.
- Telemetría en lenguaje natural.
- Tarjeta de IA: reporte (`ReporteIA`: titular, resumen, hallazgos con icono por tipo, recomendaciones con prioridad de color, calidad de los datos, fecha y modelo), botón deshabilitado con menos de 3 entregas, mensaje "Pensando… puede tardar hasta un minuto" y el **error de la IA junto a su botón** (no arriba, donde quedaría fuera de la vista; fue un ajuste de la revisión final).

**`(tabs)/perfil.tsx`** — tarjeta del usuario (nombre, correo, rol o "Modo demo"), servidor actual, formulario de medidas del cuarto con atajos "Clase: 2 × 2 m" y "Grande: 6 × 4 m"; acepta coma decimal (`aNumero` reemplaza `,` por `.`); "Cerrar sesión" desconecta el robot antes.

### 5.11 Componentes compartidos (`src/shared/components/`)

| Archivo | Exporta | Uso |
|---|---|---|
| `Ui.tsx` | `BotonAccion` (variantes primario, oscuro, contorno, peligro, texto; con icono, deshabilitado y cargando), `CampoTexto` (etiqueta, borde amarillo al enfocar, rojo con error, texto de ayuda), `Tarjeta`, `Seccion` (sin uso actual), `Aviso` (error o info) | Todas las pantallas. |
| `BarraRobot.tsx` | `BotonParo` (rojo, solo si hay robot, con `accessibilityLabel`), `BandaReconexion` | Encabezados, Mapa, Robot. |
| `EstadoRapido.tsx` | Tarjeta de estado con "lo que sigue" | Mapa. |
| `MapaCuarto.tsx` | Mapa SVG interactivo | Mapa y detalle de entrega. |
| `LugaresGuardados.tsx` | `GuardarLugar`, `ListaLugares`, `mismoLugar` | Mapa. |
| `ChipEstado.tsx` | Etiqueta de color por estado de entrega | Historial y detalle. |
| `HeroMarca.tsx` | Cabecera de marca con el ratón | Login y registro. |
| `HuecosQueso.tsx` | Círculos decorativos animados | Hero, tarjetas oscuras. |
| `LogoQueso.tsx` | Cuña de queso SVG | Lista de lugares. |
| `Raton.tsx` | `RatonCara`, `RatonArriba` (el robot en el mapa), `QuesoMarca` | Marca, mapa, estados vacíos. |

`Ui.tsx` en detalle:
- `FONDO` y `TEXTO` (20-33): un estilo por variante, en tablas, en lugar de `if` en el JSX.
- `BotonAccion` (36-61): `minHeight: 56` (blanco táctil grande), `accessibilityRole="button"`, al presionar se encoge a 97 % (retroalimentación táctil), si `cargando` muestra un indicador en vez del texto y se deshabilita (evita doble envío), si está deshabilitado se ve "apagado".
- `CampoTexto` (69-89): recibe todas las props de `TextInput` (`...props`), agrega etiqueta visible arriba (no solo placeholder, que desaparece al escribir), cambia el borde al enfocar y muestra error **o** ayuda debajo.
- `Aviso` (105-114): rojo con icono de alerta, o crema con icono de información.

`MapaCuarto.tsx` en detalle:
- Mide el ancho disponible con `onLayout` y calcula el alto según la proporción del cuarto, sin pasar de `altoMax`.
- `escala` = píxeles por metro; `px(x)` y `py(y)` convierten metros (desde la base) a píxeles (desde la esquina).
- `aMetros(e)` (39-45): convierte un toque en metros; en Android/iOS usa `locationX/Y` y en web `offsetX/Y`; el resultado se ajusta al cuarto.
- Dibuja en capas (de atrás hacia adelante): piso, cuadrícula de 1 m, la base como "madriguera", puntos guardados como quesos con nombre, objetos como rectángulos naranjas, recorrido como línea semitransparente, línea punteada robot→destino y marcador del destino, marcador del punto seleccionado, y el robot como ratón visto desde arriba, rotado según su rumbo y con un queso encima si lleva carga.
- El `Svg` tiene `pointerEvents="none"` y el toque lo recibe el `Pressable` que lo envuelve.

`LugaresGuardados.tsx`: `mismoLugar` (±0.5 cm); `GuardarLugar` pide el nombre en línea (sin abrir otra pantalla); `ListaLugares` permite elegir, renombrar, **mover al punto seleccionado** y borrar con confirmación (`Alert.alert` en el teléfono, `window.confirm` en web); estado vacío con el ratón y una frase que explica cómo guardar el primero.

`HuecosQueso.tsx`: cada hueco es un `Animated.View` que sube y crece en bucle con `useNativeDriver: true` (la animación corre en el hilo nativo y no traba la interfaz). **Respeta "reducir movimiento"** del sistema (`AccessibilityInfo.isReduceMotionEnabled`): si está activo, no anima. `pointerEvents="none"` para que no estorbe a los toques.

### 5.12 Sistema de diseño (`src/constants/Theme.ts`)

- `Colores`: paleta "queso y ratón". Primario amarillo queso `#FFC21A` con texto marrón encima (`sobrePrimario`) para buen contraste; `primarioOscuro` para texto "amarillo" legible sobre fondo claro; fondo crema; colores semánticos (`peligro`, `exito`, `aviso`, `info` y sus versiones suaves); colores del mapa.
- `Radios`: campo 16, tarjeta 24, botón y chip 999 (píldora).
- `Sombra.suave` y `Sombra.media`: sombra cálida (marrón) en lugar de bordes. `elevation` es la sombra en Android.
- `COLOR_ESTADO`: color por estado del robot (verde listo, azul en movimiento, ámbar obstáculo, rojo error/paro).
- `ENCABEZADO`: estilo común de los encabezados (amarillo, título grande a la izquierda, sin línea).
- Nota: la línea 11 tiene un comentario mal pegado (`// marrón oscuro (corteza):             // superficies oscuras…`); no afecta al código.

### 5.13 Pruebas de la app (`app/pruebas/`)

- `register.mjs` + `hooks.mjs`: un *loader* de Node que resuelve `@/…` a `src/…` y agrega la extensión `.ts` a los imports que no la tienen. Node 24 ejecuta TypeScript quitando los tipos, así que **no hace falta compilar**.
- `robot.test.mjs`: protocolo (`leerMensaje`), conversiones de coordenadas, validación del cuarto, simulador (no se mueve sin calibrar, flujo completo, obstáculo y reanudación, obstáculo prolongado → ERROR, PARO, cambiar destino, destinos inválidos, límites), reducer (recorrido, alertas sin leer, reconexión) y `RobotWebSocket` con un **WebSocket falso** que falla los primeros intentos.
- `entregas.test.mjs`: `detectarCambio` en todos los casos, `puntoDelDestino`, `formatoDuracion` y un recorrido completo con el simulador que debe producir exactamente `['crear', 'Entregada']`.
- `analisis.test.mjs`: `porcentaje` y `horaPico`.

### 5.14 Integración continua (`.github/workflows/apk.yml`)

Se ejecuta en cada push a `main` que toque `app/**` o el propio workflow, y a mano (`workflow_dispatch`).
1. `actions/checkout`, Node 24 con caché de npm, Java 17 (Temurin) para Gradle.
2. `npm ci` (instala exactamente lo del `package-lock.json`).
3. `npx tsc --noEmit` y `npm test`: **si fallan los tipos o las pruebas, no se publica APK.**
4. `npx expo prebuild --platform android --no-install`: genera la carpeta `android/` (que no se sube al repo).
5. `./gradlew assembleRelease` y copia el APK como `PequenoQueso.apk`.
6. `softprops/action-gh-release`: crea el release `app-v1.0.<número de ejecución>` con instrucciones de instalación.

`permissions: contents: write` es lo mínimo necesario para crear el release. El backend **no** se prueba en CI todavía (pendiente en `TODO.md`).

---

## 6. Firmware del robot mini (ESP32)

### 6.1 Archivos

| Archivo | Qué es |
|---|---|
| `robot_mini.ino` | Programa completo: pines, ajustes, máquina de estados, motores, odometría, sonar, WebSocket, página de control manual, pruebas por Monitor Serie. |
| `conexion_api.h` | Envío de telemetría y eventos a la API en una tarea de FreeRTOS en el núcleo 0. |
| `credenciales.ejemplo.h` | Plantilla: red WiFi de la casa, IP fija, `URL_API`, `CLAVE_API`. Se copia como `credenciales.h`. |
| `.gitignore` | Ignora `credenciales.h` y `build/`. |

Placa DOIT ESP32 DEVKIT V1, core ESP32 **1.0.6**, WebSockets **2.3.6**, ArduinoJson **6.21.5** (versiones fijadas porque otras no compilan juntas; ver `ritual.md`).

### 6.2 `robot_mini.ino` por secciones

**Encabezado (1-14).** Resume qué es, versiones, cómo usar el control manual y las pruebas, y el sistema de coordenadas: metros desde la base, +x derecha, +y abajo, rumbo en radianes, al calibrar mira a +x.

**Includes (16-20).** `WiFi.h` (red), `WebSocketsServer.h` (servidor ws en el puerto 81), `ArduinoJson.h` (armar/leer JSON), `WebServer.h` (página web en el 80), `rom/rtc.h` (leer por qué se reinició el chip).

**Pines (23-28).** Motor izquierdo PWMA 25 / AIN1 26 / AIN2 27; derecho PWMB 13 / BIN1 32 / BIN2 33; sensores de rueda F249 en 18 y 16; sonar TRIG 23, ECHO 36; A0 de los F249 en 34 y 39 (solo para la prueba `a`); canales PWM 0 y 1. Deben coincidir con `docs/robot_mini_2x2.md` (regla 7).

**Ajustes medidos (30-54).**
- `INVERTIR_IZQ/DER = true`: si una rueda gira al revés se corrige en software en vez de voltear cables.
- `V_MAX_RUEDA = 0.55` m/s a PWM 255: base de la odometría por tiempo; se calibra con la prueba `f`.
- `PWM_ZONA_MUERTA`: PWM mínimo para que la rueda se mueva.
- `FACTOR_IZQ/DER`: compensa motores desiguales.
- `AJUSTE_GIRO`: compensa que las llantas patinan al girar; se calibra con `g`.
- `USAR_SENSORES = false`: los F249 no funcionan y el ruido de los motores generaba pulsos falsos; con `false` la posición **siempre** se calcula por tiempo.
- `USAR_API = false`: el envío a la API está apagado por defecto (regla 9: cambios con riesgo detrás de una constante apagada).
- `INTERVALO_API_MS = 1000`, `VERSION_FIRMWARE = "mini-1.1"`.

**Red (57-75).** `RED`/`CLAVE`: punto de acceso propio del robot (la clave está en el código, ver §9.4). `#if __has_include("credenciales.h")` incluye los secretos si el archivo existe; si no, deja la red de casa vacía. `#ifndef URL_API` da valores vacíos si `credenciales.h` es de una versión vieja. Así **el proyecto compila aunque nadie tenga los secretos**.

**Geometría y control (77-99).** Diámetro de llanta 6.5 cm, 20 ranuras por vuelta, 13 cm entre llantas, metros por pulso, antirrebote de 8 ms. Velocidades PWM de avance (170) y giro (150 / 110 cerca del ángulo), tiempo máximo de giro (6 s), ganancia de corrección (120 PWM por radian), llegada (5 cm), tolerancias de giro con **histéresis** (empieza a girar si se desvía más de 0.35 rad; deja de girar al quedar a menos de 0.08 rad), "se pasó de largo" (10 cm), 2 lecturas seguidas del sonar para confirmar obstáculo, paro a 15 cm, esperas de 30 s (obstáculo) y 60 s (retiro). Límite de seguridad del destino ±20 m.

**Estado global (102-116).** `enum Estado` con los 8 estados (`ERROR_` lleva guion bajo porque `ERROR` ya existe en las bibliotecas) y `NOMBRE_ESTADO` con el texto que viaja por el protocolo. Posición `x, y, rumbo`, banderas, destino, `girando` (histéresis), `menorDistancia` (detectar si se pasó), tiempos. `WebSocketsServer ws(81)` y contador de `clientes`.

**Sensores de rueda (122-137).** Interrupciones `IRAM_ATTR` (código que vive en RAM rápida porque se ejecuta en cada pulso) con antirrebote. `volatile` porque las modifica una interrupción. `sentidoIzq/Der` porque el F249 cuenta pulsos pero no sabe hacia dónde gira la rueda.

**Motores (140-176).**
- `motor(canal, in1, in2, vel)`: la dirección con los pines IN1/IN2 del TB6612 y la velocidad con PWM (`ledcWrite`).
- **Arranque suave** (`RAMPA = 35` por ciclo de 50 ms, `acercar`): el PWM sube poco a poco; un arranque brusco baja el voltaje y reiniciaba el ESP32 (*brownout*). Al cambiar de sentido pasa primero por 0.
- `ruedas(izq, der)` fija el **objetivo**; `aplicarMotores()` acerca la velocidad real al objetivo y aplica la inversión.
- `parar()` es la excepción: frena **de inmediato**, sin rampa (seguridad).

**Utilidades (179-191).** `envolver` (ángulo entre -π y π) y `distanciaCm()`: pulso de 10 µs en TRIG, mide cuánto tarda el eco (`pulseIn` con tope de 25 ms ≈ 4 m) y divide entre 58 (µs por cm ida y vuelta). `-1` si no hubo eco.

**Mensajes a la app (194-234).** `enviarStatus()` arma `{"state","x","y","heading","load","calibrated","target","obstacle"}` y lo manda a **todos** los clientes (`broadcastTXT`); si `USAR_API`, copia también la "foto" para la tarea de la API. `enviarError(codigo)` manda `{"event":"error","code":…}`, lo encola para la API y lo imprime. `cambiar(nuevo)` registra el cambio y su hora y siempre manda el estado.

**Comandos (248-290).** `alComando(texto)`: deserializa el JSON (si es inválido, lo ignora) y aplica la **misma máquina de estados que `RobotSimulado.ts`**:
- `calibrate` solo en `ESPERANDO_CARGA`: origen 0,0, con carga, calibrado → `LISTO`.
- `goto` solo si está calibrado y `x`, `y` son números: recorta el destino a ±20 m, si estaba en la base asume la carga, reinicia la histéresis → `EN_RUTA`. Funciona en cualquier estado (cambiar de destino en camino, reanudar tras PARO).
- `unload` en `ENTREGANDO` → regresar.
- `stop`: frena y → `PARO`.
- `reset` solo en falla → `LISTO` (si sigue calibrado) o `ESPERANDO_CARGA`.

**Eventos del WebSocket (292-320).** Al conectarse una app manda el estado de inmediato. Al desconectarse la **última** app mientras se mueve: **frena y pasa a PARO** (regla de seguridad 8). Los textos se copian a un búfer de 192 bytes con terminador para no desbordar.

**Odometría (324-368).** `velocidadRueda(pwm)` convierte PWM en m/s con zona muerta. `actualizarPosicion()`: lee los pulsos con interrupciones apagadas (lectura atómica), calcula `dt` con tope de 0.5 s (si el programa se trabó, no inventa avance), calcula el avance de cada rueda (por pulsos si los sensores funcionan; si no, por tiempo × velocidad × factor), y aplica el modelo de **robot diferencial**: avance = promedio de las ruedas, giro = diferencia / ancho entre ejes, integrando con el rumbo a mitad del paso (más preciso que usar el rumbo inicial).

**Manejo (371-440).** `llegar()`: en `EN_RUTA` con carga → `ENTREGANDO`, sin carga → `LISTO`; en `REGRESANDO` pone x = y = 0 (al volver a la base se borra el error acumulado) → `ESPERANDO_CARGA`. `manejar()`:
1. Llegó si está a ≤ 5 cm **o** si se pasó (estuvo a menos de 25 cm y ya se alejó 10 cm de su mejor distancia). Sin esto, con odometría imprecisa podía dar vueltas alrededor del destino.
2. Histéresis de giro (402-408): evita que "tiemble" entre girar y avanzar.
3. Si lleva más de 6 s girando sin orientarse → `LOCALIZATION_LOST`, descalibra, `ERROR`.
4. Gira en su lugar (más lento cerca del ángulo).
5. Si el sonar confirmó obstáculo → `OBSTACULO`.
6. Avanza con corrección proporcional del rumbo (`c = 120 × error`) y frena al acercarse (por debajo de 30 cm baja la velocidad, sin bajar de 60 %).

**Control manual web (443-527).** `WebServer` en el puerto 80. `PAGINA` es HTML guardado en flash (`PROGMEM`), con tema claro/oscuro automático, cruceta de botones y deslizador de velocidad. Mientras se mantiene un botón, el teléfono manda `/m?i=..&d=..` cada 150 ms; **si no llega nada en 400 ms el robot se detiene solo** (`manualActivo`). No se puede usar mientras va en ruta. Hacia adelante frena ante un obstáculo a menos de 15 cm.

**`motivoReinicio()` (529-537).** Traduce el código de reinicio del chip (encendido, *brownout*, software, *watchdog*) para diagnosticar fallas de alimentación.

**`setup()` (540-592).** Configura pines y PWM (1 kHz, 8 bits), frena, configura los sensores con *pull-down* (sin sensor no captan ruido) y sus interrupciones. Levanta el punto de acceso `RobotCarga` en el canal 11 y, si hay red de casa, se conecta con IP fija; si no la encuentra en 15 s, **deja de buscarla** (buscar interrumpe la red del robot). `WiFi.setSleep(false)` reduce la latencia. Inicia el WebSocket con *heartbeat* (ping cada 4 s; si fallan 2 respuestas se da por desconectado → frena en ~8 s aunque el teléfono se vaya sin cerrar). Inicia la página web y la tarea de la API. Imprime el motivo del arranque y cómo conectarse.

**`loop()` (596-745)** — ciclo cooperativo, sin `delay`, con temporizadores por `millis()`:
| Cada | Qué |
|---|---|
| siempre | `ws.loop()` y `web.handleClient()` (atender red). |
| 100 ms | Sonar; cuenta lecturas seguidas "cerca" (filtro contra ecos falsos). |
| 50 ms (20 Hz) | Odometría + máquina de estados (`manejar`, esperas de obstáculo y retiro, control manual o frenar) + `aplicarMotores()`. |
| cuando hay datos | Pruebas por Monitor Serie: `i`/`d` (una rueda 1.5 s y cuenta pulsos), `f` (avanza 3 s e imprime la fórmula para corregir `V_MAX_RUEDA`), `g` (gira 3 s e imprime la fórmula para `AJUSTE_GIRO`), `a` (lee A0 de los F249), `s` (señal de los sensores con *pull-up* y *pull-down* para detectar cables sueltos). Solo con el robot detenido. |
| 300 ms en movimiento | Línea de diagnóstico con posición, rumbo, destino, pulsos y distancia. |
| 250 ms | `enviarStatus()` (la app considera perdida la conexión a los 5 s sin mensajes). |

### 6.3 `conexion_api.h`

- `FotoRobot` + `tomarFoto()`: `loop()` (núcleo 1) copia el estado en una estructura protegida por un **candado** (`portMUX`, sección crítica) y la tarea (núcleo 0) la lee. Así nunca lee un estado a medio escribir.
- `colaEventos` (cola de FreeRTOS de 8 × 40 bytes) + `avisarEventoApi()`: los eventos se encolan sin esperar (si está llena, se pierden; el robot no se frena por eso).
- `hayRed()`: conectado a la casa o con alguien conectado al punto de acceso.
- `publicar()`: POST con `X-Robot-Key` y **800 ms** de tiempo máximo.
- `tareaApi()`: cada segundo manda la telemetría; imprime solo cuando cambia de conectada a no conectada (o cada 30 fallas); si la API respondió bien, vacía la cola de eventos; si lleva más de 5 fallas seguidas espera 5 s entre intentos (no satura la red).
- `iniciarApi()`: solo si `USAR_API` y hay URL y clave; crea la tarea en el **núcleo 0 con prioridad baja** y 6 KB de pila. El control de motores (núcleo 1) nunca espera a la red.

### 6.4 Sketches de prueba

- `firmware/prueba_mini/prueba_mini.ino`: menú por Monitor Serie para el robot mini (`u` ultrasónico, `b` voltaje de pilas, `l` LED, `m` motores con las ruedas al aire, `r` sensores, `w` WiFi). No compila en el core 1.0.6 (usa `analogWrite`), según `ritual.md`.
- `firmware/prueba_conexiones/prueba_conexiones.ino`: lo mismo para el robot grande (IMU MPU6050 por I2C, 3 ultrasónicos, encoders, paro de emergencia, buzzer).
- Ninguno es el firmware del robot: sirven para revisar el cableado pieza por pieza.

---

## 7. Contratos entre las partes

Un **contrato** es un formato que dos programas deben respetar igual. Si uno cambia y el otro no, se rompe en ejecución (el compilador no lo detecta). Por eso la regla 6 de `ritual.md`: se cambian juntos.

### 7.1 App ↔ Robot (WebSocket, puerto 81)

| Dirección | Mensaje | Dónde está en el código |
|---|---|---|
| App → Robot | `{"cmd":"calibrate"}`, `{"cmd":"goto","x":1.2,"y":0.4}`, `{"cmd":"unload"}`, `{"cmd":"stop"}`, `{"cmd":"reset"}` | App: `modelo.ts:129-134` (tipo `Comando`), `RobotContext.tsx:89-98`. Firmware: `alComando`, `robot_mini.ino:248-290`. |
| Robot → App (cada 250 ms) | `{"state":"EN_RUTA","x":..,"y":..,"heading":..,"load":true,"calibrated":true,"target":{"x":..,"y":..}\|null,"obstacle":false}` | Firmware: `enviarStatus`, `robot_mini.ino:194-214`. App: `leerMensaje`, `modelo.ts:155-170`. |
| Robot → App (eventos) | `{"event":"error","code":"OBSTACLE_TIMEOUT"}`, `{"event":"object",…}`, `{"event":"object_gone","id":3}` | Firmware: `enviarError`. App: `modelo.ts:171-186`. |
| Especificación | | `docs/especificaciones.md` §4.2 y §4.3. |

### 7.2 Robot → API (HTTP)

| Ruta | Cuerpo | Código |
|---|---|---|
| `POST /api/dispositivo/telemetria` + `X-Robot-Key` | `{"estado","x","y","rumbo","distanciaCm"?,"conCarga","obstaculo","version"}` | Firmware `conexion_api.h:67-78` · DTO `TelemetriaEntradaDto` · Python `robot_virtual.py:50-52` · §4.6 |
| `POST /api/dispositivo/eventos` + `X-Robot-Key` | `{"codigo":"OBSTACLE_TIMEOUT"}` | `conexion_api.h:87-91` · `EventoRobotDto` |

### 7.3 App ↔ API (REST + JWT)

- Toda respuesta: `ApiResponse<T>` = `{ exito, mensaje, datos, errores }` (`Dtos.cs:6` ↔ `errores.ts:5`).
- JSON en *camelCase* (ASP.NET convierte `DestinoX` → `destinoX` automáticamente).
- Tipos espejo en la app: `CuartoDto`/`PuntoDto` (`cuartoApi.ts:31-32`), `EntregaDto`/`ObjetoDto` (`entregasApi.ts:69-74`), `Metricas`/`ResultadoIA` (`analisisApi.ts`).

### 7.4 API → App / tablero (SignalR `/hubs/robots`)

- Cliente → servidor: `Seguir(robotId)`, `DejarDeSeguir(robotId)`.
- Servidor → cliente: `telemetria` (`TelemetriaDto`) y `alerta` (`AlertaDto` o `{robotId, codigo, entregaId: null, fecha}`).
- Hoy solo lo usa el tablero de la feria; la app recibe el estado directo del robot por WebSocket.

### 7.5 Coordenadas

| Quién | Origen | Rango |
|---|---|---|
| Firmware, simulador, app (en memoria y en pantalla) | **La base** (0,0) | Puede ser negativo (`-baseX … ancho-baseX`) |
| API, base de datos, tablero | **Esquina superior izquierda** | `0 … ancho` |
| Telemetría (`Telemetrias.X/Y`) | **La base** (la manda el robot tal cual) | El tablero le suma `baseX/baseY` para dibujarla (`index.html:316`) |

Conversión: `aCoordenadasPared` / `aCoordenadasBase` en `modelo.ts:56-57`. Se aplica en `cuartoApi.ts` y `entregasApi.ts` al entrar y salir.

---

## 8. Flujos de punta a punta

### 8.1 Abrir la app
1. `_layout.tsx` mantiene el splash; `AuthProvider` llama `restaurarSesion()`.
2. Se lee la dirección del servidor (`AsyncStorage`) y la sesión (`SecureStore`, cifrada).
3. Si hay sesión de API vencida → se borra → `SIN_SESION` → login. Si sirve → `ponerToken` → `SESION_RESTAURADA`.
4. `Stack.Protected` muestra `(tabs)` o `(auth)`; `index.tsx` redirige; se oculta el splash.
5. `CuartoProvider` ve la sesión y carga el cuarto y los puntos (de la API o del teléfono). En la API, si el usuario no tiene cuarto se crea uno.
6. `EntregasProvider` carga las alertas guardadas.

### 8.2 Iniciar sesión
`login.tsx` valida → `guardarServidor` → `useAuth().signIn` → `authService.signIn` → `POST /api/auth/login` → `AuthController.Login` → `AuthService.LoginAsync` → `UsuarioRepository.ObtenerPorEmailAsync` → `BCrypt.Verify` → `TokenService.GenerarToken` → respuesta `{ tokenAcceso, expira, usuario }` → `SecureStore` → `dispatch SIGN_IN` → pestañas.

### 8.3 Mandar el robot a un punto
```
Usuario toca el mapa ──► MapaCuarto.aMetros ──► mapa.tsx setSeleccionado
Usuario pulsa "Llevar aquí" ──► useRobot().irA(p) ──► RobotWebSocket.enviar({cmd:'goto',x,y})
                                                          │ WebSocket
                                                          ▼
ESP32 alComando ──► valida, recorta, girando=true ──► cambiar(EN_RUTA) ──► enviarStatus()
                                                          │ WebSocket
                                                          ▼
RobotWebSocket.onmessage ──► leerMensaje ──► dispatch MENSAJE ──► robotReducer (status, recorrido)
                                                          │
                     EntregasContext (efecto 1) ──► detectarCambio(antes, ahora) = {crear}
                                                          │ encolar
                                                          ▼
                 entregasApi.crear ──► POST /api/entregas ──► EntregaService.CrearAsync
                     (cancela la anterior abierta, crea EnRuta) ──► activa = id
...el robot avanza; cada 250 ms llega un status; el mapa dibuja robot y recorrido...
ESP32 llega ──► cambiar(ENTREGANDO) ──► app detectarCambio = {cerrar, Entregada}
                 ──► PATCH /api/entregas/{id}/estado ──► FechaFin ──► activa = null
Usuario pulsa "Ya retiré la carga" ──► {cmd:'unload'} ──► REGRESANDO ──► ESPERANDO_CARGA (x=y=0)
```

### 8.4 PARO de emergencia
`BotonParo` (en el encabezado de todas las pestañas) → `{cmd:'stop'}` → el firmware frena **sin rampa** → `PARO` → la app cierra la entrega como `Cancelada`. Para continuar basta con elegir otro punto ("Reanudar") o pulsar "Reiniciar".

### 8.5 Se pierde la conexión
- **En el robot:** si la última app se desconecta (o el *heartbeat* falla en ~8 s) mientras se mueve → frena → `PARO`.
- **En la app:** 5 s sin mensajes → `perdida()` → alerta `CONNECTION_LOST`, banda roja "Buscando al robot…", reintento cada 1-4 s y de inmediato al volver la app a primer plano. Al reconectar, el robot manda su estado y la app sigue.
- Si el usuario pulsa "Desconectar" con una entrega abierta → se cierra como `Cancelada`.

### 8.6 Robot conectado a la API y tablero de la feria
1. Un administrador genera la clave: `POST /api/robots/1/clave` (se ve una vez).
2. Se pone en `credenciales.h` (`URL_API`, `CLAVE_API`) y `USAR_API = true`.
3. La tarea del núcleo 0 manda la telemetría cada segundo → `ClaveRobotAttribute` (hash SHA-256) → `DispositivoController` → `RobotService.RecibirTelemetriaAsync` → guarda en `Telemetrias` → `hub.Clients.Group("robot-1").SendAsync("telemetria")`.
4. El tablero `/feria/` hizo `Seguir(1)` y dibuja al robot en vivo.

### 8.7 Análisis con IA
`analisis.tsx` → `POST /api/analisis/ia?dias=30` (120 s) → `AnalisisService.MetricasAsync` (calcula todo sin IA) → si hay ≥ 3 entregas → Claude con *system prompt* + métricas en JSON + esquema obligatorio → valida motivo de parada y JSON → guarda en `AnalisisIA` → la app pinta `ReporteIA`.

---

## 9. Criterios de evaluación

Esta sección junta, con evidencia en el código, lo que se va a revisar.

### 9.1 Estructura del proyecto

**Monorepo con un programa por carpeta.** `app/`, `backend/`, `firmware/`, `docs/`. Cada uno tiene su `README` o documento y se compila solo.

**Backend por capas técnicas** (`Controllers/`, `Services/`, `Repositories/`, `Models/`, `Dtos/`, `Data/`, `Middleware/`, `Filters/`, `Hubs/`) y un proyecto de pruebas aparte (`LittleCheeseWorks.Tests/`). Es la estructura que pidió el profesor (requisito en `TODO.md:6`).

**App por *features*** (`features/auth`, `cuarto`, `robot`, `entregas`, `analisis`) más `shared/` y `constants/`, con las rutas en `src/app/` por convención de Expo Router. Agrupar por feature hace que todo lo de "entregas" (tipos, acceso a datos, estado, lógica) esté junto.

**Convenciones visibles:**
- Un controller, service y repository por archivo en lo de semanas 2-4; interfaz y clase en el mismo archivo (`backend/README.md:15`).
- Nombres en español en todo el dominio (`ObtenerAsync`, `crearPunto`, `EstadosEntrega`), sufijo `Async` en métodos asíncronos.
- Alias `@/` en la app; nada de rutas relativas largas.
- Los secretos nunca en el repo (plantillas `*.ejemplo.h` y `VA_EN_USER_SECRETS`).
- Documentación viva: especificación como fuente de verdad, `ritual.md` con reglas y notas de cierre, `TODO.md` con pendientes.

**Puntos débiles de estructura** (para tenerlos claros si los preguntan):
- `RobotYAnalisisControllers.cs` (4 controllers), `RobotRepositorios.cs` (3 repositorios), `RobotService.cs` (2 services) y `Dtos.cs`/`Entidades.cs` agrupan varias clases. `TODO.md:39` ya lo tiene como pendiente.
- `features/analisis` no tiene `Context` (la pantalla usa `analisisApi` directo).

### 9.2 Separación de responsabilidades

**Backend: Controller → Service → Repository.**

| Capa | Responsabilidad | Evidencia | Lo que **no** hace |
|---|---|---|---|
| Controller | HTTP: ruta, verbo, DTO, código de respuesta, usuario del token | `CuartosController.cs` (todos sus métodos son de 1-3 líneas) | No valida reglas, no toca la base, no tiene `try/catch`. |
| Service | Reglas de negocio | `EntregaService.Transiciones`, `CuartoService.EditarAsync` (puntos fuera), `AuthService.LoginAsync` (mismo mensaje), `AdminService.RevisarQueQuedeOtroAdmin` | No sabe de HTTP (solo lanza `ReglaNegocioException` con un código), no escribe SQL. |
| Repository | Consultas y guardado | `CuartoRepository`, `EntregaRepository.ActivasAsync` | No decide reglas; solo filtra por usuario y devuelve entidades. |
| Middleware | Convertir errores en respuestas | `ManejoErroresMiddleware` | |
| Filtro | Autenticar al robot | `ClaveRobotAttribute` | |
| DTOs vs Modelos | Contrato HTTP vs tablas | `UsuarioDto` sin `PasswordHash`; `RobotDto` sin `ClaveHash` | |

Prueba de que la separación es real: **las 41 pruebas de los services corren sin base de datos** usando `Fakes.cs`. Si un service tocara `AppDbContext`, no se podría.

**App: Pantalla → Contexto → Repo/Servicio → Infraestructura.**

| Capa | Ejemplo | Responsabilidad |
|---|---|---|
| Pantalla | `mapa.tsx` | Dibujar, estado local (punto seleccionado), decidir qué botón mostrar. |
| Contexto | `RobotContext.tsx`, `EntregasContext.tsx` | Estado global y acciones; elegir implementación (API/local, real/simulado). |
| Reducer | `robotReducer.ts`, `authReducer.ts` | Cómo cambia el estado; funciones puras. |
| Repositorio/servicio | `cuartoApi`/`cuartoLocal`, `entregasApi`/`entregasLocal`, `RobotWebSocket`/`RobotSimulado`, `authService` | Hablar con el mundo exterior detrás de una interfaz. |
| Lógica pura | `modelo.ts`, `seguimiento.ts`, `formato.ts` | Reglas sin React ni red (probadas). |
| Infraestructura | `axiosInstance.ts`, `servidor.ts`, `errores.ts` | HTTP, token, dirección, errores. |
| Presentación compartida | `Ui.tsx`, `MapaCuarto.tsx`, `Theme.ts` | Cómo se ve, sin reglas. |

Patrones de diseño usados (con nombre, por si lo preguntan):
- **Repository** (backend y app): acceso a datos detrás de una interfaz.
- **Strategy**: `RobotService` con dos implementaciones intercambiables; `CuartoRepo`/`EntregasRepo` con API y local.
- **Inyección de dependencias**: contenedor de ASP.NET; en la app, por props/contexto.
- **Provider/Context + Reducer** (similar a Redux, sin librería).
- **DTO**.
- **Middleware / Filtro** (*cross-cutting concerns*: errores y autenticación fuera de los controllers).
- **Observer**: SignalR (grupos) y los `OyentesRobot`.
- **Máquina de estados**: robot (firmware, simulador) y entregas (`Transiciones`).
- **Inversión de dependencias**: `registrarAlExpirarSesion` evita que la infraestructura dependa del contexto.

**Firmware.** En un solo `.ino` (limitación habitual de Arduino), pero separado en secciones y con la red de la API aislada en `conexion_api.h` y en otro **núcleo** del procesador; los secretos en `credenciales.h`.

### 9.3 Diseño UI/UX

**Sistema de diseño centralizado.** Todos los colores, radios y sombras salen de `Theme.ts`; los componentes base de `Ui.tsx`. Cambiar la paleta es tocar un archivo (así se hizo el rediseño del 08/12 sin tocar lógica).

**Identidad.** Paleta "queso y ratón" (amarillo `#FFC21A`, marrón corteza, crema), el ratoncito (`Raton.tsx`) como mascota, el robot dibujado como ratón visto desde arriba, los puntos guardados como quesos y la base como madriguera. Coherente con el nombre del equipo.

**Jerarquía y consistencia.**
- Un solo botón primario (amarillo) por pantalla; secundarios en contorno; acciones menores como texto (`Ui.tsx:35`).
- Botones en píldora con 56 px de alto (fáciles de tocar; las guías de accesibilidad piden ≥ 44-48 px).
- Tarjetas con sombra suave en lugar de bordes; tarjetas oscuras para destacar el estado del robot y el acceso a la IA.
- Encabezado común (`ENCABEZADO`) y barra de pestañas con la activa resaltada.

**UX guiada por el estado del robot.**
- `EstadoRapido` siempre dice **qué pasa y qué sigue** ("Falta calibrar: déjalo en la base con la carga y toca para calibrar").
- El botón "Llevar aquí" se deshabilita con el motivo escrito debajo; cambia a "Reanudar" tras un PARO.
- La pestaña Robot solo muestra el botón que aplica (Calibrar, Ya retiré la carga, Reiniciar).
- Instrucciones numeradas para calibrar.

**Seguridad visible.** Botón PARO rojo en el encabezado de **todas** las pestañas mientras hay robot (RF-10). Banda roja de reconexión que además tranquiliza ("se reconecta sola, no hace falta salir").

**Retroalimentación.**
- Indicador de carga dentro del botón y deshabilitado mientras espera (evita doble envío).
- *Pull to refresh* en listas.
- Burbuja roja con el número de alertas sin leer.
- Mensaje "Pensando… puede tardar hasta un minuto" para la IA, y su error **junto a su botón**.
- Errores del servidor traducidos a frases útiles (`mensajeDeError`: "Revisa que la API esté corriendo y que el celular esté en la misma red WiFi").

**Estados vacíos con intención.** Ratón + frase + cómo salir del vacío ("Toca un lugar en el mapa y pulsa «Guardar lugar»…", "Todo tranquilo, sin alertas", "Manda el robot a un punto desde la pestaña Mapa y aquí aparece").

**Formularios.** Etiquetas visibles (no solo *placeholder*), validación en el cliente con el mismo criterio que el backend, error por campo debajo del campo, teclado adecuado (`email-address`, `decimal-pad`, `url`), `autoComplete`, el teclado no tapa los campos, coma o punto decimal aceptados, atajos de medidas (2×2 / 6×4).

**Accesibilidad.** `accessibilityRole="button"` en botones y filas tocables, `accessibilityLabel` en el PARO, el mapa y los iconos de editar/eliminar, `hitSlop` en iconos pequeños, animaciones que se apagan con "reducir movimiento", colores con texto oscuro sobre amarillo, y el estado nunca se comunica **solo** con color (siempre hay texto: chip con punto de color + palabra).

**Rendimiento percibido.** Animaciones con *native driver*; recorrido limitado a puntos separados ≥ 3 cm y máximo 600; listas con `FlatList`.

**Pendientes reconocidos** (`TODO.md:18-23`): probar en celular real, revisar pantallas con muchos datos, modo oscuro y tipografía propia. El tablero de la feria sigue mostrando "Batería".

### 9.4 Cifrado y manejo de secretos

Primero, tres conceptos que se confunden:
- **Cifrar**: transformar un dato para que solo quien tenga la llave pueda **recuperarlo** (reversible).
- **Hash**: transformar un dato en una "huella" de la que **no** se puede recuperar el original (irreversible); sirve para comprobar sin guardar el original.
- **Firmar**: agregar una marca que demuestra que el dato no se modificó y quién lo emitió; **no oculta** el contenido.

| Secreto o dato sensible | Dónde vive | Protección | Código |
|---|---|---|---|
| Contraseñas de usuarios | Tabla `Usuarios.PasswordHash` | **Hash BCrypt** con *salt* aleatorio y factor de costo (lento a propósito). Nunca se guarda ni se devuelve la contraseña. | `AuthService.cs:34, 46` |
| Mensajes de login | Respuesta HTTP | Mismo mensaje para correo inexistente y contraseña errónea (no revela qué correos existen). | `AuthService.cs:45-47` |
| Token de sesión (JWT) | Generado por la API | **Firmado** con HMAC-SHA256 (no cifrado: los *claims* se pueden leer, por eso solo lleva id, correo, nombre y rol). Vence en 60 min, sin tolerancia (`ClockSkew = 0`). Se valida emisor, audiencia, vigencia y firma. | `TokenService.cs`, `Program.cs:65-79` |
| Token en el teléfono | `expo-secure-store` | **Cifrado** por el sistema operativo (Android Keystore / iOS Keychain). En web se usa `AsyncStorage` (solo pruebas). Si vence, se borra al abrir. Un 401 cierra la sesión. | `authService.ts:9-31, 71-82`; `axiosInstance.ts:24-27` |
| Token en el tablero | `sessionStorage` del navegador | Se borra al cerrar la pestaña. | `index.html:155, 172` |
| Llave para firmar JWT (`Jwt:Secret`) | **user-secrets** del desarrollador (fuera del repo) | El repo solo tiene `VA_EN_USER_SECRETS`. La API **no arranca** si falta, si es el texto de relleno o si mide menos de 32 caracteres. | `appsettings.json:6`, `Program.cs:59-63` |
| Cadena de conexión de PostgreSQL | user-secrets | El repo tiene la contraseña como `VA_EN_USER_SECRETS`. | `appsettings.json:3` |
| Clave de Anthropic | user-secrets o variable `ANTHROPIC_API_KEY` | Nunca en el repo; sin ella la API funciona y la IA responde 503 con instrucciones. | `Program.cs:48-51` |
| Correo del primer admin | user-secrets | No es secreto, pero tampoco se publica. | `Program.cs:168`, `AuthService.cs:29` |
| Clave de cada robot | API: solo **hash SHA-256** + pista de 4 caracteres. Robot: `credenciales.h` | Generada con `RandomNumberGenerator` (criptográfico), 192 bits, se muestra **una sola vez**, regenerarla invalida la anterior, robot desactivado = clave inválida. | `RobotService.cs:70-80`, `ClaveRobotAttribute.cs` |
| WiFi de la casa, URL y clave de la API en el robot | `firmware/robot_mini/credenciales.h` | En `.gitignore`; el repo solo trae `credenciales.ejemplo.h`; el código compila sin él (`__has_include`). El historial de git no contiene `credenciales.h` (verificado). | `.gitignore`, `robot_mini.ino:62-75` |
| Datos enviados a la IA | Anthropic | Solo **métricas agregadas** (conteos, tiempos, coordenadas de destinos); ni nombres ni correos. | `AnalisisService.cs:236-250` |
| Errores internos | Log del servidor | Al cliente solo le llega "Ocurrió un error inesperado"; el detalle va al log. | `ManejoErroresMiddleware.cs:31-37` |
| Datos de otros usuarios | Consultas | Filtro por el usuario **del token** en cada repositorio; 404 "no existe o no es tuyo". | `BaseController.cs:15`, repositorios |
| Texto inyectado en el tablero | HTML | `escapar()` antes de insertar (anti-XSS). | `index.html:260` |
| Secretos en documentos | `.md` | Regla 5 de `ritual.md`: nunca escribir claves en archivos `.md`. | `ritual.md:49` |

**Lo que NO está cifrado (y conviene decirlo con honestidad):**
1. **El transporte.** La app habla con la API por `http://` y con el robot por `ws://`, sin TLS (`usesCleartextTraffic: true`, `RequireHttpsMetadata = false`). En la red de la casa, alguien conectado a la misma red podría ver el token y los datos. La red del robot `RobotCarga` sí usa WPA2 (cifrado WiFi), pero su contraseña está escrita en `robot_mini.ino:58`, se imprime por el Monitor Serie (línea 589) y aparece en `ritual.md`.
2. **user-secrets no cifra.** Solo saca los secretos del repo; se guardan en texto plano en `%APPDATA%\Microsoft\UserSecrets\<id>\secrets.json`. Sirve para desarrollo, no para producción (ahí se usaría un *key vault* o variables de entorno del servidor).
3. **El token de SignalR viaja en la URL** (`?access_token=`), que puede quedar en logs de servidores intermedios. Es la forma estándar de SignalR; con HTTPS el riesgo baja.
4. **`credenciales.h` en el ESP32** queda en texto plano en la memoria flash (cualquiera con el robot y un cable puede leerlo). La mitigación es poder regenerar la clave del robot desde la API.
5. **Modo demo** guarda puntos y entregas en `AsyncStorage` sin cifrar (no hay datos sensibles).

---

## 10. Debilidades conocidas y recomendaciones

Ordenadas de mayor a menor impacto.

| # | Debilidad | Dónde | Recomendación |
|---|---|---|---|
| 1 | Sin HTTPS/WSS | `app.json`, `Program.cs:68`, firmware | Para producción: certificado (por ejemplo con un proxy inverso) y quitar `usesCleartextTraffic`. En la red local de la feria es aceptable. |
| 2 | CORS abierto (`AllowAnyOrigin`) | `Program.cs:153` | Limitar a los orígenes reales (`TODO.md:38`). |
| 3 | Sin límite de intentos de login | `AuthController.Login` | Agregar *rate limiting* de ASP.NET (`AddRateLimiter`). |
| 4 | Contraseña de la red del robot en el código | `robot_mini.ino:58` | Moverla a `credenciales.h` como el resto. |
| 5 | Token de 60 min sin renovación | `TokenService` | *Refresh token* o avisar antes de vencer. |
| 6 | Paquete con vulnerabilidad conocida (indirecto) | `System.Security.Cryptography.Pkcs` | Fijar una versión nueva en el `.csproj` (`TODO.md:35`). |
| 7 | Telemetría crece sin límite | tabla `Telemetrias` | Borrar lecturas de más de N días (`TODO.md:40`). |
| 8 | Archivos con varias clases | `RobotYAnalisisControllers.cs`, `RobotRepositorios.cs`, `RobotService.cs` | Separar (`TODO.md:39`). |
| 9 | Sin pruebas de `RobotService`, `AdminService`, `AnalisisService` ni de controllers | `LittleCheeseWorks.Tests` | Agregar; usar `WebApplicationFactory` para integración (`TODO.md:36`). |
| 10 | CI no corre `dotnet test` | `apk.yml` | Agregar un job de backend (`TODO.md:37`). |
| 11 | Código muerto menor | `Ui.tsx:Seccion`, estilos `barra`/`relleno` en `robot.tsx`, `iconoVacio` en `LugaresGuardados.tsx`, `titulo`/`subtitulo` en `registro.tsx`, columna `Bateria` | Borrar. |
| 12 | Odometría solo por tiempo | firmware | Hacer funcionar los F249 o cambiar a encoders (`TODO.md:59`). |
| 13 | La app no usa SignalR | app | Hoy no lo necesita (habla directo con el robot); sería útil para ver el robot desde fuera de su red. |

---

## 11. Cómo correr, probar y extender

### 11.1 API
```bash
cd backend/LittleCheeseWorks.Api
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=littlecheeseworks;Username=postgres;Password=<clave>"
dotnet user-secrets set "Jwt:Secret" "<32 caracteres o más>"
dotnet user-secrets set "Admin:CorreoInicial" "<correo>"          # opcional
dotnet user-secrets set "Anthropic:ApiKey" "<clave>"              # opcional
dotnet run --launch-profile http        # Swagger en http://localhost:5150, tablero en /feria/
cd ../LittleCheeseWorks.Tests && dotnet test
```
Las migraciones se aplican solas al arrancar. Nueva migración: `dotnet ef migrations add <Nombre> --output-dir Data/Migrations`.

### 11.2 App
```bash
cd app
npm install
npx expo start          # Expo Go o emulador
npm run typecheck
npm test
```
En el celular, en el login → "Servidor" → `http://<IP de la computadora>:5150`. En el emulador, `http://10.0.2.2:5150`. Sin servidor: "Probar sin servidor (modo demo)" + "Modo simulación" en la pestaña Robot.

### 11.3 Firmware
```bash
arduino-cli compile --fqbn esp32:esp32:esp32doit-devkit-v1 firmware/robot_mini
# subir manteniendo BOOT presionado al empezar; portapilas apagado
```
Conectar el teléfono a la red `RobotCarga`; en la app, IP `192.168.4.1`.

### 11.4 Agregar un endpoint nuevo (receta)
1. Entidad en `Models/` (si hay tabla nueva) y su configuración en `AppDbContext.OnModelCreating`; `dotnet ef migrations add`.
2. DTOs de entrada (con validaciones) y salida en `Dtos/`.
3. `IXRepository` + `XRepository` en `Repositories/` (filtrando por usuario).
4. `IXService` + `XService` en `Services/` con las reglas; errores con `ReglaNegocioException`.
5. Registrar ambos en `Program.cs` con `AddScoped`.
6. `XController : BaseController` con `[ApiController][Authorize][Route][Tags]`, métodos de una línea.
7. Fake del repositorio en `Fakes.cs` y pruebas del service.
8. En la app: tipos y funciones en `features/x/xApi.ts` (y versión local si aplica), contexto o uso desde la pantalla.

### 11.5 Agregar una pantalla
1. Archivo en `src/app/(tabs)/…` (Expo Router crea la ruta).
2. Si es pestaña, `Tabs.Screen` en `(tabs)/_layout.tsx` con su icono.
3. Usar hooks de `features/`, componentes de `Ui.tsx` y colores de `Theme.ts`; nunca `axios` directo.

### 11.6 Cambiar el protocolo del robot
Cambiar a la vez `modelo.ts` (tipo + `leerMensaje`), `RobotSimulado.ts`, `robot_mini.ino` (`alComando`/`enviarStatus`), `docs/especificaciones.md` §4.3 y agregar una prueba en `robot.test.mjs`.

---

## 12. Documentación que ya no coincide con el código

Detectado al escribir esta guía (no se corrigió nada; solo se anota):

| Documento | Dice | Realidad |
|---|---|---|
| `docs/especificaciones.md` §4.1 y §4.4 | App en **Flutter** con Riverpod, visor 3D y pestañas Preparar/Mapa/3D/Estado/Alertas | App en **React Native + Expo**, sin visor 3D, pestañas Mapa/Robot/Alertas/Historial/Perfil. |
| `docs/especificaciones.md` §4.5 | Lazo a 100 Hz, giroscopio, ultrasonido a 20 Hz con mediana | Lazo a 20 Hz (50 ms), sin giroscopio, sonar a 10 Hz con 2 lecturas seguidas. |
| `app/README.md` | Pestaña "Puntos", carpeta `puntos/`, `index.tsx` como mapa, batería | Los puntos están en el Mapa (`LugaresGuardados`), el mapa es `mapa.tsx`, no hay batería. |
| `backend/README.md` | Lista de controllers y services de la semana 2 | Faltan Robots, Dispositivo, Admin y Análisis en esa lista (sí se describen más abajo). |
| `TODO.md:15` | "6 pestañas" | Hay 5. |
| `wwwroot/feria/index.html:98` | Chip "Batería" | El robot ya no mide batería. |
| `ritual.md:27` | Contraseña de la red del robot escrita | Contradice la regla 5 del mismo archivo. |
