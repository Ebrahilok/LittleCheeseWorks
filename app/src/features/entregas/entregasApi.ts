import AsyncStorage from '@react-native-async-storage/async-storage';
import { api } from '@/shared/api/axiosInstance';
import type { ApiResponse } from '@/shared/api/axiosInstance';
import { aCoordenadasBase, aCoordenadasPared } from '@/features/robot/modelo';
import type { Cuarto, Punto } from '@/features/robot/modelo';
import type { EstadoEntrega, EstadoFinal } from './seguimiento';

// Todo en la app se mide desde la base; la API mide desde la esquina del cuarto.

export interface Entrega {
  id: number;
  puntoId: number | null;
  punto: string | null;
  destino: Punto;
  estado: EstadoEntrega;
  fechaInicio: string;
  fechaFin: string | null;
  duracionSegundos: number | null;
  totalObjetos: number;
  totalAlertas: number;
}

export interface ObjetoGuardado extends Punto {
  id: number;
  ancho: number;
  alto: number;
  fechaDeteccion: string;
}

export interface AlertaGuardada {
  id: number;
  entregaId: number | null;
  codigo: string;
  descripcion: string;
  fecha: string;
  atendida: boolean;
}

export interface EntregaDetalle {
  entrega: Entrega;
  objetos: ObjetoGuardado[];
  alertas: AlertaGuardada[];
}

export interface Resumen {
  total: number;
  entregadas: number;
  canceladas: number;
  fallidas: number;
  enRuta: number;
  promedioSegundos: number | null;
}

/** Contrato común: el backend real o el almacenamiento local del modo demo. */
export interface EntregasRepo {
  historial(c: Cuarto, estado?: EstadoEntrega): Promise<Entrega[]>;
  resumen(): Promise<Resumen>;
  detalle(c: Cuarto, id: number): Promise<EntregaDetalle>;
  crear(c: Cuarto & { id: number }, destino: Punto, puntoId: number | null): Promise<Entrega>;
  cerrar(c: Cuarto, id: number, estado: EstadoFinal): Promise<Entrega>;
  registrarObjeto(c: Cuarto, id: number, o: Punto & { ancho: number; alto: number }): Promise<void>;
  alertas(): Promise<AlertaGuardada[]>;
  guardarAlerta(entregaId: number, codigo: string, descripcion?: string): Promise<AlertaGuardada>;
  atender(id: number): Promise<void>;
  atenderTodas(): Promise<void>;
}

// ---------------- Backend (ASP.NET) ----------------
interface EntregaDto {
  id: number; puntoId: number | null; punto: string | null; destinoX: number; destinoY: number;
  estado: EstadoEntrega; fechaInicio: string; fechaFin: string | null; duracionSegundos: number | null;
  totalObjetos: number; totalAlertas: number;
}
interface ObjetoDto { id: number; x: number; y: number; ancho: number; alto: number; fechaDeteccion: string }

const deDto = (c: Cuarto, d: EntregaDto): Entrega => ({
  id: d.id, puntoId: d.puntoId, punto: d.punto,
  destino: aCoordenadasBase(c, { x: d.destinoX, y: d.destinoY }),
  estado: d.estado, fechaInicio: d.fechaInicio, fechaFin: d.fechaFin,
  duracionSegundos: d.duracionSegundos, totalObjetos: d.totalObjetos, totalAlertas: d.totalAlertas,
});
const r2 = (n: number) => Math.round(n * 100) / 100;

