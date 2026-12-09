import { useCallback, useState } from 'react';
import { ActivityIndicator, Alert, Pressable, RefreshControl, ScrollView, StyleSheet, Text, View } from 'react-native';
import { useFocusEffect } from 'expo-router';
import { Ionicons } from '@expo/vector-icons';
import { useAuth } from '@/features/auth/AuthContext';
import { analisisApi } from '@/features/analisis/analisisApi';
import { horaPico, porcentaje } from '@/features/analisis/formato';
import type { AnalisisIA, Metricas } from '@/features/analisis/analisisApi';
import { formatoDuracion } from '@/features/entregas/seguimiento';
import { Aviso, BotonAccion, Tarjeta } from '@/shared/components/Ui';
import { Colores } from '@/constants/Theme';

const PERIODOS = [7, 30, 90];
const COLOR_TIPO = { positivo: Colores.exito, problema: Colores.peligro, neutral: Colores.info } as const;
const ICONO_TIPO = { positivo: 'checkmark-circle', problema: 'warning', neutral: 'information-circle' } as const;
const COLOR_PRIORIDAD = { alta: Colores.peligro, media: Colores.aviso, baja: Colores.textoSuave } as const;

export default function Analisis() {
  const { sesion } = useAuth();
  const [dias, setDias] = useState(30);
  const [m, setM] = useState<Metricas | null>(null);
  const [ia, setIa] = useState<AnalisisIA | null>(null);
  const [error, setError] = useState<string | null>(null);
  // El error de la IA se muestra junto a su botón: arriba quedaría fuera de la vista
  const [errorIA, setErrorIA] = useState<string | null>(null);
  const [cargando, setCargando] = useState(false);
  const [pensando, setPensando] = useState(false);

  const cargar = useCallback(async () => {
    if (sesion?.modo !== 'api') return;
    setCargando(true);
    setError(null);
    try {
      const [metricas, ultimo] = await Promise.all([analisisApi.metricas(dias), analisisApi.ultimo()]);
      setM(metricas);
      setIa(ultimo);
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setCargando(false);
    }
  }, [dias, sesion?.modo]);

  useFocusEffect(useCallback(() => { void cargar(); }, [cargar]));

  const generar = async () => {
    setPensando(true);
    setErrorIA(null);
    try {
      setIa(await analisisApi.generar(dias));
    } catch (e) {
      setErrorIA((e as Error).message);
    } finally {
      setPensando(false);
    }
  };

  const datosDemo = () =>
    Alert.alert('Datos de demostración',
      'Sirven para enseñar el análisis en la feria. Quedan marcados como demo y se pueden borrar después.',
      [
        { text: 'Cancelar', style: 'cancel' },
        { text: 'Borrar demo', style: 'destructive', onPress: () => void analisisApi.borrarDemo().then(cargar).catch((e) => setError(e.message)) },
        { text: 'Crear 3 semanas', onPress: () => void analisisApi.crearDemo(21).then(cargar).catch((e) => setError(e.message)) },
      ]);

  if (sesion?.modo !== 'api')
    return (
      <View style={{ padding: 16 }}>
        <Aviso tipo="info" texto="El análisis de datos necesita la API: cierra sesión y entra con tu cuenta del servidor (no en modo demo)." />
      </View>
    );

  const t = m?.totales;
  const pico = m ? horaPico(m) : null;
  const maxHora = Math.max(1, ...(m?.porHora.map((h) => h.total) ?? [1]));

  return (
    <ScrollView contentContainerStyle={{ padding: 12, paddingBottom: 40, gap: 10 }}
      refreshControl={<RefreshControl refreshing={cargando} onRefresh={cargar} />}>
      <View style={e.filtros}>
        {PERIODOS.map((d) => (
          <Pressable key={d} onPress={() => setDias(d)} style={[e.filtro, dias === d && e.filtroActivo]}>
            <Text style={[e.textoFiltro, dias === d && { color: Colores.sobrePrimario }]}>{d} días</Text>
          </Pressable>
        ))}
        <Pressable onPress={datosDemo} style={[e.filtro, { marginLeft: 'auto' }]}>
          <Text style={e.textoFiltro}>Demo</Text>
        </Pressable>
      </View>
      {error && <Aviso texto={error} />}
      {!m && !error && <ActivityIndicator style={{ marginTop: 30 }} color={Colores.primario} />}

      {m && t && (
        <>
          {t.demo > 0 && <Aviso tipo="info" texto={`${t.demo} de ${t.total} entregas son datos de demostración.`} />}
          <View style={e.cifras}>
            <Cifra valor={t.total} etiqueta="Entregas" />
            <Cifra valor={porcentaje(t.tasaExito)} etiqueta="Éxito" color={Colores.exito} />
            <Cifra valor={formatoDuracion(m.duracion?.medianaSeg ?? null)} etiqueta="Tiempo típico" />
            <Cifra valor={pico == null ? '—' : `${pico}:00`} etiqueta="Hora pico" />
          </View>

          <Tarjeta>
            <Text style={e.titulo}>Entregas por hora del día</Text>
            <View style={e.barras}>
              {m.porHora.map((h) => (
                <View key={h.hora} style={e.columna}>
                  <View style={[e.barra, { height: 4 + (h.total / maxHora) * 90 }]}>
                    {h.fallidas > 0 && <View style={[e.barraFalla, { height: `${(h.fallidas / Math.max(1, h.total)) * 100}%` }]} />}
                  </View>
                  {h.hora % 6 === 0 && <Text style={e.eje}>{h.hora}</Text>}
                </View>
              ))}
            </View>
            <Text style={e.suave}>Amarillo: entregas · Rojo: parte que falló</Text>
          </Tarjeta>

          {m.destinos.length > 0 && (
            <Tarjeta>
              <Text style={e.titulo}>Destinos</Text>
              {m.destinos.slice(0, 6).map((d) => (
                <View key={d.nombre} style={e.fila}>
                  <Text style={[e.texto, { flex: 1 }]} numberOfLines={1}>{d.nombre}</Text>
                  <Text style={e.suave}>{d.total} viajes</Text>
                  <Text style={[e.tasa, { color: (d.tasaExito ?? 1) < 0.8 ? Colores.peligro : Colores.exito }]}>
                    {porcentaje(d.tasaExito)}
                  </Text>
                </View>
              ))}
            </Tarjeta>
          )}

          {m.telemetria && (
            <Tarjeta>
              <Text style={e.titulo}>Lo que midió el robot</Text>
              <Text style={e.texto}>
                Recorrió {m.telemetria.distanciaRecorridaM.toFixed(1)} m en {m.telemetria.minutosEnMovimiento} min de movimiento
                y se topó {m.telemetria.vecesConObstaculo} veces con un obstáculo ({m.telemetria.muestras} lecturas).
              </Text>
            </Tarjeta>
          )}

          <Tarjeta estilo={{ backgroundColor: Colores.primarioSuave }}>
            <View style={{ flexDirection: 'row', alignItems: 'center', gap: 8, marginBottom: 6 }}>
              <Ionicons name="sparkles" size={20} color={Colores.primario} />
              <Text style={[e.titulo, { marginBottom: 0 }]}>Análisis con IA</Text>
            </View>
            {ia ? <ReporteIA ia={ia} /> : (
              <Text style={e.suave}>La IA lee estas métricas, busca patrones y propone mejoras para el robot.</Text>
            )}
            <BotonAccion titulo={ia ? 'Volver a analizar' : 'Analizar con IA'} icono="sparkles"
              onPress={generar} cargando={pensando} deshabilitado={t.total < 3} estilo={{ marginTop: 12 }} />
            {errorIA && <View style={{ marginTop: 10 }}><Aviso texto={errorIA} /></View>}
            {pensando && <Text style={[e.suave, { textAlign: 'center', marginTop: 6 }]}>Pensando… puede tardar hasta un minuto.</Text>}
            {t.total < 3 && <Text style={[e.suave, { marginTop: 6 }]}>Se necesitan por lo menos 3 entregas.</Text>}
          </Tarjeta>
        </>
      )}
    </ScrollView>
  );
}

