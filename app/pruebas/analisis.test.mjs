// Pruebas del análisis de datos: formato de las cifras que se ven en la pantalla.
// Ejecutar con: npm test
import { test, describe } from 'node:test';
import assert from 'node:assert/strict';

const { porcentaje, horaPico } = await import('@/features/analisis/formato');

const horas = (totales) => totales.map((total, hora) => ({ hora, total, entregadas: total, fallidas: 0 }));

describe('porcentaje', () => {
  test('redondea de 0 a 1 a por ciento', () => {
    assert.equal(porcentaje(0.856), '86 %');
    assert.equal(porcentaje(1), '100 %');
    assert.equal(porcentaje(0), '0 %');
  });
  test('sin dato muestra un guion', () => {
    assert.equal(porcentaje(null), '—');
    assert.equal(porcentaje(undefined), '—');
  });
});

describe('horaPico', () => {
  test('regresa la hora con más entregas', () => {
    const h = Array(24).fill(0); h[10] = 7; h[17] = 5;
    assert.equal(horaPico({ porHora: horas(h) }), 10);
  });
  test('sin entregas no hay hora pico', () => {
    assert.equal(horaPico({ porHora: horas(Array(24).fill(0)) }), null);
  });
  test('en empate gana la primera hora', () => {
    const h = Array(24).fill(0); h[9] = 4; h[18] = 4;
    assert.equal(horaPico({ porHora: horas(h) }), 9);
  });
});
