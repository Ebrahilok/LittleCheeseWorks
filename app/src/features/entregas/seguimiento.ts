// Decide qué registrar en el historial a partir de los cambios de estado del robot.
// Es lógica pura (sin React ni red) para poder probarla con node --test.
import { distancia } from '@/features/robot/modelo';
import type { Punto, StatusRobot } from '@/features/robot/modelo';

export type EstadoEntrega = 'Pendiente' | 'EnRuta' | 'Entregada' | 'Cancelada' | 'Fallida';
export type EstadoFinal = 'Entregada' | 'Cancelada' | 'Fallida';

export type AccionEntrega =
  | { tipo: 'crear'; destino: Punto }
  | { tipo: 'cerrar'; estado: EstadoFinal };

const MISMO_PUNTO = 0.02; // 2 cm

const mismoDestino = (a: Punto | null, b: Punto | null) =>
  a !== null && b !== null && distancia(a, b) < MISMO_PUNTO;

const yendo = (s: StatusRobot | null) => s !== null && (s.estado === 'EN_RUTA' || s.estado === 'OBSTACULO');

/**
 * Compara el estado anterior con el nuevo y regresa qué hacer con la entrega:
 * - sale hacia un destino nuevo -> crear (si había otra abierta, el backend la cancela)
 * - llega y espera que le quiten la carga -> cerrar como Entregada
 * - se queda en ERROR (perdió la ubicación, obstáculo de más de 30 s) -> Fallida
 * - el usuario aprieta PARO -> Cancelada
 */
export function detectarCambio(antes: StatusRobot | null, ahora: StatusRobot, hayActiva: boolean): AccionEntrega | null {
  if (ahora.estado === 'EN_RUTA' && ahora.destino) {
    const nuevoViaje = !yendo(antes) || !mismoDestino(antes!.destino, ahora.destino);
    if (nuevoViaje) return { tipo: 'crear', destino: ahora.destino };
    return null;
  }
  if (!hayActiva || antes?.estado === ahora.estado) return null;
  switch (ahora.estado) {
    case 'ENTREGANDO': return { tipo: 'cerrar', estado: 'Entregada' };
    case 'ERROR': return { tipo: 'cerrar', estado: 'Fallida' };
    case 'PARO': return { tipo: 'cerrar', estado: 'Cancelada' };
    default: return null;
  }
}

/** Si el destino es (casi) igual a un punto guardado, regresa ese punto. */
export function puntoDelDestino<T extends Punto>(puntos: T[], destino: Punto): T | undefined {
  return puntos.find((p) => distancia(p, destino) < MISMO_PUNTO);
}

/** "1 min 05 s", "42 s" */
export function formatoDuracion(segundos: number | null | undefined): string {
  if (segundos == null) return '—';
  const s = Math.max(0, Math.round(segundos));
  if (s < 60) return `${s} s`;
  return `${Math.floor(s / 60)} min ${String(s % 60).padStart(2, '0')} s`;
}

export const ETIQUETA_ENTREGA: Record<EstadoEntrega, string> = {
  Pendiente: 'Pendiente',
  EnRuta: 'En ruta',
  Entregada: 'Entregada',
  Cancelada: 'Cancelada',
  Fallida: 'Fallida',
};
