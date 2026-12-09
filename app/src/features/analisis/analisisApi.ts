import { api } from '@/shared/api/axiosInstance';
import { mensajeDeError } from '@/shared/api/errores';
import type { ApiResponse } from '@/shared/api/errores';

// Análisis de datos (GET /api/analisis/metricas) y reporte con IA (POST /api/analisis/ia).
// Las coordenadas de destinos y zonas vienen como las guarda la API: desde la esquina del cuarto.

export interface Metricas {
  periodo: { desde: string; hasta: string; dias: number; global: boolean; incluyeDemo: boolean };
  totales: {
    total: number; entregadas: number; canceladas: number; fallidas: number; enRuta: number;
    tasaExito: number | null; demo: number; objetosDetectados: number;
  };
  duracion: { promedioSeg: number; medianaSeg: number; p90Seg: number; minSeg: number; maxSeg: number } | null;
  porHora: { hora: number; total: number; entregadas: number; fallidas: number }[];
  porDiaSemana: { dia: number; nombre: string; total: number; entregadas: number }[];
  porFecha: { fecha: string; total: number; entregadas: number; canceladas: number; fallidas: number }[];
  destinos: { nombre: string; x: number; y: number; total: number; entregadas: number; tasaExito: number | null; promedioSeg: number | null }[];
  alertas: { codigo: string; total: number; pendientes: number }[];
  zonasProblema: { x: number; y: number; total: number; problemas: number; tasaProblema: number }[];
  telemetria: {
    muestras: number; distanciaRecorridaM: number; minutosEnMovimiento: number; vecesConObstaculo: number;
    bateriaMin: number | null; bateriaMax: number | null; muestrasPorEstado: Record<string, number>;
  } | null;
}

/** Lo que regresa la IA (salida estructurada: siempre trae estos campos). */
export interface ResultadoIA {
  titular: string;
  resumen: string;
  hallazgos: { titulo: string; detalle: string; evidencia: string; tipo: 'positivo' | 'problema' | 'neutral' }[];
  recomendaciones: { accion: string; motivo: string; prioridad: 'alta' | 'media' | 'baja' }[];
  alertasClave: string[];
  calidadDatos: string;
  datoCurioso: string;
}

export interface AnalisisIA {
  id: number;
  fecha: string;
  modelo: string;
  dias: number;
  global: boolean;
  resultado: ResultadoIA;
  metricas: Metricas | null;
  tokensEntrada: number;
  tokensSalida: number;
}

async function pedir<T>(p: Promise<{ data: ApiResponse<T> }>): Promise<T> {
  try {
    return (await p).data.datos;
  } catch (e) {
    throw new Error(mensajeDeError(e));
  }
}

export const analisisApi = {
  metricas: (dias = 30) => pedir<Metricas>(api.get('/analisis/metricas', { params: { dias } })),
  // La IA tarda más que una petición normal: se le da hasta 2 minutos
  generar: (dias = 30) => pedir<AnalisisIA>(api.post('/analisis/ia', null, { params: { dias }, timeout: 120_000 })),
  ultimo: () => pedir<AnalisisIA | null>(api.get('/analisis/ia/ultimo')),
  crearDemo: (dias = 21) =>
    pedir<{ entregasCreadas: number; alertasCreadas: number; objetosCreados: number; aviso: string }>(
      api.post('/analisis/datos-demo', null, { params: { dias } })),
  borrarDemo: () => pedir<{ total: number }>(api.delete('/analisis/datos-demo')),
};
