# ritual.md — LittleCheeseWorks

> Abriste este archivo. Bien: ese ya es el primer paso.

---

## Flujo de trabajo (leer primero en cada sesión)

Proyecto: **LittleCheeseWorks**, robot autónomo de bajo costo que lleva objetos desde una base hasta un punto elegido en la app "Pequeño Queso". Universidad Autónoma de Occidente.
Repo: https://github.com/Ebrahilok/LittleCheeseWorks (público).

Fuente de verdad: **`docs/especificaciones.md`** (protocolo en §4.3, firmware en §4.5) y, para la versión de clase, **`docs/robot_mini_2x2.md`** (pines y armado). Si el código y la especificación no coinciden, se corrige uno de los dos y se anota.

### Partes del proyecto

| Parte | Dónde | Cómo se prueba |
|---|---|---|
| Firmware del robot mini | `firmware/robot_mini/` | Compilar y subir al ESP32; probar con el Monitor Serie y con la app. |
| App móvil (React Native, Expo) | `app/` | `npm run typecheck` y `npm test` dentro de `app/`. El APK lo compila el workflow `.github/workflows/apk.yml` y lo publica en Releases. |
| API (ASP.NET Core + PostgreSQL) | `backend/` | Ver `backend/README.md`. |

### Firmware: compilar y subir
- **Placa:** DOIT ESP32 DEVKIT V1 (`esp32:esp32:esp32doit-devkit-v1`), core ESP32 **1.0.6**.
- **Bibliotecas:** WebSockets **2.3.6** (la 2.4.x no compila con el core 1.0.6) y ArduinoJson **6.21.5**.
- **Compilar:** `arduino-cli compile --fqbn esp32:esp32:esp32doit-devkit-v1 firmware/robot_mini`
- **Subir:** esta placa solo entra en modo de carga si se **mantiene presionado BOOT** mientras empieza la subida. Se suelta cuando la subida avanza. Con el portapilas **apagado**.
- **Red WiFi del robot:** `RobotCarga` / `robot1234`, IP `192.168.4.1`. WebSocket en el puerto 81 (app) y control manual en `http://192.168.4.1` (navegador).
- **Red de la casa (opcional, solo local):** se configura en `firmware/robot_mini/credenciales.h`, copiado de `credenciales.ejemplo.h`. Ese archivo **no se sube**.

### Pruebas por el Monitor Serie (115200 baudios)
Con el robot detenido (estado LISTO, ESPERANDO_CARGA o PARO):

| Tecla | Qué hace |
|---|---|
| `i` / `d` | Gira solo la rueda izquierda / derecha 1.5 s y cuenta pulsos del sensor. |
| `s` | Muestra 10 s la señal D0 de los sensores F249 (dice si el cable está suelto). |
| `a` | Lee la salida A0 de los F249 (izquierdo en D34, derecho en VN) mientras gira cada rueda. |
| `f` | Avanza 3 s: compara lo que el robot cree que avanzó con lo medido con cinta. |
| `g` | Gira 3 s en su lugar: compara los grados que cree que giró con los reales. |

---

## Reglas obligatorias (leer en cada sesión)

1. **Leer este archivo al empezar cada sesión.** Sin excepciones.
2. **Toda decisión importante se anota** en `docs/especificaciones.md` o en `docs/robot_mini_2x2.md`.
3. **Nunca usar `Write` para agregar al final de un archivo que ya existe**: lo sobrescribe. Para agregar, usar un método que solo agregue y revisar el número de líneas después.
4. **Estilo de escritura:** textos en español claro, sin modismos y con los tecnicismos explicados.
5. **Nunca subir secretos:** claves de WiFi (`credenciales.h`), `.env`, cadenas de conexión ni tokens. Nunca escribirlos en archivos `.md`.
6. **El protocolo es un contrato.** Si cambia un mensaje entre la app y el robot, se cambian juntos `app/src/features/robot/modelo.ts`, el firmware y la §4.3 de la especificación.

