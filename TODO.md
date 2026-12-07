# TODO — LittleCheeseWorks

Tareas pendientes, de la más pequeña a la más grande. Al terminar una, se borra de aquí y se anota en la nota de cierre de `ritual.md`.

## Semana 4: entregas, historial y alertas
El 06/12 pasaron la revisión de tipos, las 27 pruebas de la app, la compilación del backend y una prueba de los endpoints de entregas y alertas contra PostgreSQL.
- [ ] Probar la app con la API y el simulador: mandar el robot, que se cree la entrega y se cierre como Entregada, Cancelada (PARO) y Fallida (perder ubicación); objetos y alertas guardados.
- [ ] Probar lo mismo con el robot mini real por WebSocket.
- [ ] Revisar en el celular que quepan las 6 pestañas (se agregó Historial).
- [ ] Tomar capturas (historial, detalle de entrega, alertas, Swagger) y agregarlas al documento de la semana 4.
- [ ] Push a main y revisar que el workflow compile el APK nuevo.

## Robot mini (firmware)
- [ ] Calibrar el avance: prueba `f` en el piso, medir con cinta y corregir `V_MAX_RUEDA` (nuevo = actual × medido / estimado).
- [ ] Calibrar el giro: prueba `g`, medir los grados reales y poner `AJUSTE_GIRO` = reales / estimados.
- [ ] Revisar si el robot se desvía al ir derecho; si pasa, compensar una rueda.
- [ ] Sensores F249: probar con 5 V (VCC a VIN, sin D0 ni A0 conectados al ESP32) y medir D0 con multímetro, con la ranura vacía y con una moneda. Si funcionan, conectar D0 con un divisor de 10 kΩ / 20 kΩ y poner `USAR_SENSORES = true`. Si no, pedir cambio a la tienda.
- [ ] Poner el divisor de 10 kΩ / 10 kΩ de las pilas en D35 (hoy la app siempre marca 100 % de batería).

## Documentación
- [ ] Anotar en `docs/robot_mini_2x2.md` las conexiones opcionales de A0 (D34 y VN) y la página de control manual.
