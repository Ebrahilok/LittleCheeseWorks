# TODO — LittleCheeseWorks

Tareas pendientes, de la más pequeña a la más grande. Al terminar una, se borra de aquí y se anota en la nota de cierre de `ritual.md`.

## Entrega del parcial (requisitos del profesor)
Requisitos: app en React Native con separación de responsabilidades y backend con Controllers, Services y Repositories. Revisiones finales del 14 al 16 de diciembre de 2026.
- [ ] Hacer `git push`: `main` va 2 commits adelante de `origin/main` (más los cambios de hoy) y el último push fue rechazado (403). Hay que pedir a Ebrahilok que agregue como colaborador a la cuenta con la que se sube.
- [ ] Confirmar que cada documento semanal diga qué hizo cada integrante (el profesor lo pide). Falta el `.docx` de `docs/semana-3/`, solo está el PDF.
- [ ] Avisar al profesor los integrantes del equipo (máximo 3).

## Semana 4: entregas, historial y alertas
El 06/12 pasaron la revisión de tipos, las 27 pruebas de la app, la compilación del backend y una prueba de los endpoints de entregas y alertas contra PostgreSQL.
- [ ] Probar en la app (celular o emulador) con la API y el simulador: mandar el robot y ver que la entrega se cierre como Entregada, Cancelada (PARO) y Fallida (perder ubicación), con objetos y alertas guardados. La parte de la API ya se probó el 06/12 contra PostgreSQL 17 (ver `ritual.md`).
- [ ] Probar lo mismo con el robot mini real por WebSocket.
- [ ] Revisar en el celular que quepan las 6 pestañas (se agregó Historial).
- [ ] Tomar capturas (historial, detalle de entrega, alertas, Swagger) y agregarlas al documento de la semana 4.

## Diseño de la app
El 08/12 se rediseñó con la paleta "gris y color" (fondo gris azulado, índigo como acción principal y un color por sección; el queso queda de acento), botones en píldora, tarjetas con sombra suave y barra de pestañas redondeada. Se vio en el emulador, pero no con la lista de alertas con contenido.
- [ ] Ver el diseño en el celular real y ajustar lo que no guste (tamaños, colores).
- [ ] Revisar con datos reales las pantallas Alertas, detalle de entrega, Análisis con IA y formulario de puntos (solo se revisaron con la lista vacía o con una entrega).
- [ ] Tomar las capturas del diseño nuevo para el documento de la semana 5 (la semana 4 ya muestra el anterior).
- [ ] Opcional: modo oscuro y una tipografía propia (hoy se usa la del sistema).

## Robot: cambios del 09/12 (probar en el robot real)
Se quitó la batería (no hay resistencias para medirla), el destino se puede cambiar en cualquier momento (también tras PARO o falla), la app busca sola al robot y se afinó el cálculo de posición en el firmware. El firmware **no se pudo compilar ni probar** aquí: hay que subirlo y medir.
- [ ] Compilar y subir `firmware/robot_mini/robot_mini.ino` (si `enableHeartbeat` no compila con WebSockets 2.3.6, quitar esa línea).
- [ ] Prueba `f` en el piso: avanzar 3 s, medir con regla y corregir `V_MAX_RUEDA` con la fórmula que imprime.
- [ ] Prueba `g`: corregir `AJUSTE_GIRO`. Si el robot se va de lado al avanzar, subir `FACTOR_IZQ` o `FACTOR_DER`.
- [ ] Medir el PWM mínimo con el que arranca cada rueda y ponerlo en `PWM_ZONA_MUERTA`.
- [ ] Probar: PARO en ruta y luego elegir otro punto; apagar el WiFi del teléfono 10 s y ver que reconecta solo; cambiar de destino en pleno camino.
- [ ] Borrar la columna `Bateria` de `Telemetria` con una migración (hoy queda sin usar).