### Reglas del firmware
7. **Pines:** los de `docs/robot_mini_2x2.md`. Si un cable cambia, se cambia primero el documento.
8. **Seguridad:** si la app se desconecta durante una ruta, el robot se detiene; el control manual se detiene solo si deja de recibir órdenes por 400 ms; ante un obstáculo a menos de 15 cm al frente, no avanza. Ningún cambio quita estas tres cosas.
9. **Cambios con riesgo** (por ejemplo, volver a usar los sensores de rueda) van detrás de una constante **apagada por defecto**, como `USAR_SENSORES`.
10. **Probar en el robot antes del commit:** compila, sube, y se revisa con el Monitor Serie o la app. No se dice que algo funciona si no se probó en el robot.
11. **Ajustes medidos:** `V_MAX_RUEDA`, `AJUSTE_GIRO` e `INVERTIR_*` salen de mediciones (pruebas `f`, `g`, `i`, `d`). Se anota en la nota de cierre qué se midió.

---

## Antes de empezar

Leer esto, en este orden. Nada más primero.

1. La sección de la especificación que toca la tarea
2. `TODO.md`, qué está pendiente
3. La última nota de cierre de abajo

Después hacer lo que dice la última nota de cierre en "Siguiente acción". Solo eso, no lo segundo.
Si no hay nota, tomar la tarea más pequeña que no esté bloqueada en `TODO.md`.

---

## Antes de terminar

1. Escribir al final de este archivo:

```
Fecha:
Hecho hoy:
Siguiente acción (una sola, tan concreta que se pueda empezar sin pensar):
```

2. Commit y push:

```
git add .
git commit -m "sesion: <resumen de una línea>"
git push
```

Sin resúmenes largos ni planes. Una siguiente acción que se pueda empezar en menos de treinta segundos.
El push va al final, después de la nota de cierre, para que el commit la incluya.

---

## Cuando te atores

No estás atorado por flojo. Estás atorado porque la siguiente acción es muy grande o muy vaga.
Pártela a la mitad. Y esa mitad, otra vez a la mitad.
Cuando sea tan pequeña que casi da pena, hazla.

---

## La única regla

El proyecto te sirve a ti, no al revés.
Una sesión de veinte minutos que termina con nota de cierre vale más que tres horas perdidas entre pestañas.

---

## Notas de cierre

<!-- agregar las nuevas al final, sin borrar las anteriores -->

Fecha: 2026-12-02
Hecho hoy: Se subió el firmware del robot mini (`firmware/robot_mini/`): conexión con la app por WebSocket, control manual en el navegador, arranque suave de motores y pruebas por Monitor Serie. Se corrigió un error que hacía que el robot creyera que no se movía: el ruido de los motores sumaba pulsos falsos y activaba el cálculo por sensores. Ahora la posición siempre se calcula por tiempo (`USAR_SENSORES = false`). Los sensores F249 no responden ni a D0 ni a A0 con 3.3 V.
Siguiente acción (una sola, tan concreta que se pueda empezar sin pensar): Con el robot en el piso, enviar `f` por el Monitor Serie y medir con cinta cuántos centímetros avanzó.

Fecha: 2026-12-06
Hecho hoy: Se subieron a main la API de entregas, historial y alertas, la parte de la app (registro automático, pestaña Historial y alertas) y los documentos de avance de las semanas 3 y 4 (`docs/semana-3/` y `docs/semana-4/`). Pasaron la revisión de tipos, las 27 pruebas de la app, la compilación del backend y 24 casos de los endpoints contra PostgreSQL. La app no se probó en el celular ni con el robot. La primera compilación del APK falló al descargar un plugin de Gradle y se relanzó; falta confirmar el resultado.
Siguiente acción (una sola, tan concreta que se pueda empezar sin pensar): Abrir Actions > APK Android en GitHub y revisar si la última ejecución terminó en verde.

Fecha: 2026-12-06
Hecho hoy: Se revisó que la ejecución 4 del workflow APK Android terminó en verde y publicó la versión `app-v1.0.4` en Releases. Se clonó el repo y en limpio pasaron la revisión de tipos y las 27 pruebas de la app. En `docs/robot_mini_2x2.md` se anotaron las conexiones opcionales de A0 (D34 y VN) y la página de control manual (§6.1). Nada se probó en el celular ni con el robot.
Siguiente acción (una sola, tan concreta que se pueda empezar sin pensar): Instalar `app-v1.0.4` en el celular y revisar que las 6 pestañas quepan en la pantalla.

