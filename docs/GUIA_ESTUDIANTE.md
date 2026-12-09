# Guía para estudiantes — Cómo funciona "El Pequeño Queso Trabaja"

> Esta guía explica el proyecto **desde cero**, como si nunca hubieras visto React Native, ASP.NET ni un ESP32. Primero los conceptos, luego cómo se usa la app, luego qué pasa por dentro archivo por archivo, y al final las preguntas que te pueden hacer en la revisión y cómo contestarlas.
>
> Si ya sabes programar y quieres el detalle técnico completo (líneas, decisiones, tablas de endpoints), lee [`GUIA_DESARROLLADOR.md`](GUIA_DESARROLLADOR.md).
>
> Escrita contra el commit `cc1a257` del 9 de diciembre de 2026.

---

## Índice

1. [La idea en una página](#1-la-idea-en-una-página)
2. [Conceptos que necesitas antes de leer el código](#2-conceptos-que-necesitas-antes-de-leer-el-código)
3. [Cómo se usa la app (recorrido de usuario)](#3-cómo-se-usa-la-app-recorrido-de-usuario)
4. [Las cuatro piezas y cómo se hablan](#4-las-cuatro-piezas-y-cómo-se-hablan)
5. [La API por dentro, explicada despacio](#5-la-api-por-dentro-explicada-despacio)
6. [La app por dentro, explicada despacio](#6-la-app-por-dentro-explicada-despacio)
7. [El robot por dentro, explicado despacio](#7-el-robot-por-dentro-explicado-despacio)
8. [Un viaje completo, paso a paso](#8-un-viaje-completo-paso-a-paso)
9. [Lo que se va a evaluar, explicado para que lo puedas defender](#9-lo-que-se-va-a-evaluar-explicado-para-que-lo-puedas-defender) (también por separado en [`EVALUACION.md`](EVALUACION.md))
10. [Preguntas probables y cómo contestarlas](#10-preguntas-probables-y-cómo-contestarlas)
11. [Ejercicios para entenderlo de verdad](#11-ejercicios-para-entenderlo-de-verdad)
12. [Orden recomendado para leer el código](#12-orden-recomendado-para-leer-el-código)
13. [Glosario](#13-glosario)

---

## 1. La idea en una página

Imagina un ratoncito robot que vive en un cuarto. Tú le pones un objeto encima en su "madriguera" (la **base**), abres la app en tu celular, tocas un lugar del mapa del cuarto y pulsas **Llevar aquí**. El robot gira, avanza, se detiene si algo se le atraviesa, llega, espera a que alguien quite el objeto y regresa a su madriguera.

Mientras tanto:
- La **app** te muestra en el mapa dónde va el robot, en tiempo real.
- Un **servidor** (la API) guarda el historial de viajes ("entregas"), las fallas ("alertas") y tus lugares favoritos ("puntos guardados").
- Si quieres, el servidor le pide a una **inteligencia artificial** (Claude) que lea las estadísticas y te diga qué está fallando y cómo mejorarlo.
- En la feria escolar, una **pantalla grande** (el tablero) muestra todo en vivo.

Y si no tienes el robot ni el servidor, la app trae un **robot simulado** y un **modo demo** para probar todo en el teléfono.

---

## 2. Conceptos que necesitas antes de leer el código

### 2.1 Cliente y servidor
Un **cliente** pide cosas; un **servidor** las responde. Tu celular (la app) es cliente; la API es servidor. Hablan por la red con **HTTP**, que es como mandar cartas con un formato fijo: "dame la lista de mis cuartos" (`GET /api/cuartos`), "crea este punto" (`POST /api/puntos`).

### 2.2 API REST
Una **API** es un conjunto de "puertas" (rutas) que un programa le ofrece a otros. **REST** es un estilo de diseñarla:
- La ruta dice **qué cosa**: `/api/entregas/5` = la entrega número 5.
- El verbo dice **qué hacer**: `GET` leer, `POST` crear, `PUT` reemplazar, `PATCH` cambiar una parte, `DELETE` borrar.
- El **código de estado** dice **cómo salió**: `200` bien, `201` creado, `400` mandaste algo mal, `401` no te identificaste, `403` no tienes permiso, `404` no existe, `409` conflicto con una regla, `500` falló el servidor, `503` servicio no disponible.

### 2.3 JSON
El formato de los mensajes. Es texto con llaves y comillas:
```json
{ "nombre": "Cocina", "x": 1.5, "y": 0.8 }
```

### 2.4 Base de datos y ORM
La API guarda todo en **PostgreSQL**, una base de datos de **tablas** (como hojas de Excel con reglas). Escribir SQL a mano es cansado, así que se usa un **ORM** (Entity Framework Core): tú escribes clases de C# (`class Cuarto { ... }`) y el ORM las convierte en tablas y consultas. Las **migraciones** son el historial de cambios de las tablas, como "commits" de la base de datos.

### 2.5 Autenticación con JWT
¿Cómo sabe el servidor quién eres en cada petición sin pedirte la contraseña cada vez?
1. Inicias sesión una vez con correo y contraseña.
2. El servidor te da un **token JWT**: un texto largo con tus datos (id, nombre, rol) y una **firma**.
3. La app manda ese token en cada petición (`Authorization: Bearer <token>`).
4. El servidor revisa la firma: si alguien cambió una letra del token, la firma ya no cuadra y lo rechaza.

Es como una pulsera de un evento: te la ponen en la entrada y con ella entras a todo, pero vence a los 60 minutos.

> Ojo: el JWT está **firmado, no cifrado**. Cualquiera puede leer lo que dice; lo que no puede es modificarlo sin que se note. Por eso no lleva nada secreto.

### 2.6 Hash, cifrado y firma
- **Hash**: convertir algo en una huella que no se puede revertir. Se usa para contraseñas: el servidor guarda la huella, no la contraseña. Al iniciar sesión, saca la huella de lo que escribiste y compara. Aunque roben la base de datos, no tienen las contraseñas.
- **Cifrado**: esconder algo para recuperarlo después con una llave. El token se guarda **cifrado** en tu teléfono.
- **Firma**: comprobar que nadie modificó algo. El JWT va firmado.

### 2.7 Capas y "separación de responsabilidades"
Es la idea de que **cada pieza haga una sola cosa**. En un restaurante: el mesero toma la orden (controller), el cocinero decide cómo se prepara (service) y el almacenista trae los ingredientes (repository). El mesero no cocina, el cocinero no va al almacén. Si cambias de almacén, el cocinero ni se entera.

### 2.8 Interfaz
Un **contrato**: "quien me implemente tendrá estos métodos". Por ejemplo, `RobotService` dice "debe tener `conectar`, `enviar` y `cerrar`". El robot real y el simulado cumplen el mismo contrato, así que la app puede usar cualquiera sin cambiar nada más. Es como un enchufe: no importa qué aparato conectes, si tiene la clavija correcta, funciona.

### 2.9 Inyección de dependencias
En vez de que una clase **cree** lo que necesita (`new CuartoRepository()`), lo **pide** en su constructor (`CuartoService(ICuartoRepository cuartos)`) y alguien más se lo da. Así en las pruebas le puedes dar un repositorio falso.

### 2.10 React, componentes, estado y contexto
- **React Native** dibuja pantallas de celular con **componentes**: funciones que devuelven lo que se ve (`<Text>Hola</Text>`).
- El **estado** es la memoria de un componente (`useState`): cuando cambia, React vuelve a dibujar.
- Un **contexto** es estado **compartido** por muchas pantallas sin pasarlo de mano en mano. Aquí hay cuatro: sesión, cuarto, robot y entregas.
- Un **reducer** es una función que recibe el estado actual y una "acción" y devuelve el nuevo estado. Es como una máquina expendedora: estado + moneda = nuevo estado.
- Un **hook** es una función que empieza con `use` (`useAuth()`, `useRobot()`) y te da acceso a algo de React.

### 2.11 WebSocket
HTTP es "pregunto y me contestan". Un **WebSocket** es una **llamada telefónica abierta**: los dos pueden hablar cuando quieran. El robot manda su posición 4 veces por segundo sin que la app pregunte. **SignalR** es una librería de Microsoft que usa WebSocket para el tiempo real de la API.

### 2.12 ESP32, PWM y odometría
- El **ESP32** es un microcontrolador (una computadora diminuta) con WiFi. Corre un solo programa: el **firmware**.
- Los motores se controlan con **PWM**: prender y apagar muy rápido; mientras más tiempo prendido, más rápido gira (0 = parado, 255 = máximo).
- **Odometría**: calcular dónde estás a partir de cuánto se movieron las ruedas. Como los sensores de rueda de este robot no funcionan, calcula "por tiempo": si la rueda va a 0.55 m/s durante 2 s, avanzó 1.1 m. Es aproximado.
- **Sonar** (HC-SR04P): manda un sonido y mide cuánto tarda el eco para saber la distancia al obstáculo.

### 2.13 Máquina de estados
El robot siempre está en **un** estado y solo puede pasar a ciertos otros:
```
ESPERANDO_CARGA ──calibrar──► LISTO ──ir a──► EN_RUTA ──llega──► ENTREGANDO ──retiré carga──► REGRESANDO ──llega──► ESPERANDO_CARGA
                                                │  ▲
                                   obstáculo ───┘  └── se quitó el obstáculo
                                        OBSTACULO ──más de 30 s──► ERROR
                         en cualquier momento: PARO (botón rojo)
```
Las entregas también tienen la suya: `EnRuta` → `Entregada` | `Cancelada` | `Fallida`, y de ahí ya no cambian.

---

## 3. Cómo se usa la app (recorrido de usuario)

1. **Login.** Escribes correo y contraseña. Abajo dice "Servidor: …"; si lo tocas, puedes escribir la IP de la computadora donde corre la API. Si no tienes cuenta, "Regístrate". Si no tienes servidor, "Probar sin servidor (modo demo)".
2. **Mapa.** Arriba, una tarjeta te dice cómo está el robot y qué hacer ("Robot sin conectar: toca para conectarlo"). Abajo, el mapa del cuarto con la madriguera (base) y tus quesitos (lugares guardados).
3. **Robot.** Escribes la IP del robot (normalmente `192.168.4.1`) y "Conectar", o "Modo simulación". Luego "Preparar el robot": lo dejas en la base con la carga y pulsas **Calibrar**. Ese punto queda como (0, 0).
4. **De vuelta al Mapa.** Tocas un lugar → aparece "DESTINO (x, y) m · a N m del robot" → **Llevar aquí**. El ratón se mueve en el mapa dejando un rastro. Si quieres, **Guardar lugar** con un nombre.
5. Si algo se atraviesa, el estado cambia a "Obstáculo detectado"; si dura más de 30 s, error.
6. Al llegar, en la pestaña Robot aparece **Ya retiré la carga**; lo pulsas y el robot vuelve a la base.
7. **PARO.** El botón rojo de arriba a la derecha detiene al robot en cualquier pestaña. Después puedes elegir otro destino ("Reanudar") o "Reiniciar".
8. **Alertas.** Lista de fallas (obstáculo largo, se perdió la ubicación, se perdió la conexión) y objetos detectados. Puedes "Atender" cada una o todas.
9. **Historial.** Todas tus entregas con su estado (Entregada, Cancelada, Fallida), duración y un resumen. Tocas una y ves el detalle con un mini mapa.
10. **Análisis con IA** (desde Historial). Cifras, gráfica por hora, destinos con su porcentaje de éxito y el botón **Analizar con IA**.
11. **Perfil.** Tus datos, las medidas del cuarto (con atajos 2×2 y 6×4) y "Cerrar sesión".

---

## 4. Las cuatro piezas y cómo se hablan

```
   ┌──────────┐   WebSocket (órdenes y posición)   ┌──────────┐
   │   APP    │◄──────────────────────────────────►│  ROBOT   │
   │ celular  │                                     │  ESP32   │
   └────┬─────┘                                     └────┬─────┘
        │ HTTP + token (guardar historial, puntos)       │ HTTP + clave del robot (opcional)
        ▼                                                ▼
   ┌───────────────────────────────────────────────────────────┐
   │ API (servidor en una computadora) + PostgreSQL            │──► Claude (IA)
   │ tiempo real con SignalR ──► TABLERO de la feria (navegador)│
   └───────────────────────────────────────────────────────────┘
```

- La app **manda** al robot directamente. El servidor no da órdenes: solo guarda y reenvía.
- Así, si el servidor se cae, el robot sigue funcionando.
- El robot crea su propia red WiFi (`RobotCarga`). El celular se conecta a ella para hablar con el robot.

---

## 5. La API por dentro, explicada despacio

Carpeta: `backend/LittleCheeseWorks.Api/`.

### 5.1 El camino de una petición
Cuando la app pide "dame mis cuartos":
1. **Middleware de errores** (`Middleware/ManejoErroresMiddleware.cs`): una red de seguridad que atrapa cualquier error y lo convierte en una respuesta ordenada.
2. **Autenticación**: ASP.NET revisa el token. Sin token → 401.
3. **Controller** (`Controllers/CuartosController.cs`): recibe la petición y llama al service. Nada más.
4. **Service** (`Services/CuartoService.cs`): aplica las reglas ("la base del robot tiene que quedar dentro del cuarto").
5. **Repository** (`Repositories/CuartoRepository.cs`): consulta la base de datos, **siempre filtrando por tu usuario**.
6. La respuesta regresa con la forma de siempre:
```json
{ "exito": true, "mensaje": "Operación exitosa.", "datos": [ ... ], "errores": null }
```

### 5.2 Un controller, leído línea por línea
```csharp
[ApiController]                       // valida los datos de entrada automáticamente
[Authorize]                           // hay que mandar token
[Route("api/cuartos")]                // dirección base
[Tags("2. Cuartos")]                  // cómo se agrupa en Swagger
public class CuartosController(ICuartoService servicio) : BaseController   // pide el service por interfaz
{
    [HttpGet]                         // GET /api/cuartos
    public async Task<ActionResult<ApiResponse<List<CuartoDto>>>> Listar() =>
        Ok(ApiResponse<List<CuartoDto>>.Ok(await servicio.ListarAsync(UsuarioId)));
        //  ^ 200      ^ envuelve en la forma estándar   ^ el service hace el trabajo  ^ tu id sale del token
```
`UsuarioId` viene de `BaseController.cs`: lo lee **del token**, nunca de lo que mande la app. Así nadie puede ver los cuartos de otro cambiando un número.

### 5.3 Un service con reglas: las entregas
`Services/EntregaService.cs` tiene la máquina de estados de las entregas en un diccionario:
```csharp
[Pendiente] = [EnRuta, Cancelada],
[EnRuta]    = [Entregada, Cancelada, Fallida],
[Entregada] = [], [Cancelada] = [], [Fallida] = []   // terminadas: ya no cambian
```
Al crear una entrega:
- Revisa que el cuarto sea tuyo y que el robot exista.
- Si vas a un punto guardado, usa las coordenadas **del punto** (no las que mandó la app).
- Revisa que el destino quede dentro del cuarto.
- **Cancela** cualquier entrega que siguiera abierta (el robot lleva una carga a la vez).
- Crea la nueva ya "EnRuta".

Si una regla no se cumple, lanza `ReglaNegocioException` con un código (400, 404, 409) y el middleware lo convierte en respuesta.

### 5.4 Contraseñas y tokens
- `AuthService.RegistrarAsync`: guarda tu correo en minúsculas y tu contraseña como **hash BCrypt**. Toda cuenta nueva es "Operador".
- `AuthService.LoginAsync`: compara con `BCrypt.Verify`. Si el correo no existe **o** la contraseña está mal, dice lo mismo: "Correo o contraseña incorrectos" (para no darle pistas a un atacante).
- `TokenService.GenerarToken`: arma el JWT con tu id, correo, nombre y rol, firmado, válido 60 minutos.

### 5.5 El robot habla con la API
El robot no tiene correo ni contraseña. Un administrador le genera una **clave** larga y aleatoria (`lcw_1_...`) que se muestra una sola vez. La API solo guarda su **hash**. Cada segundo el robot manda su posición con esa clave en el encabezado `X-Robot-Key`; un **filtro** (`Filters/ClaveRobotAttribute.cs`) la revisa antes de entrar al controller. Luego la API la guarda y la **reenvía en tiempo real** por SignalR a quien esté mirando (el tablero).

### 5.6 La IA
`Services/AnalisisService.cs` primero calcula estadísticas **sin IA** (porcentaje de éxito, tiempos, horas con más viajes, zonas del cuarto donde más se falla) y solo eso le manda a Claude, junto con instrucciones ("escribe para público de feria, no inventes números") y un **esquema** que obliga a la IA a responder con campos fijos (titular, resumen, hallazgos, recomendaciones...). Así la app sabe exactamente qué va a recibir. Sin clave de IA configurada, todo funciona menos ese botón.

### 5.7 Las pruebas
`backend/LittleCheeseWorks.Tests/` tiene 41 pruebas de los services. Usan **repositorios falsos** (`Fakes.cs`) que guardan todo en listas en memoria, así no necesitan base de datos. Ejemplo de lo que prueban: "una entrega terminada ya no cambia", "no puedes ver el cuarto de otro usuario", "registrar el mismo correo con mayúsculas distintas da conflicto".

---

## 6. La app por dentro, explicada despacio

Carpeta: `app/src/`.

### 6.1 Las tres capas
| Carpeta | Qué contiene | Analogía |
|---|---|---|
| `app/` | Las **pantallas** (cada archivo es una ruta) | El mostrador de la tienda |
| `features/` | La **lógica** por tema: sesión, cuarto, robot, entregas, análisis | La trastienda |
| `shared/` | Lo **común**: cliente HTTP y componentes visuales | Las herramientas compartidas |
| `constants/Theme.ts` | Colores, bordes, sombras | El manual de imagen de la marca |

Regla de oro: **una pantalla nunca habla directo con el servidor**. Usa un hook (`useCuarto()`, `useRobot()`...) y el hook se encarga.

### 6.2 Navegación con Expo Router
Los archivos dentro de `src/app/` **son** las rutas:
- `(auth)/login.tsx` → `/login`
- `(tabs)/mapa.tsx` → `/mapa`
- `(tabs)/historial/[id].tsx` → `/historial/5` (el `[id]` es variable)

Los paréntesis `(auth)` y `(tabs)` son **grupos**: no aparecen en la dirección, solo organizan. `_layout.tsx` define cómo se ven los hijos (con barra de pestañas, con encabezado, etc.).

En `app/_layout.tsx` hay "rutas protegidas": las pestañas **solo existen** si iniciaste sesión, y el login solo existe si no.

### 6.3 Los cuatro contextos (la memoria compartida)
Se acomodan como muñecas rusas, porque cada uno necesita al de afuera:
```
AuthProvider        ¿hay sesión? ¿es real (api) o demo?
└ CuartoProvider    medidas del cuarto y puntos (los pide a la API o al teléfono según la sesión)
  └ RobotProvider   conexión con el robot real o simulado, su estado, alertas, recorrido
    └ EntregasProvider   mira al robot y va guardando el historial y las alertas
```

### 6.4 Sesión (`features/auth/`)
- `authService.ts`: inicia sesión con la API, guarda la sesión **cifrada** en el teléfono (`expo-secure-store`) y, al abrir la app, la recupera si no ha vencido.
- `authReducer.ts`: tres estados posibles: *revisando*, *con sesión*, *sin sesión*.
- `AuthContext.tsx`: junta todo y además le dice al cliente HTTP: "si el servidor responde 401 (token vencido), cierra la sesión".

### 6.5 El cliente HTTP (`shared/api/`)
- `servidor.ts`: recuerda la dirección del servidor que escribiste en el login.
- `axiosInstance.ts`: un solo cliente para toda la app que, **en cada petición**, pone la dirección del servidor y tu token automáticamente.
- `errores.ts`: convierte cualquier error en una frase que se pueda mostrar ("No se pudo conectar con el servidor. Revisa que el celular esté en la misma red WiFi").

### 6.6 Cuarto y puntos (`features/cuarto/`)
Hay dos formas de guardar: en la **API** o en el **teléfono** (modo demo). Las dos cumplen el mismo contrato `CuartoRepo` y aplican **las mismas reglas**. El contexto escoge una con una sola línea:
```ts
const repo = sesion?.modo === 'api' ? cuartoApi : cuartoLocal;
```

**El detalle de las coordenadas.** El robot mide desde su base (0,0). La base de datos mide desde la esquina del cuarto. Por eso, cada vez que un punto va o viene de la API se le suma o resta la posición de la base (`aCoordenadasPared` / `aCoordenadasBase` en `features/robot/modelo.ts`).

### 6.7 El robot (`features/robot/`)
- `modelo.ts`: los **tipos** y el **protocolo**. El robot habla en inglés corto (`state`, `heading`, `load`); `leerMensaje()` lo traduce a español (`estado`, `rumbo`, `conCarga`). Si llega algo raro, lo ignora; si llega un estado desconocido, lo trata como ERROR (lo más seguro).
- `RobotService.ts`: la **interfaz** (el enchufe).
- `RobotWebSocket.ts`: el robot de verdad. Si no lo encuentra o se cae la conexión, **reintenta solo** cada 1 a 4 segundos. Si pasan 5 segundos sin noticias, lo da por perdido.
- `RobotSimulado.ts`: un robot de mentiras con la **misma** máquina de estados que el firmware: gira, avanza, se detiene ante objetos que pones en el mapa (manteniendo presionado), y puedes "perder la ubicación" para probar errores.
- `robotReducer.ts`: guarda el estado, los objetos, las alertas (y cuántas no has leído) y el **recorrido** (agrega un punto solo si el robot se movió más de 3 cm, para no llenar la memoria).
- `RobotContext.tsx`: junta todo y ofrece acciones: `conectarReal`, `conectarSimulado`, `calibrar`, `irA`, `paro`, `reiniciar`...

### 6.8 Entregas (`features/entregas/`)
La parte más ingeniosa: **la app crea el historial observando al robot**.
`seguimiento.ts` compara el estado anterior con el nuevo:
- empezó a ir a un destino nuevo → **crear** entrega;
- llegó y espera que quiten la carga → cerrar como **Entregada**;
- cayó en ERROR → **Fallida**;
- pulsaste PARO → **Cancelada**.

`EntregasContext.tsx` hace esas peticiones **en fila** (una cola), para que "cerrar" nunca llegue al servidor antes que "crear".

### 6.9 Pantallas y componentes
- `mapa.tsx`, `robot.tsx`, `alertas.tsx`, `historial/…`, `perfil.tsx`: cada una solo dibuja y llama acciones de los contextos.
- `shared/components/Ui.tsx`: botón, campo de texto, tarjeta y aviso con el mismo estilo en toda la app.
- `MapaCuarto.tsx`: dibuja el cuarto con SVG (dibujos vectoriales) y convierte tus toques de píxeles a metros.
- `Raton.tsx`, `LogoQueso.tsx`, `HuecosQueso.tsx`, `HeroMarca.tsx`: la identidad visual (el ratón, el queso, las burbujas animadas).

### 6.10 Pruebas de la app
`app/pruebas/` usa el probador que trae Node (`node --test`). Prueban la lógica sin abrir la app: que `leerMensaje` entienda el protocolo, que el simulador llegue al destino y se detenga ante objetos, que el PARO funcione, que la app reconecte sola con un WebSocket falso, y que un viaje completo produzca exactamente "crear" y "Entregada".

---

## 7. El robot por dentro, explicado despacio

Carpeta: `firmware/robot_mini/`.

### 7.1 La estructura de un programa de Arduino
- `setup()` corre **una vez** al prender: configura pines, motores, sensores y crea la red WiFi `RobotCarga`.
- `loop()` corre **sin parar**. No usa `delay` (que congelaría todo); en su lugar revisa relojes:
  - cada 100 ms mide la distancia con el sonar;
  - cada 50 ms calcula su posición y decide qué hacer según su estado;
  - cada 250 ms le manda su estado a la app.

### 7.2 Cómo se mueve
1. Calcula el ángulo hacia el destino.
2. Si está muy desviado, **gira en su lugar** (una rueda adelante, otra atrás).
3. Cuando ya apunta bien, **avanza** corrigiendo un poco el rumbo.
4. Frena al acercarse.
5. Si el sonar ve algo a menos de 15 cm **dos veces seguidas**, se detiene (estado OBSTACULO).

Detalles listos:
- **Histéresis**: empieza a girar si se desvía mucho, pero no deja de girar hasta quedar muy bien alineado. Si usara un solo límite, temblaría entre girar y avanzar.
- **Arranque suave**: la velocidad sube poco a poco. Un arranque de golpe bajaba el voltaje y reiniciaba el chip.
- **"Me pasé"**: si estuvo muy cerca y se empieza a alejar, da por hecho que llegó (la posición es aproximada).

### 7.3 Seguridad
Tres reglas que ningún cambio puede quitar (`ritual.md`, regla 8):
1. Si la app se desconecta durante una ruta, **el robot se detiene**.
2. El control manual desde el navegador se detiene solo si deja de recibir órdenes por 400 ms.
3. Con un obstáculo a menos de 15 cm al frente, **no avanza**.

Además, el **PARO** frena de inmediato, sin la rampa suave.

### 7.4 Extras
- **Página de control manual** en `http://192.168.4.1`: una cruceta para moverlo con el dedo, servida por el propio ESP32.
- **Pruebas por Monitor Serie**: teclas `i`, `d`, `f`, `g`, `a`, `s` para probar ruedas, calibrar avance y giro y revisar sensores.
- **`conexion_api.h`**: si se activa `USAR_API`, manda su estado a la API cada segundo **en el otro núcleo** del procesador (el ESP32 tiene dos), para que una red lenta nunca frene los motores.
- **`credenciales.h`**: aquí van la red de la casa y la clave del robot para la API. No se sube a GitHub; se copia de `credenciales.ejemplo.h`.

---

## 8. Un viaje completo, paso a paso

1. Conectas el celular a la red `RobotCarga`, abres la app, pestaña Robot → IP `192.168.4.1` → **Conectar**. `RobotWebSocket` abre `ws://192.168.4.1:81`. El robot cuenta un cliente y manda su estado: `ESPERANDO_CARGA`.
2. Pones la carga y pulsas **Calibrar**. La app manda `{"cmd":"calibrate"}`. El robot pone su posición en (0,0), queda `LISTO` y lo avisa.
3. En el Mapa tocas un punto. `MapaCuarto` convierte el toque a metros. Pulsas **Llevar aquí** → `{"cmd":"goto","x":1.2,"y":0.6}`.
4. El robot pasa a `EN_RUTA` y empieza a girar. La app recibe el estado; `seguimiento.ts` dice "**crear**"; `EntregasContext` manda `POST /api/entregas`; la API la guarda como `EnRuta`.
5. Cada 250 ms llega la posición; el ratón se mueve en el mapa y deja rastro.
6. Alguien pone una caja enfrente: el sonar la ve dos veces → `OBSTACULO`. La quitan → vuelve a `EN_RUTA` (la app sabe que es la **misma** entrega porque el destino no cambió).
7. Llega: `ENTREGANDO`. La app dice "**cerrar: Entregada**" → `PATCH /api/entregas/7/estado`. La API pone la hora de fin.
8. Quitas la carga y pulsas **Ya retiré la carga** → `{"cmd":"unload"}` → `REGRESANDO` → llega a la base → `ESPERANDO_CARGA` (corrige su posición a 0,0).
9. En Historial aparece el viaje con su duración. En Análisis, las cifras se actualizan.

---

## 9. Lo que se va a evaluar, explicado para que lo puedas defender

### 9.1 Estructura del proyecto
**Qué decir:** "El repositorio tiene una carpeta por programa: `app/` (React Native), `backend/` (API en ASP.NET Core), `firmware/` (ESP32) y `docs/`. El backend se organiza por capas técnicas (Controllers, Services, Repositories, Models, Dtos, Data, Middleware, Filters, Hubs) con un proyecto de pruebas aparte. La app se organiza por *features* (auth, cuarto, robot, entregas, análisis), con las pantallas en `src/app/` como pide Expo Router, y lo compartido en `shared/` y `constants/`."

**Evidencia:** el árbol de carpetas (sección 3 de la guía del desarrollador), `backend/README.md`, `app/README.md`.

**Si te señalan algo débil:** algunos archivos del backend agrupan varias clases (`RobotYAnalisisControllers.cs`). Ya está anotado en `TODO.md` para separarlo.

### 9.2 Separación de responsabilidades
**Qué decir en el backend:** "El controller solo recibe y responde; el service tiene las reglas; el repository es el único que toca la base de datos. Se conectan por interfaces con inyección de dependencias. La prueba de que está bien separado es que las 41 pruebas de los services corren sin base de datos, con repositorios falsos."

**Ejemplo para enseñar:** `CuartosController.cs` (métodos de una línea) → `CuartoService.cs` (regla "ningún punto puede quedar fuera si achicas el cuarto") → `CuartoRepository.cs` (consulta filtrada por usuario).

**Qué decir en la app:** "Las pantallas no llaman al servidor: usan hooks de contextos. Los contextos eligen la implementación (API o local, robot real o simulado) detrás de una interfaz. La lógica difícil (protocolo, simulador, cuándo crear o cerrar una entrega) está en funciones puras sin React, que se prueban con Node. El cliente HTTP está en un solo lugar y pone el token solo."

**Ejemplo para enseñar:** `mapa.tsx` llama `robot.irA(p)` → `RobotContext` → `RobotWebSocket.enviar` (o `RobotSimulado.enviar`). La pantalla no sabe cuál es.

**Patrones con nombre:** Repository, Strategy, inyección de dependencias, Provider + Reducer, DTO, Middleware, Observer (SignalR), máquina de estados.

### 9.3 Diseño UI/UX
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

### 9.4 Cifrado de secretos
**Qué decir:** "Ningún secreto está en el repositorio. En la API, la cadena de la base, la llave del JWT y la clave de la IA van en *user-secrets*; el archivo de configuración solo dice `VA_EN_USER_SECRETS`, y la API no arranca si la llave del JWT falta o es débil (menos de 32 caracteres). Las contraseñas se guardan con hash BCrypt, nunca en texto. Las claves de los robots se generan con un generador criptográfico, se muestran una sola vez y se guardan como hash SHA-256. En el teléfono, el token se guarda cifrado con `expo-secure-store` (Keystore de Android / Keychain de iOS). En el robot, las credenciales están en `credenciales.h`, que está en `.gitignore`, y hay una plantilla de ejemplo."

**Diferencia que te pueden preguntar:** "¿El JWT va cifrado?" → No, va **firmado**: se puede leer pero no modificar sin que la API lo detecte. Por eso no lleva datos secretos y vence en 60 minutos.

**Por qué SHA-256 y no BCrypt para el robot:** BCrypt es lento a propósito para proteger contraseñas humanas, que son cortas y adivinables. La clave del robot es larga y aleatoria (imposible de adivinar) y se revisa cada segundo, así que un hash rápido es suficiente y no gasta CPU.

**Sé honesto con lo que falta:** la comunicación es por HTTP sin TLS (red local de laboratorio), user-secrets guarda los secretos sin cifrar en la computadora del desarrollador (sirve para desarrollo, no para producción) y la contraseña de la red WiFi del robot está en el código. Saber decir esto demuestra que entiendes el tema.

---

## 10. Preguntas probables y cómo contestarlas

**¿Por qué la app habla directo con el robot y no a través del servidor?**
Para que el robot funcione aunque no haya servidor o internet, y para tener la menor latencia posible en las órdenes. El servidor solo guarda y reenvía.

**¿Qué pasa si se cae el WiFi a medio camino?**
El robot detecta que la app se fue y se detiene en PARO (seguridad). La app muestra la banda de reconexión y reintenta sola; al volver, recibe el estado y puedes elegir otro destino para seguir. La entrega abierta se cierra como Cancelada.

**¿Cómo evitan que un usuario vea los datos de otro?**
El id del usuario se toma del token, no de la petición, y cada consulta del repositorio filtra por ese id. Si pides algo ajeno, la API responde 404 "no existe o no es tuyo" (ni siquiera confirma que exista).

**¿Por qué hay un modo demo y un robot simulado?**
Para desarrollar y probar sin hardware ni servidor, y para presentar si el robot falla. Usan las mismas interfaces y las mismas reglas que lo real, así lo que funciona en el simulador funciona igual con el robot.

**¿Qué es un DTO y por qué no devuelven directamente la entidad?**
Es el objeto que viaja por HTTP. Separarlo de la tabla evita exponer datos internos (como el hash de la contraseña), permite validar la entrada y deja cambiar la base sin romper la app.

**¿Cómo manejan los errores?**
Los services lanzan una excepción propia con el código HTTP; un middleware la atrapa y responde con el formato estándar. La app tiene una sola función (`mensajeDeError`) que convierte cualquier error en un texto claro.

**¿Cómo sabe la app cuándo terminó una entrega?**
Observa los cambios de estado del robot con la función pura `detectarCambio` (llegó → Entregada, error → Fallida, PARO → Cancelada) y manda las peticiones en orden con una cola.

**¿Qué hace la IA exactamente? ¿Le mandan datos personales?**
Recibe solo estadísticas calculadas por la API (conteos, tiempos, zonas), nunca nombres ni correos, y responde con un JSON de forma fija (titular, hallazgos con evidencia, recomendaciones con prioridad). Si no hay clave configurada, el resto del sistema sigue funcionando.

**¿Cómo prueban el código?**
Backend: 41 pruebas xUnit de los services con repositorios falsos. App: pruebas con `node --test` del protocolo, el simulador, el reducer, la reconexión y el seguimiento de entregas. GitHub Actions revisa tipos y corre las pruebas antes de compilar el APK; si fallan, no se publica.

**¿Por qué el robot no llega exacto al punto?**
Porque los sensores de rueda no funcionan y la posición se calcula por tiempo. Está documentado, se puede calibrar con las pruebas `f` y `g`, y el robot corrige su error al volver a la base.

---

## 11. Ejercicios para entenderlo de verdad

1. **Sigue un dato.** Busca `"goto"` en todo el repo. Encuentra dónde se crea en la app, dónde lo recibe el firmware y dónde lo recibe el simulador. Dibuja el camino.
2. **Rompe una regla y mira la prueba.** En `EntregaService.cs`, cambia `[EstadosEntrega.Entregada] = []` por `[EstadosEntrega.Entregada] = [EstadosEntrega.Fallida]`, corre `dotnet test` y lee qué prueba falla. Luego regrésalo.
3. **Agrega un código de alerta.** Añade `"MOTOR_ATORADO"` a `AlertaService.Descripciones` y a `describirEvento` en `modelo.ts`. ¿Qué otros lugares tendrías que tocar para que el robot lo mande?
4. **Cambia la paleta.** Modifica `primario` en `Theme.ts` y mira cuántas pantallas cambian sin tocar nada más.
5. **Prueba el modo demo.** Entra sin servidor, conecta el simulador, pon un objeto en el camino y espera 30 s. ¿Qué estado aparece? ¿Qué entrega queda en el Historial?
6. **Lee un JWT.** Inicia sesión en Swagger, copia el token y pégalo en un decodificador de JWT. ¿Qué datos ves? ¿Por qué no está ahí la contraseña?
7. **Coordenadas.** Con un cuarto de 2 × 2 m y la base en (0.25, 0.25), ¿qué coordenadas guarda la API para un punto que en la app es (1, 1)?  *(Respuesta: (1.25, 1.25).)*
8. **Seguridad.** ¿Qué pasaría si `BaseController.UsuarioId` leyera el id de la URL en vez del token?

---

## 12. Orden recomendado para leer el código

1. `README.md` y `docs/especificaciones.md` §4.2-4.3 (qué hace y cuál es el protocolo).
2. `app/src/features/robot/modelo.ts` (los tipos y el protocolo: todo lo demás gira alrededor de esto).
3. `app/src/features/robot/RobotSimulado.ts` (el comportamiento del robot, fácil de leer).
4. `app/src/app/_layout.tsx` → `features/auth/` → `shared/api/` (cómo arranca la app y la sesión).
5. `app/src/app/(tabs)/mapa.tsx` y `shared/components/MapaCuarto.tsx` (la pantalla principal).
6. `app/src/features/entregas/seguimiento.ts` y `EntregasContext.tsx`.
7. `backend/LittleCheeseWorks.Api/Program.cs` (cómo se arma la API).
8. Un recorrido vertical: `CuartosController.cs` → `CuartoService.cs` → `CuartoRepository.cs` → `AppDbContext.cs`.
9. `EntregaService.cs` y sus pruebas en `EntregaServiceTests.cs`.
10. `firmware/robot_mini/robot_mini.ino`: `alComando`, `manejar`, `loop`.
11. Lo avanzado: `RobotService.cs`, `ClaveRobotAttribute.cs`, `AnalisisService.cs`, `conexion_api.h`, `wwwroot/feria/index.html`.

---

## 13. Glosario

| Término | Significado |
|---|---|
| **API** | Conjunto de rutas que un programa ofrece para que otros lo usen. |
| **ASP.NET Core** | Framework de Microsoft para hacer servidores web en C#. |
| **AsyncStorage** | Almacenamiento simple (sin cifrar) del teléfono. |
| **Backoff exponencial** | Reintentar esperando cada vez más (1 s, 2 s, 4 s). |
| **BCrypt** | Algoritmo de hash lento y con *salt*, hecho para contraseñas. |
| **Calibrar** | Decirle al robot "aquí es (0,0)". |
| **Claim** | Un dato dentro del JWT (id, rol...). |
| **Contexto (React)** | Estado compartido por varias pantallas. |
| **CORS** | Regla del navegador sobre qué páginas pueden llamar a una API. |
| **DTO** | Objeto que viaja por HTTP, separado de la tabla. |
| **Endpoint** | Una ruta concreta de la API (`POST /api/entregas`). |
| **Entity Framework Core** | ORM de .NET: clases ↔ tablas. |
| **ESP32** | Microcontrolador con WiFi del robot. |
| **Expo / Expo Router** | Herramientas para hacer apps React Native; Router crea rutas por archivo. |
| **Firmware** | El programa que corre dentro del robot. |
| **FreeRTOS** | Sistema que permite tareas paralelas en el ESP32 (dos núcleos). |
| **Hash** | Huella irreversible de un dato. |
| **Hook** | Función de React que empieza con `use`. |
| **Histéresis** | Usar dos límites distintos para entrar y salir de un modo, para evitar temblar. |
| **Inyección de dependencias** | Recibir lo que necesitas en vez de crearlo tú. |
| **Interfaz** | Contrato de métodos que una clase debe cumplir. |
| **JWT** | Token firmado que identifica al usuario. |
| **Máquina de estados** | Sistema que está en un estado a la vez con transiciones permitidas. |
| **Middleware** | Código que procesa todas las peticiones antes o después del controller. |
| **Migración** | Cambio versionado del esquema de la base de datos. |
| **Odometría** | Calcular la posición a partir del movimiento de las ruedas. |
| **ORM** | Herramienta que traduce objetos a tablas y consultas. |
| **PostgreSQL** | Base de datos relacional. |
| **PWM** | Prender y apagar rápido para controlar la potencia de un motor. |
| **Reducer** | Función pura: estado + acción → nuevo estado. |
| **Repository** | Clase que encapsula el acceso a datos. |
| **REST** | Estilo de API con rutas = recursos y verbos = acciones. |
| **Salt** | Valor aleatorio que se mezcla con la contraseña antes del hash. |
| **SecureStore** | Almacenamiento cifrado del teléfono. |
| **SHA-256** | Hash rápido; bueno para claves largas aleatorias. |
| **SignalR** | Librería de tiempo real de Microsoft (usa WebSocket). |
| **Sonar / HC-SR04P** | Sensor que mide distancia con ultrasonido. |
| **Swagger** | Página que documenta y permite probar la API. |
| **TLS / HTTPS** | Cifrado del transporte en la red. Este proyecto no lo usa en la red local. |
| **user-secrets** | Herramienta de .NET para guardar secretos de desarrollo fuera del repo. |
| **WebSocket** | Conexión abierta en ambos sentidos. |
| **XSS** | Ataque que mete código en una página; se evita escapando el texto. |