function ReporteIA({ ia }: { ia: AnalisisIA }) {
  const r = ia.resultado;
  return (
    <View style={{ gap: 8 }}>
      <Text style={e.titular}>{r.titular}</Text>
      <Text style={e.texto}>{r.resumen}</Text>
      {r.hallazgos.map((h, i) => (
        <View key={i} style={e.hallazgo}>
          <Ionicons name={ICONO_TIPO[h.tipo]} size={18} color={COLOR_TIPO[h.tipo]} style={{ marginTop: 2 }} />
          <View style={{ flex: 1 }}>
            <Text style={e.textoFuerte}>{h.titulo}</Text>
            <Text style={e.texto}>{h.detalle}</Text>
            <Text style={e.suave}>{h.evidencia}</Text>
          </View>
        </View>
      ))}
      <Text style={[e.titulo, { marginTop: 4, marginBottom: 0 }]}>Recomendaciones</Text>
      {r.recomendaciones.map((x, i) => (
        <View key={i} style={e.hallazgo}>
          <View style={[e.prioridad, { backgroundColor: COLOR_PRIORIDAD[x.prioridad] }]}>
            <Text style={e.textoPrioridad}>{x.prioridad}</Text>
          </View>
          <View style={{ flex: 1 }}>
            <Text style={e.textoFuerte}>{x.accion}</Text>
            <Text style={e.suave}>{x.motivo}</Text>
          </View>
        </View>
      ))}
      <Text style={e.suave}>
        {r.calidadDatos} · {new Date(ia.fecha).toLocaleString('es-MX', { dateStyle: 'short', timeStyle: 'short' })} · {ia.modelo}
      </Text>
    </View>
  );
}

