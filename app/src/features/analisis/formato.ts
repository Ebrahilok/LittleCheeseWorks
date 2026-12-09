import type { Metricas } from './analisisApi';

// Funciones sin pantallas ni red: se prueban con node --test.

/** "85 %" a partir de 0.85. */
export const porcentaje = (v: number | null | undefined) => (v == null ? '—' : `${Math.round(v * 100)} %`);

/** La hora con más entregas (para el texto "hora pico"). */
export function horaPico(m: Pick<Metricas, 'porHora'>): number | null {
  const max = m.porHora.reduce((a, h) => (h.total > a.total ? h : a), m.porHora[0]);
  return max && max.total > 0 ? max.hora : null;
}
