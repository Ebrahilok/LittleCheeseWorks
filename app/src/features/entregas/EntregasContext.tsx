import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState } from 'react';
import type { ReactNode } from 'react';
import { useAuth } from '@/features/auth/AuthContext';
import { useCuarto } from '@/features/cuarto/CuartoContext';
import { useRobot } from '@/features/robot/RobotContext';
import { describirEvento, EVENTOS } from '@/features/robot/modelo';
import type { EventoRobot, StatusRobot } from '@/features/robot/modelo';
import { mensajeDeError } from '@/shared/api/axiosInstance';
import { entregasApi, entregasLocal } from './entregasApi';
import type { AlertaGuardada, Entrega, EntregaDetalle, EntregasRepo, Resumen } from './entregasApi';
import { detectarCambio, puntoDelDestino } from './seguimiento';
import type { EstadoEntrega } from './seguimiento';

/** Alerta como la ve la pantalla: guardada en la API o solo en el teléfono. */
export interface AlertaVista {
  clave: string;
  id: number | null;
  codigo: string;
  descripcion: string;
  fecha: number;
  atendida: boolean;
  entregaId: number | null;
}

interface EntregasContextValue {
  /** Id de la entrega que va en camino, o null. */
  activa: number | null;
  alertas: AlertaVista[];
  /** Último error al guardar algo en segundo plano. */
  errorRegistro: string | null;
  historial: (estado?: EstadoEntrega) => Promise<Entrega[]>;
  resumen: () => Promise<Resumen>;
  detalle: (id: number) => Promise<EntregaDetalle>;
  recargarAlertas: () => Promise<void>;
  atender: (a: AlertaVista) => Promise<void>;
  atenderTodas: () => Promise<void>;
}

const EntregasContext = createContext<EntregasContextValue | undefined>(undefined);

