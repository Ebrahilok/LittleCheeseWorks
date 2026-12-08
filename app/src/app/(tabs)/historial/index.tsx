import { useCallback, useState } from 'react';
import { ActivityIndicator, FlatList, Pressable, RefreshControl, StyleSheet, Text, View } from 'react-native';
import { router, useFocusEffect } from 'expo-router';
import { Ionicons } from '@expo/vector-icons';
import { useEntregas } from '@/features/entregas/EntregasContext';
import type { Entrega, Resumen } from '@/features/entregas/entregasApi';
import { ETIQUETA_ENTREGA, formatoDuracion } from '@/features/entregas/seguimiento';
import type { EstadoEntrega } from '@/features/entregas/seguimiento';
import { Aviso } from '@/shared/components/Ui';
import { ChipEstado } from '@/shared/components/ChipEstado';
import { Colores } from '@/constants/Theme';

const FILTROS: (EstadoEntrega | undefined)[] = [undefined, 'Entregada', 'EnRuta', 'Cancelada', 'Fallida'];
const fecha = (t: string) => new Date(t).toLocaleString('es-MX', { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' });

export default function Historial() {
  const { historial, resumen, activa, errorRegistro } = useEntregas();
  const [filtro, setFiltro] = useState<EstadoEntrega | undefined>();
  const [lista, setLista] = useState<Entrega[] | null>(null);
  const [totales, setTotales] = useState<Resumen | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [cargando, setCargando] = useState(false);

  const cargar = useCallback(async () => {
    setCargando(true);
    setError(null);
    try {
      const [l, r] = await Promise.all([historial(filtro), resumen()]);
      setLista(l);
      setTotales(r);
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setCargando(false);
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [filtro, activa]);

  // Se vuelve a pedir cada vez que se abre la pestaña o cambia la entrega activa
  useFocusEffect(useCallback(() => { void cargar(); }, [cargar]));

  return (
    <FlatList
      data={lista ?? []}
      keyExtractor={(x) => String(x.id)}
      contentContainerStyle={{ padding: 12, paddingBottom: 32 }}
      refreshControl={<RefreshControl refreshing={cargando} onRefresh={cargar} />}
      ListHeaderComponent={
        <View>
          {(error || errorRegistro) && <Aviso texto={error ?? errorRegistro!} />}
          <Pressable style={e.analisis} onPress={() => router.push('/historial/analisis')}>
            <Ionicons name="sparkles" size={20} color={Colores.primario} />
            <View style={{ flex: 1 }}>
              <Text style={e.destino}>Análisis con IA</Text>
              <Text style={e.suave}>Patrones, zonas con fallas y recomendaciones</Text>
            </View>
            <Ionicons name="chevron-forward" size={18} color={Colores.textoSuave} />
          </Pressable>
          {totales && (
            <View style={e.resumen}>
              <Cifra valor={totales.total} etiqueta="Entregas" />
              <Cifra valor={totales.entregadas} etiqueta="Entregadas" color={Colores.exito} />
              <Cifra valor={totales.canceladas + totales.fallidas} etiqueta="Sin terminar" color={Colores.peligro} />
              <Cifra valor={formatoDuracion(totales.promedioSegundos)} etiqueta="Promedio" />
            </View>
          )}
          <View style={e.filtros}>
            {FILTROS.map((f) => (
              <Pressable key={f ?? 'todas'} onPress={() => setFiltro(f)} style={[e.filtro, filtro === f && e.filtroActivo]}>
                <Text style={[e.textoFiltro, filtro === f && { color: '#fff' }]}>{f ? ETIQUETA_ENTREGA[f] : 'Todas'}</Text>
              </Pressable>
            ))}
          </View>
        </View>
      }
      ListEmptyComponent={
        lista === null ? <ActivityIndicator style={{ marginTop: 30 }} color={Colores.primario} /> : (
          <View style={e.vacio}>
            <Ionicons name="time-outline" size={46} color={Colores.borde} />
            <Text style={e.textoVacio}>Todavía no hay entregas{filtro ? ' con ese estado' : ''}.</Text>
            <Text style={e.ayuda}>Manda el robot a un punto desde la pestaña Mapa y aquí aparece.</Text>
          </View>
        )
      }
      ItemSeparatorComponent={() => <View style={{ height: 8 }} />}
      renderItem={({ item }) => (
        <Pressable style={e.fila} onPress={() => router.push(`/historial/${item.id}`)}>
          <View style={{ flex: 1 }}>
            <Text style={e.destino}>{item.punto ?? `Punto (${item.destino.x.toFixed(2)}, ${item.destino.y.toFixed(2)}) m`}</Text>
            <Text style={e.suave}>{fecha(item.fechaInicio)} · {formatoDuracion(item.duracionSegundos)}</Text>
            {(item.totalObjetos > 0 || item.totalAlertas > 0) && (
              <Text style={e.suave}>{item.totalObjetos} objetos · {item.totalAlertas} alertas</Text>
            )}
          </View>
          <ChipEstado estado={item.estado} />
          <Ionicons name="chevron-forward" size={18} color={Colores.textoSuave} />
        </Pressable>
      )}
    />
  );
}

function Cifra({ valor, etiqueta, color = Colores.texto }: { valor: number | string; etiqueta: string; color?: string }) {
  return (
    <View style={{ flex: 1, alignItems: 'center' }}>
      <Text style={[e.cifra, { color }]}>{valor}</Text>
      <Text style={e.etiquetaCifra}>{etiqueta}</Text>
    </View>
  );
}

const e = StyleSheet.create({
  resumen: {
    flexDirection: 'row', backgroundColor: '#fff', borderRadius: 14, paddingVertical: 14,
    borderWidth: 1, borderColor: '#ECE7DF', marginBottom: 10,
  },
  cifra: { fontSize: 20, fontWeight: '800' },
  etiquetaCifra: { fontSize: 12, color: Colores.textoSuave, marginTop: 2 },
  filtros: { flexDirection: 'row', flexWrap: 'wrap', gap: 6, marginBottom: 10 },
  filtro: { paddingHorizontal: 12, paddingVertical: 7, borderRadius: 16, backgroundColor: Colores.primarioSuave },
  filtroActivo: { backgroundColor: Colores.primario },
  textoFiltro: { color: Colores.primarioOscuro, fontWeight: '600', fontSize: 13 },
  fila: {
    flexDirection: 'row', alignItems: 'center', gap: 8, backgroundColor: '#fff', padding: 14,
    borderRadius: 12, borderWidth: 1, borderColor: '#ECE7DF',
  },
  destino: { fontSize: 15, fontWeight: '700', color: Colores.texto },
  suave: { fontSize: 13, color: Colores.textoSuave, marginTop: 2 },
  analisis: {
    flexDirection: 'row', alignItems: 'center', gap: 10, backgroundColor: Colores.primarioSuave, padding: 14,
    borderRadius: 12, borderWidth: 1, borderColor: '#F6C7A6', marginBottom: 10,
  },
  vacio: { alignItems: 'center', marginTop: 40, gap: 6, paddingHorizontal: 30 },
  textoVacio: { fontSize: 16, color: Colores.textoSuave },
  ayuda: { fontSize: 13, color: Colores.textoSuave, textAlign: 'center' },
});
