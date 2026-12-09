import axios from 'axios';
import { servidorActual } from './servidor';

/** Respuesta estándar de la API (ApiResponse en el backend). */
export interface ApiResponse<T> {
  exito: boolean;
  mensaje: string;
  datos: T;
  errores: string[] | null;
}

/** Convierte cualquier error en un texto que se pueda mostrar en pantalla. */
export function mensajeDeError(e: unknown): string {
  if (axios.isAxiosError(e)) {
    const r = e.response?.data as Partial<ApiResponse<unknown>> | undefined;
    if (r?.errores?.length) return r.errores.join('\n');
    if (r?.mensaje) return r.mensaje;
    if (!e.response) return `No se pudo conectar con el servidor (${servidorActual()}). Revisa que la API esté corriendo y que el celular esté en la misma red WiFi.`;
    return `El servidor respondió con error ${e.response.status}.`;
  }
  return e instanceof Error ? e.message : 'Ocurrió un error inesperado.';
}