export function EntregasProvider({ children }: { children: ReactNode }) {
  const { sesion } = useAuth();
  const { cuarto, puntos } = useCuarto();
  const robot = useRobot();
  const repo: EntregasRepo = sesion?.modo === 'api' ? entregasApi : entregasLocal;

  const [activa, setActiva] = useState<number | null>(null);
  const [guardadas, setGuardadas] = useState<AlertaGuardada[]>([]);
  const [atendidasLocales, setAtendidasLocales] = useState<Set<number>>(new Set());
  const [errorRegistro, setErrorRegistro] = useState<string | null>(null);

  // Valores que se leen dentro de la cola sin volver a crear los efectos
  const activaRef = useRef<number | null>(null);
  const anterior = useRef<StatusRobot | null>(null);
  const ultimaAlerta = useRef<EventoRobot | null>(null);
  const objetosVistos = useRef<Set<number>>(new Set());
  const guardadasPorFecha = useRef<Set<number>>(new Set());
  const cola = useRef<Promise<unknown>>(Promise.resolve());
  const ctx = useRef({ repo, cuarto, puntos });
  ctx.current = { repo, cuarto, puntos };

  // Todo lo que se manda a la API va en orden: así "cerrar" nunca llega antes que "crear"
  const encolar = useCallback((tarea: () => Promise<void>) => {
    cola.current = cola.current.then(tarea).catch((e) => setErrorRegistro(mensajeDeError(e)));
  }, []);

  const ponerActiva = (id: number | null) => {
    activaRef.current = id;
    setActiva(id);
  };

  // 1. Entregas: se crean y se cierran según los cambios de estado del robot
  useEffect(() => {
    if (!robot.conectado) {
      anterior.current = null;
      return;
    }
    const accion = detectarCambio(anterior.current, robot.status, activaRef.current !== null);
    anterior.current = robot.status;
    if (!accion) return;

    if (accion.tipo === 'crear') {
      objetosVistos.current = new Set(robot.objetos.map((o) => o.id));
      encolar(async () => {
        const { repo: r, cuarto: c, puntos: ps } = ctx.current;
        const punto = puntoDelDestino(ps, accion.destino);
        const nueva = await r.crear(c, accion.destino, punto?.id ?? null);
        ponerActiva(nueva.id);
        setErrorRegistro(null);
      });
    } else {
      encolar(async () => {
        const id = activaRef.current;
        if (id === null) return;
        await ctx.current.repo.cerrar(ctx.current.cuarto, id, accion.estado);
        ponerActiva(null);
      });
    }
  }, [robot.conectado, robot.status, robot.objetos, encolar]);

  // Si el usuario se desconecta a medio camino, la entrega queda cancelada
  useEffect(() => {
    if (robot.conectado || robot.reconectando) return;
    encolar(async () => {
      const id = activaRef.current;
      if (id === null) return;
      await ctx.current.repo.cerrar(ctx.current.cuarto, id, 'Cancelada');
      ponerActiva(null);
    });
  }, [robot.conectado, robot.reconectando, encolar]);

  // 2. Objetos que el robot encuentra durante la entrega
  useEffect(() => {
    const nuevos = robot.objetos.filter((o) => !objetosVistos.current.has(o.id));
    if (nuevos.length === 0) return;
    nuevos.forEach((o) => objetosVistos.current.add(o.id));
    encolar(async () => {
      const id = activaRef.current;
      if (id === null) return;
      for (const o of nuevos) {
        await ctx.current.repo.registrarObjeto(ctx.current.cuarto, id, { x: o.x, y: o.y, ancho: o.w, alto: o.h });
      }
    });
  }, [robot.objetos, encolar]);

  // 3. Alertas del robot: si hay una entrega en camino se guardan en la API
  useEffect(() => {
    const ultima = robot.alertas[0];
    if (!ultima || ultima === ultimaAlerta.current) return;
    // Solo las que llegaron después de la última que se revisó
    const corte = ultimaAlerta.current;
    const nuevas: EventoRobot[] = [];
    for (const a of robot.alertas) {
      if (a === corte) break;
      nuevas.push(a);
    }
    ultimaAlerta.current = ultima;

    const fallas = nuevas.filter((a) => a.codigo !== EVENTOS.objetoDetectado).reverse();
    if (fallas.length === 0) return;
    encolar(async () => {
      const id = activaRef.current;
      if (id === null) return; // sin entrega se quedan solo en el teléfono
      for (const a of fallas) {
        const g = await ctx.current.repo.guardarAlerta(id, a.codigo, describirEvento(a));
        guardadasPorFecha.current.add(a.fecha);
        setGuardadas((l) => [g, ...l]);
      }
    });
  }, [robot.alertas, encolar]);

  const recargarAlertas = useCallback(async () => {
    if (!sesion) return;
    try {
      setGuardadas(await repo.alertas());
    } catch (e) {
      setErrorRegistro(mensajeDeError(e));
    }
  }, [sesion, repo]);

  useEffect(() => {
    setGuardadas([]);
    ponerActiva(null);
    if (sesion) void recargarAlertas();
  }, [sesion, recargarAlertas]);

  // Lista para la pestaña Alertas: las guardadas más las que solo están en el teléfono
  const alertas = useMemo<AlertaVista[]>(() => {
    const deApi: AlertaVista[] = guardadas.map((g) => ({
      clave: `api-${g.id}`, id: g.id, codigo: g.codigo, descripcion: g.descripcion,
      fecha: new Date(g.fecha).getTime(), atendida: g.atendida, entregaId: g.entregaId,
    }));
    const locales: AlertaVista[] = robot.alertas
      .filter((a) => !guardadasPorFecha.current.has(a.fecha))
      .map((a) => ({
        clave: `local-${a.fecha}-${a.codigo}`, id: null, codigo: a.codigo, descripcion: describirEvento(a),
        fecha: a.fecha, atendida: atendidasLocales.has(a.fecha), entregaId: null,
      }));
    return [...deApi, ...locales].sort((a, b) => b.fecha - a.fecha);
  }, [guardadas, robot.alertas, atendidasLocales]);

  const value: EntregasContextValue = {
    activa,
    alertas,
    errorRegistro,
    historial: (estado) => repo.historial(cuarto, estado),
    resumen: () => repo.resumen(),
    detalle: (id) => repo.detalle(cuarto, id),
    recargarAlertas,
    atender: async (a) => {
      if (a.id === null) {
        setAtendidasLocales((s) => new Set(s).add(a.fecha));
        return;
      }
      await repo.atender(a.id);
      setGuardadas((l) => l.map((g) => (g.id === a.id ? { ...g, atendida: true } : g)));
    },
    atenderTodas: async () => {
      await repo.atenderTodas();
      setGuardadas((l) => l.map((g) => ({ ...g, atendida: true })));
      setAtendidasLocales(new Set(robot.alertas.map((a) => a.fecha)));
    },
  };

  return <EntregasContext.Provider value={value}>{children}</EntregasContext.Provider>;
}

export function useEntregas(): EntregasContextValue {
  const c = useContext(EntregasContext);
  if (!c) throw new Error('useEntregas se tiene que usar dentro de un EntregasProvider.');
  return c;
}