export const entregasApi: EntregasRepo = {
  async historial(c, estado) {
    const { data } = await api.get<ApiResponse<EntregaDto[]>>('/entregas', { params: { estado, limite: 100 } });
    return data.datos.map((d) => deDto(c, d));
  },
  async resumen() {
    const { data } = await api.get<ApiResponse<Resumen>>('/entregas/resumen');
    return data.datos;
  },
  async detalle(c, id) {
    const { data } = await api.get<ApiResponse<{ entrega: EntregaDto; objetos: ObjetoDto[]; alertas: AlertaGuardada[] }>>(`/entregas/${id}`);
    return {
      entrega: deDto(c, data.datos.entrega),
      objetos: data.datos.objetos.map((o) => ({ ...o, ...aCoordenadasBase(c, o) })),
      alertas: data.datos.alertas,
    };
  },
  async crear(c, destino, puntoId) {
    const p = aCoordenadasPared(c, destino);
    const { data } = await api.post<ApiResponse<EntregaDto>>('/entregas', {
      cuartoId: c.id, puntoId, destinoX: r2(p.x), destinoY: r2(p.y),
    });
    return deDto(c, data.datos);
  },
  async cerrar(c, id, estado) {
    const { data } = await api.patch<ApiResponse<EntregaDto>>(`/entregas/${id}/estado`, { estado });
    return deDto(c, data.datos);
  },
  async registrarObjeto(c, id, o) {
    // Igual que los puntos y el destino: en la API se guardan desde la esquina del cuarto
    const p = aCoordenadasPared(c, o);
    await api.post(`/entregas/${id}/objetos`, { x: r2(p.x), y: r2(p.y), ancho: r2(o.ancho), alto: r2(o.alto) });
  },
  async alertas() {
    const { data } = await api.get<ApiResponse<AlertaGuardada[]>>('/alertas');
    return data.datos;
  },
  async guardarAlerta(entregaId, codigo, descripcion) {
    const { data } = await api.post<ApiResponse<AlertaGuardada>>('/alertas', { entregaId, codigo, descripcion });
    return data.datos;
  },
  async atender(id) {
    await api.patch(`/alertas/${id}/atender`);
  },
  async atenderTodas() {
    await api.patch('/alertas/atender-todas');
  },
};

// ---------------- Modo demo (sin servidor) ----------------
// Mismas reglas que el backend, guardado en el teléfono.
const K_ENTREGAS = 'demo_entregas';
const K_OBJETOS = 'demo_objetos';
const K_ALERTAS = 'demo_alertas';

type EntregaLocal = Omit<Entrega, 'totalObjetos' | 'totalAlertas'>;
type ObjetoLocal = ObjetoGuardado & { entregaId: number };

async function leer<T>(clave: string): Promise<T[]> {
  const t = await AsyncStorage.getItem(clave).catch(() => null);
  return t ? (JSON.parse(t) as T[]) : [];
}
const escribir = (clave: string, v: unknown) => AsyncStorage.setItem(clave, JSON.stringify(v));
const siguienteId = (l: { id: number }[]) => Math.max(0, ...l.map((x) => x.id)) + 1;
const segundos = (a: string, b: string) => Math.round((new Date(b).getTime() - new Date(a).getTime()) / 1000);

const FINALES: EstadoEntrega[] = ['Entregada', 'Cancelada', 'Fallida'];

async function completar(e: EntregaLocal): Promise<Entrega> {
  const [objetos, alertas] = await Promise.all([leer<ObjetoLocal>(K_OBJETOS), leer<AlertaGuardada>(K_ALERTAS)]);
  return {
    ...e,
    totalObjetos: objetos.filter((o) => o.entregaId === e.id).length,
    totalAlertas: alertas.filter((a) => a.entregaId === e.id).length,
  };
}

