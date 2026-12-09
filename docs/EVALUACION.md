# Criterios de evaluación — LittleCheeseWorks ("El Pequeño Queso Trabaja")

> Los cuatro puntos que se van a evaluar, **cada uno por separado**: qué se revisa, dónde se cumple en el código (archivo y línea) y cómo explicarlo en la revisión.
> Escrito contra el commit `cc1a257` (9 de diciembre de 2026). El detalle completo de cada archivo está en [`GUIA_DESARROLLADOR.md`](GUIA_DESARROLLADOR.md) y la explicación desde cero en [`GUIA_ESTUDIANTE.md`](GUIA_ESTUDIANTE.md).

## Índice

1. [Estructura del proyecto](#1-estructura-del-proyecto)
2. [Separación de responsabilidades](#2-separación-de-responsabilidades)
3. [Diseño UI/UX](#3-diseño-uiux)
4. [Cifrado y manejo de secretos](#4-cifrado-y-manejo-de-secretos)
5. [Debilidades conocidas (para contestar con honestidad)](#5-debilidades-conocidas-para-contestar-con-honestidad)

---

## 1. Estructura del proyecto

**Qué se evalúa:** cómo están organizadas las carpetas y los archivos, si cada programa está separado y si la organización sigue una convención clara (capas en el backend, *features* en la app).

### 1.1 Cómo lo cumple el proyecto (evidencia en el código)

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


### 1.2 Cómo explicarlo en la revisión
**Qué decir:** "El repositorio tiene una carpeta por programa: `app/` (React Native), `backend/` (API en ASP.NET Core), `firmware/` (ESP32) y `docs/`. El backend se organiza por capas técnicas (Controllers, Services, Repositories, Models, Dtos, Data, Middleware, Filters, Hubs) con un proyecto de pruebas aparte. La app se organiza por *features* (auth, cuarto, robot, entregas, análisis), con las pantallas en `src/app/` como pide Expo Router, y lo compartido en `shared/` y `constants/`."

**Evidencia:** el árbol de carpetas (sección 3 de la guía del desarrollador), `backend/README.md`, `app/README.md`.

**Si te señalan algo débil:** algunos archivos del backend agrupan varias clases (`RobotYAnalisisControllers.cs`). Ya está anotado en `TODO.md` para separarlo.


---

## 2. Separación de responsabilidades

**Qué se evalúa:** que cada parte del código haga una sola cosa: en el backend Controllers → Services → Repositories; en la app, pantallas que no hablan directo con el servidor, lógica en *features* y acceso a datos detrás de interfaces.

### 2.1 Cómo lo cumple el proyecto (evidencia en el código)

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


### 2.2 Cómo explicarlo en la revisión
**Qué decir en el backend:** "El controller solo recibe y responde; el service tiene las reglas; el repository es el único que toca la base de datos. Se conectan por interfaces con inyección de dependencias. La prueba de que está bien separado es que las 41 pruebas de los services corren sin base de datos, con repositorios falsos."

**Ejemplo para enseñar:** `CuartosController.cs` (métodos de una línea) → `CuartoService.cs` (regla "ningún punto puede quedar fuera si achicas el cuarto") → `CuartoRepository.cs` (consulta filtrada por usuario).

**Qué decir en la app:** "Las pantallas no llaman al servidor: usan hooks de contextos. Los contextos eligen la implementación (API o local, robot real o simulado) detrás de una interfaz. La lógica difícil (protocolo, simulador, cuándo crear o cerrar una entrega) está en funciones puras sin React, que se prueban con Node. El cliente HTTP está en un solo lugar y pone el token solo."

**Ejemplo para enseñar:** `mapa.tsx` llama `robot.irA(p)` → `RobotContext` → `RobotWebSocket.enviar` (o `RobotSimulado.enviar`). La pantalla no sabe cuál es.

**Patrones con nombre:** Repository, Strategy, inyección de dependencias, Provider + Reducer, DTO, Middleware, Observer (SignalR), máquina de estados.


---

## 3. Diseño UI/UX

**Qué se evalúa:** que la app sea consistente, fácil de usar, que guíe al usuario, que dé retroalimentación y que sea accesible.

### 3.1 Cómo lo cumple el proyecto (evidencia en el código)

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


### 3.2 Cómo explicarlo en la revisión
**Qué decir:** "Hay un sistema de diseño en un solo archivo (`Theme.ts`) y componentes base (`Ui.tsx`), así toda la app se ve igual. La identidad es el queso y el ratón: el robot se dibuja como un ratón, los lugares guardados como quesos, la base como su madriguera. La interfaz guía al usuario según el estado del robot: siempre dice qué pasa y qué sigue, los botones que no aplican no aparecen, y si un botón está deshabilitado se explica por qué. El botón de PARO está siempre visible en rojo."

**Detalles que suman puntos:**
- Botones grandes (56 px) en forma de píldora; uno solo amarillo (principal) por pantalla.
- Estados vacíos con dibujo y una instrucción ("Aún no hay quesitos guardados. Toca un lugar en el mapa…").
- Errores traducidos a lenguaje humano y mostrados junto a lo que fallaron.
- Indicadores de carga dentro de los botones (no se puede pulsar dos veces).
- Banda roja que avisa que se está reconectando "sola, no hace falta salir".
- Accesibilidad: etiquetas para lector de pantalla, animaciones que se apagan si el sistema pide "reducir movimiento", el estado nunca se indica solo con color (siempre hay texto).
- Formularios con etiquetas visibles, teclado correcto (numérico, correo), validación antes de enviar.

**Si te preguntan qué falta:** modo oscuro, tipografía propia y probarlo más en celulares reales (está en `TODO.md`).


---

## 4. Cifrado y manejo de secretos

**Qué se evalúa:** que contraseñas, tokens, llaves y claves no estén en el repositorio ni en texto plano donde no deben, y saber distinguir entre cifrar, hacer hash y firmar.

### 4.1 Cómo lo cumple el proyecto (evidencia en el código)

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



### 4.2 Cómo explicarlo en la revisión
**Qué decir:** "Ningún secreto está en el repositorio. En la API, la cadena de la base, la llave del JWT y la clave de la IA van en *user-secrets*; el archivo de configuración solo dice `VA_EN_USER_SECRETS`, y la API no arranca si la llave del JWT falta o es débil (menos de 32 caracteres). Las contraseñas se guardan con hash BCrypt, nunca en texto. Las claves de los robots se generan con un generador criptográfico, se muestran una sola vez y se guardan como hash SHA-256. En el teléfono, el token se guarda cifrado con `expo-secure-store` (Keystore de Android / Keychain de iOS). En el robot, las credenciales están en `credenciales.h`, que está en `.gitignore`, y hay una plantilla de ejemplo."

**Diferencia que te pueden preguntar:** "¿El JWT va cifrado?" → No, va **firmado**: se puede leer pero no modificar sin que la API lo detecte. Por eso no lleva datos secretos y vence en 60 minutos.

**Por qué SHA-256 y no BCrypt para el robot:** BCrypt es lento a propósito para proteger contraseñas humanas, que son cortas y adivinables. La clave del robot es larga y aleatoria (imposible de adivinar) y se revisa cada segundo, así que un hash rápido es suficiente y no gasta CPU.

**Sé honesto con lo que falta:** la comunicación es por HTTP sin TLS (red local de laboratorio), user-secrets guarda los secretos sin cifrar en la computadora del desarrollador (sirve para desarrollo, no para producción) y la contraseña de la red WiFi del robot está en el código. Saber decir esto demuestra que entiendes el tema.



---

## 5. Debilidades conocidas (para contestar con honestidad)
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


