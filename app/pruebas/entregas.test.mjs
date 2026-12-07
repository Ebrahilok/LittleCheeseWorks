// Pruebas de la semana 4: cuándo se crea y se cierra una entrega según el estado del robot.
// Ejecutar con: npm test
import { test, describe } from 'node:test';
import assert from 'node:assert/strict';

const { detectarCambio, puntoDelDestino, formatoDuracion } = await import('@/features/entregas/seguimiento');
const { STATUS_INICIAL, CUARTO_ESTANDAR } = await import('@/features/robot/modelo');
const { RobotSimulado } = await import('@/features/robot/RobotSimulado');

const st = (estado, destino = null) => ({ ...STATUS_INICIAL, calibrado: true, conCarga: true, estado, destino });

describe('detectarCambio', () => {
  test('crea una entrega cuando el robot sale hacia un destino', () => {
    const a = detectarCambio(st('LISTO'), st('EN_RUTA', { x: 1, y: 1 }), false);
    assert.deepEqual(a, { tipo: 'crear', destino: { x: 1, y: 1 } });
  });

  test('no crea otra mientras sigue yendo al mismo destino', () => {
    assert.equal(detectarCambio(st('EN_RUTA', { x: 1, y: 1 }), st('EN_RUTA', { x: 1, y: 1 }), true), null);
  });

  test('después de un obstáculo sigue siendo la misma entrega', () => {
    assert.equal(detectarCambio(st('OBSTACULO', { x: 1, y: 1 }), st('EN_RUTA', { x: 1, y: 1 }), true), null);
  });

  test('si lo mandan a otro lado a medio camino se crea una nueva', () => {
    const a = detectarCambio(st('EN_RUTA', { x: 1, y: 1 }), st('EN_RUTA', { x: 3, y: 2 }), true);
    assert.equal(a.tipo, 'crear');
  });

  test('llegar al destino la cierra como Entregada', () => {
    assert.deepEqual(detectarCambio(st('EN_RUTA', { x: 1, y: 1 }), st('ENTREGANDO', { x: 1, y: 1 }), true),
      { tipo: 'cerrar', estado: 'Entregada' });
  });

  test('ERROR la cierra como Fallida y PARO como Cancelada', () => {
    assert.equal(detectarCambio(st('EN_RUTA', { x: 1, y: 1 }), st('ERROR'), true).estado, 'Fallida');
    assert.equal(detectarCambio(st('OBSTACULO', { x: 1, y: 1 }), st('PARO'), true).estado, 'Cancelada');
  });

  test('sin entrega activa no cierra nada', () => {
    assert.equal(detectarCambio(st('EN_RUTA', { x: 1, y: 1 }), st('PARO'), false), null);
  });

  test('regresar a la base no cuenta como entrega', () => {
    assert.equal(detectarCambio(st('ENTREGANDO', { x: 1, y: 1 }), st('REGRESANDO', { x: 0, y: 0 }), false), null);
  });
});

describe('utilidades', () => {
  test('reconoce el punto guardado del destino (tolerancia de 2 cm)', () => {
    const puntos = [{ id: 1, x: 1, y: 1 }, { id: 2, x: 2.5, y: 0.6 }];
    assert.equal(puntoDelDestino(puntos, { x: 2.51, y: 0.6 })?.id, 2);
    assert.equal(puntoDelDestino(puntos, { x: 2.0, y: 2.0 }), undefined);
  });

  test('formatea la duración', () => {
    assert.equal(formatoDuracion(42), '42 s');
    assert.equal(formatoDuracion(65), '1 min 05 s');
    assert.equal(formatoDuracion(null), '—');
  });
});

describe('recorrido completo con el simulador', () => {
  test('una entrega normal se crea una vez y se cierra como Entregada', () => {
    let antes = null;
    let activa = false;
    const acciones = [];
    const sim = new RobotSimulado({
      alMensaje: (m) => {
        if (m.tipo !== 'status') return;
        const a = detectarCambio(antes, m.status, activa);
        antes = m.status;
        if (!a) return;
        acciones.push(a.tipo === 'crear' ? 'crear' : a.estado);
        activa = a.tipo === 'crear';
      },
      alCambiarConexion: () => {},
    }, CUARTO_ESTANDAR, { tickMs: 100 });

    sim.enviar({ cmd: 'calibrate' });
    sim.enviar({ cmd: 'goto', x: 1.5, y: 1 });
    for (let i = 0; i < 100; i++) sim.paso();
    assert.equal(sim.status.estado, 'ENTREGANDO');
    sim.enviar({ cmd: 'unload' });
    for (let i = 0; i < 100; i++) sim.paso();
    assert.deepEqual(acciones, ['crear', 'Entregada']);
  });
});