function Cifra({ valor, etiqueta, color = Colores.texto }: { valor: number | string; etiqueta: string; color?: string }) {
  return (
    <View style={{ flex: 1, alignItems: 'center' }}>
      <Text style={[e.cifra, { color }]}>{valor}</Text>
      <Text style={e.suave}>{etiqueta}</Text>
    </View>
  );
}

const e = StyleSheet.create({
  filtros: { flexDirection: 'row', gap: 6 },
  filtro: { paddingHorizontal: 14, paddingVertical: 8, borderRadius: 999, backgroundColor: Colores.tarjeta, borderWidth: 1.5, borderColor: Colores.borde },
  filtroActivo: { backgroundColor: Colores.primario, borderColor: Colores.primario },
  textoFiltro: { color: Colores.texto, fontWeight: '700', fontSize: 13 },
  cifras: {
    flexDirection: 'row', backgroundColor: Colores.tarjeta, borderRadius: 24, paddingVertical: 18,
    shadowColor: '#3A2E10', shadowOpacity: 0.07, shadowRadius: 14, shadowOffset: { width: 0, height: 4 }, elevation: 2,
  },
  cifra: { fontSize: 20, fontWeight: '800' },
  titulo: { fontSize: 16, fontWeight: '700', color: Colores.texto, marginBottom: 8 },
  titular: { fontSize: 17, fontWeight: '800', color: Colores.primarioOscuro },
  texto: { fontSize: 14, color: Colores.texto, lineHeight: 20 },
  textoFuerte: { fontSize: 14, fontWeight: '700', color: Colores.texto },
  suave: { fontSize: 12, color: Colores.textoSuave, marginTop: 2 },
  barras: { flexDirection: 'row', alignItems: 'flex-end', height: 112, gap: 2, marginBottom: 22 },
  columna: { flex: 1, alignItems: 'center', justifyContent: 'flex-end' },
  barra: { width: '100%', backgroundColor: Colores.primario, borderTopLeftRadius: 3, borderTopRightRadius: 3, justifyContent: 'flex-end', overflow: 'hidden' },
  barraFalla: { width: '100%', backgroundColor: Colores.peligro },
  eje: { fontSize: 10, color: Colores.textoSuave, position: 'absolute', bottom: -14 },
  fila: { flexDirection: 'row', alignItems: 'center', gap: 10, paddingVertical: 6, borderBottomWidth: 1, borderBottomColor: Colores.borde },
  tasa: { width: 48, textAlign: 'right', fontWeight: '700' },
  hallazgo: { flexDirection: 'row', gap: 8, alignItems: 'flex-start' },
  prioridad: { borderRadius: 6, paddingHorizontal: 6, paddingVertical: 2, marginTop: 2 },
  textoPrioridad: { color: '#fff', fontSize: 11, fontWeight: '700' },
});