export const entregasLocal: EntregasRepo = {
  async historial(_c, estado) {
    const lista = (await leer<EntregaLocal>(K_ENTREGAS))
      .filter((e) => !estado || e.estado === estado)
      .sort((a, b) => b.fechaInicio.localeCompare(a.fechaInicio));
    return Promise.all(lista.map(completar));
  },
  async resumen() {
    const l = await leer<EntregaLocal>(K_ENTREGAS);
    const hechas = l.filter((e) => e.estado === 'Entregada' && e.duracionSegundos != null);
    return {
      total: l.length,
      entregadas: hechas.length,
      canceladas: l.filter((e) => e.estado === 'Cancelada').length,
      fallidas: l.filter((e) => e.estado === 'Fallida').length,
      enRuta: l.filter((e) => e.estado === 'EnRuta' || e.estado === 'Pendiente').length,
      promedioSegundos: hechas.length ? hechas.reduce((s, e) => s + e.duracionSegundos!, 0) / hechas.length : null,
    };
  },
  async detalle(_c, id) {
    const e = (await leer<EntregaLocal>(K_ENTREGAS)).find((x) => x.id === id);
    if (!e) throw new Error('La entrega no existe.');
    return {
      entrega: await completar(e),
      objetos: (await leer<ObjetoLocal>(K_OBJETOS)).filter((o) => o.entregaId === id),
      alertas: (await leer<AlertaGuardada>(K_ALERTAS)).filter((a) => a.entregaId === id),
    };
  },
  async crear(_c, destino, puntoId) {
    const ahora = new Date().toISOString();
    // Igual que la API: si había otra en ruta, se cancela
    const lista = (await leer<EntregaLocal>(K_ENTREGAS)).map((e) =>
      e.estado === 'EnRuta' || e.estado === 'Pendiente'
        ? { ...e, estado: 'Cancelada' as const, fechaFin: ahora, duracionSegundos: segundos(e.fechaInicio, ahora) }
        : e);
    const nueva: EntregaLocal = {
      id: siguienteId(lista), puntoId, punto: null, destino: { x: r2(destino.x), y: r2(destino.y) },
      estado: 'EnRuta', fechaInicio: ahora, fechaFin: null, duracionSegundos: null,
    };
    await escribir(K_ENTREGAS, [...lista, nueva]);
    return completar(nueva);
  },
  async cerrar(_c, id, estado) {
    const lista = await leer<EntregaLocal>(K_ENTREGAS);
    const e = lista.find((x) => x.id === id);
    if (!e) throw new Error('La entrega no existe.');
    if (FINALES.includes(e.estado) && e.estado !== estado) throw new Error(`Una entrega ${e.estado} no puede pasar a ${estado}.`);
    const ahora = new Date().toISOString();
    const editada = { ...e, estado, fechaFin: ahora, duracionSegundos: segundos(e.fechaInicio, ahora) };
    await escribir(K_ENTREGAS, lista.map((x) => (x.id === id ? editada : x)));
    return completar(editada);
  },
  async registrarObjeto(_c, id, o) {
    const objetos = await leer<ObjetoLocal>(K_OBJETOS);
    await escribir(K_OBJETOS, [...objetos, {
      id: siguienteId(objetos), entregaId: id, x: r2(o.x), y: r2(o.y), ancho: o.ancho, alto: o.alto,
      fechaDeteccion: new Date().toISOString(),
    }]);
  },
  alertas: async () => (await leer<AlertaGuardada>(K_ALERTAS)).sort((a, b) => b.fecha.localeCompare(a.fecha)),
  async guardarAlerta(entregaId, codigo, descripcion) {
    const lista = await leer<AlertaGuardada>(K_ALERTAS);
    const nueva: AlertaGuardada = {
      id: siguienteId(lista), entregaId, codigo, descripcion: descripcion ?? codigo,
      fecha: new Date().toISOString(), atendida: false,
    };
    await escribir(K_ALERTAS, [...lista, nueva]);
    return nueva;
  },
  async atender(id) {
    await escribir(K_ALERTAS, (await leer<AlertaGuardada>(K_ALERTAS)).map((a) => (a.id === id ? { ...a, atendida: true } : a)));
  },
  async atenderTodas() {
    await escribir(K_ALERTAS, (await leer<AlertaGuardada>(K_ALERTAS)).map((a) => ({ ...a, atendida: true })));
  },
};
