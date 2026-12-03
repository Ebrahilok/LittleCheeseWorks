# TODO — LittleCheeseWorks

Tareas pendientes, de la más pequeña a la más grande. Al terminar una, se borra de aquí y se anota en la nota de cierre de `ritual.md`.

## Robot mini (firmware)
- [ ] Calibrar el avance: prueba `f` en el piso, medir con cinta y corregir `V_MAX_RUEDA` (nuevo = actual × medido / estimado).
- [ ] Calibrar el giro: prueba `g`, medir los grados reales y poner `AJUSTE_GIRO` = reales / estimados.
- [ ] Revisar si el robot se desvía al ir derecho; si pasa, compensar una rueda.
- [ ] Sensores F249: probar con 5 V (VCC a VIN, sin D0 ni A0 conectados al ESP32) y medir D0 con multímetro, con la ranura vacía y con una moneda. Si funcionan, conectar D0 con un divisor de 10 kΩ / 20 kΩ y poner `USAR_SENSORES = true`. Si no, pedir cambio a la tienda.
- [ ] Poner el divisor de 10 kΩ / 10 kΩ de las pilas en D35 (hoy la app siempre marca 100 % de batería).

## Documentación
- [ ] Anotar en `docs/robot_mini_2x2.md` las conexiones opcionales de A0 (D34 y VN) y la página de control manual.