Fecha: 2026-12-06 (tarde)
Hecho hoy: Se instaló PostgreSQL 17 en la computadora y se probó la API con curl: registro, login, cuarto, tres entregas cerradas como Entregada, Cancelada y Fallida, objetos, alertas, atender todas, resumen, historial y detalle. Una entrega ya cerrada no se puede cambiar y sin token responde 401. No se probó la app (celular ni emulador) ni el robot. El push a GitHub fue rechazado (403): la cuenta davidsonk18 no tiene permiso de escritura en Ebrahilok/LittleCheeseWorks.
Siguiente acción (una sola, tan concreta que se pueda empezar sin pensar): Pedir a Ebrahilok que agregue como colaborador a la cuenta con la que se sube, y hacer `git push`.

Fecha: 2026-12-07
Hecho hoy: En la rama `robot-conectado-ia` se agregó el robot conectado a la API (clave por robot en X-Robot-Key, telemetría guardada y reenviada en tiempo real por SignalR), la administración de robots y usuarios (RF-13), el análisis de datos (métricas sin IA y reporte con Claude) con datos de demostración marcados, la pantalla Análisis en la app, el tablero de la feria en /feria/, el robot virtual y el envío desde el firmware detrás de `USAR_API = false`. Pasaron 46 pruebas de la API contra PostgreSQL, la de SignalR, las 32 de la app y la compilación del firmware en los dos modos. No se probó en el robot, en el celular ni con una clave real de IA. La rama se subió a GitHub; todavía no se une a `main` (main sigue igual hasta revisarla). Pendientes en `TODO.md`, sección "Robot conectado y análisis con IA".
Siguiente acción (una sola, tan concreta que se pueda empezar sin pensar): En backend/LittleCheeseWorks.Api ejecutar `dotnet user-secrets set "Anthropic:ApiKey" "<clave>"`, correr la API y abrir http://localhost:5150/feria/.

Fecha: 2026-12-08
Hecho hoy: Se revisó el proyecto contra los requisitos del tercer parcial (React Native con separación de responsabilidades; backend con Controllers, Services y Repositories) y cumple. Se movieron los helpers de servidor y errores de `axiosInstance.ts` a `shared/api/servidor.ts` y `shared/api/errores.ts` para que las pantallas no importen el cliente HTTP. En el backend se separó cada controller, service y repository en su propio archivo. Se creó `backend/LittleCheeseWorks.Tests` con 39 pruebas de los services (repositorios falsos, sin base de datos). Pasaron la revisión de tipos y las 27 pruebas de la app, la compilación del backend y las 39 pruebas nuevas. Se agregaron al `TODO.md` los pendientes de entrega, el cambio de diseño y las recomendaciones de calidad. No se probó la app en celular ni con el robot, y sigue sin poder hacerse push.
Siguiente acción (una sola, tan concreta que se pueda empezar sin pensar): Pedir a Ebrahilok que agregue como colaborador a la cuenta con la que se sube y hacer `git push`.

Fecha: 2026-12-08 (noche)
Hecho hoy: Se rediseñó la app: paleta "queso y tinta", botones en píldora, tarjetas con sombra, barra de pestañas redondeada con icono activo sobre amarillo, logo de queso en el inicio de sesión, tarjeta oscura para el estado del robot y filtros del historial en una sola fila. El cambio vive en `Theme.ts`, `Ui.tsx` y las hojas de estilo; no se tocó la lógica. Pasaron la revisión de tipos y las 32 pruebas de la app. Se abrió en el emulador Android (Expo Go) y se revisaron inicio de sesión, mapa, robot con simulación, puntos, historial y perfil. No se vio la lista de alertas con contenido ni se probó en el celular.
Siguiente acción (una sola, tan concreta que se pueda empezar sin pensar): Abrir la app en el celular con Expo Go y revisar que las 6 pestañas y la lista de alertas se vean bien.

