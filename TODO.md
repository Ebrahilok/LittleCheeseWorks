# TODO — LittleCheeseWorks

Tareas pendientes, de la más pequeña a la más grande. Al terminar una, se borra de aquí y se anota en la nota de cierre de `ritual.md`.

## Semana 4: entregas, historial y alertas
El 06/12 pasaron la revisión de tipos, las 27 pruebas de la app, la compilación del backend y una prueba de los endpoints de entregas y alertas contra PostgreSQL.
- [ ] Probar la app con la API y el simulador: mandar el robot, que se cree la entrega y se cierre como Entregada, Cancelada (PARO) y Fallida (perder ubicación); objetos y alertas guardados.
- [ ] Probar lo mismo con el robot mini real por WebSocket.
- [ ] Revisar en el celular que quepan las 6 pestañas (se agregó Historial).
- [ ] Tomar capturas (historial, detalle de entrega, alertas, Swagger) y agregarlas al documento de la semana 4.
- [ ] Revisar que el workflow haya compilado el APK nuevo.

## Robot conectado y análisis con IA (rama robot-conectado-ia)
El 07/12 pasaron 46 pruebas de la API contra PostgreSQL, la prueba de tiempo real con SignalR, las 32 pruebas y la revisión de tipos de la app, y el firmware compiló con `USAR_API` en false y en true. No se probó en el robot ni en el celular, y la IA solo se probó contra un servidor falso (no hay clave de Anthropic en esta computadora).
- [ ] Poner la clave de Anthropic (`dotnet user-secrets set "Anthropic:ApiKey" ...`) y generar un análisis real desde la app o desde /feria/.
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

## Documentación
- [ ] Anotar en `docs/robot_mini_2x2.md` las conexiones opcionales de A0 (D34 y VN) y la página de control manual.