## Calidad del código (recomendaciones)
- [ ] Backend: subir `System.Security.Cryptography.Pkcs` a una versión sin vulnerabilidades (`dotnet build` avisa NU1902 y NU1903). Es una dependencia indirecta; se corrige agregándola con una versión más nueva en el `.csproj`.
- [ ] Backend: agregar pruebas de integración de los controllers con `WebApplicationFactory` y una base temporal. Hoy solo se prueban los services con repositorios falsos.
- [ ] Backend: agregar `dotnet test` al flujo de GitHub Actions, junto al APK, para que las pruebas corran en cada push.
- [ ] Backend: restringir CORS a los orígenes que se usen. Hoy permite cualquiera (`AllowAnyOrigin`), aceptable en desarrollo pero no para entregar.
- [ ] Backend: separar por clase los archivos nuevos de la rama `robot-conectado-ia` (`RobotYAnalisisControllers.cs`, `RobotRepositorios.cs`, `RobotService.cs`, `AnalisisService.cs`) y escribir pruebas de `RobotService`, `AdminService` y las métricas de `AnalisisService`.
- [ ] Backend: borrar la telemetría vieja (por ejemplo más de 7 días); el robot manda una lectura por segundo y la tabla crece sin límite.
- [ ] App: agregar `npm run typecheck` y `npm test` al mismo flujo de GitHub Actions.
- [ ] App: pruebas de los contextos de cuartos y entregas (hoy solo hay del robot y de las entregas).

## Robot conectado y análisis con IA (rama robot-conectado-ia)
El 07/12 pasaron 46 pruebas de la API contra PostgreSQL, la prueba de tiempo real con SignalR, las 32 pruebas y la revisión de tipos de la app, y el firmware compiló con `USAR_API` en false y en true. No se probó en el robot ni en el celular, y la IA solo se probó contra un servidor falso (no hay clave de Anthropic en esta computadora).
- [ ] Poner la clave de Anthropic (`dotnet user-secrets set "Anthropic:ApiKey" ...`) y generar un análisis real desde la app o desde /feria/.
- El 09/12 se revisó de nuevo contra PostgreSQL local con curl (registro, login, perfil, cuartos, puntos, entregas, objetos, alertas, datos demo, métricas, telemetría y eventos del robot con su clave, y rechazos sin token o con clave mala) y en el emulador (crear cuenta, entrar, simulación con PARO y reanudar, historial, análisis, salir y volver a entrar). Todo respondió bien. La IA sigue sin probarse de verdad: sin clave responde 503 con instrucciones, y la app ahora muestra ese aviso junto al botón.
- [ ] Poner `Admin:CorreoInicial` con el correo del equipo y generar la clave del robot 1 (`POST /api/robots/1/clave`).
- [ ] Subir el firmware con `USAR_API = true` y revisar en el Monitor Serie `API: conectada`; mover el robot y ver que el tablero /feria/ lo siga.
- [ ] Revisar que el robot no se frene ni se trabe con la API encendida (la tarea corre en el núcleo 0).
- [ ] Ensayo de la feria: laptop en la red RobotCarga, API en http://192.168.4.2:5150, internet por el celular para la IA.
- [ ] Hacer entregas reales para que el análisis no dependa de los datos de demostración, y borrar los demo antes de presentar si ya hay suficientes.
- [ ] Revisar la pantalla Análisis en el celular.

## Robot mini (firmware)
- [ ] Calibrar el avance: prueba `f` en el piso, medir con cinta y corregir `V_MAX_RUEDA` (nuevo = actual × medido / estimado).
- [ ] Calibrar el giro: prueba `g`, medir los grados reales y poner `AJUSTE_GIRO` = reales / estimados.
- [ ] Revisar si el robot se desvía al ir derecho; si pasa, compensar una rueda.
- [ ] Sensores F249: probar con 5 V (VCC a VIN, sin D0 ni A0 conectados al ESP32) y medir D0 con multímetro, con la ranura vacía y con una moneda. Si funcionan, conectar D0 con un divisor de 10 kΩ / 20 kΩ y poner `USAR_SENSORES = true`. Si no, pedir cambio a la tienda.
- [ ] Poner el divisor de 10 kΩ / 10 kΩ de las pilas en D35 (hoy la app siempre marca 100 % de batería).
