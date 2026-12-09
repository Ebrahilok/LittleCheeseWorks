import { useCallback, useState } from 'react';
import { HuecosQueso } from '@/shared/components/HuecosQueso';
import { ActivityIndicator, FlatList, Pressable, RefreshControl, ScrollView, StyleSheet, Text, View } from 'react-native';
import { router, useFocusEffect } from 'expo-router';
import { Ionicons } from '@expo/vector-icons';
import { useEntregas } from '@/features/entregas/EntregasContext';
import type { Entrega, Resumen } from '@/features/entregas/entregasApi';
import { ETIQUETA_ENTREGA, formatoDuracion } from '@/features/entregas/seguimiento';
import type { EstadoEntrega } from '@/features/entregas/seguimiento';
import { Aviso } from '@/shared/components/Ui';
import { ChipEstado } from '@/shared/components/ChipEstado';
import { Colores, Radios, Sombra } from '@/constants/Theme';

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
      contentContainerStyle={{ padding: 16, paddingBottom: 36 }}
      refreshControl={<RefreshControl refreshing={cargando} onRefresh={cargar} />}
      ListHeaderComponent={
        <View>
          {(error || errorRegistro) && <Aviso texto={error ?? errorRegistro!} />}
          <Pressable style={e.analisis} onPress={() => router.push('/historial/analisis')}>
            <HuecosQueso diseno="tarjeta" color={Colores.primario} opacidad={0.16} />
            <View style={e.iconoIA}><Ionicons name="sparkles" size={20} color={Colores.sobrePrimario} /></View>
            <View style={{ flex: 1 }}>
              <Text style={[e.destino, { color: '#fff' }]}>Análisis con IA</Text>
              <Text style={[e.suave, { color: '#CFC9BB' }]}>Patrones, zonas con fallas y recomendaciones</Text>
            </View>
            <Ionicons name="chevron-forward" size={18} color="#CFC9BB" />
          </Pressable>
          {totales && (
            <View style={e.resumen}>
              <Cifra valor={totales.total} etiqueta="Entregas" />
              <Cifra valor={totales.entregadas} etiqueta="Entregadas" color={Colores.exito} />
              <Cifra valor={totales.canceladas + totales.fallidas} etiqueta="Sin terminar" color={Colores.peligro} />
              <Cifra valor={formatoDuracion(totales.promedioSegundos)} etiqueta="Promedio" />
            </View>
          )}
          <ScrollView horizontal showsHorizontalScrollIndicator={false} style={e.filtrosFuera} contentContainerStyle={e.filtros}>
            {FILTROS.map((f) => (
              <Pressable key={f ?? 'todas'} onPress={() => setFiltro(f)} style={[e.filtro, filtro === f && e.filtroActivo]}>
                <Text style={[e.textoFiltro, filtro === f && { color: Colores.sobrePrimario }]}>{f ? ETIQUETA_ENTREGA[f] : 'Todas'}</Text>
              </Pressable>
            ))}
          </ScrollView>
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
      ItemSeparatorComponent={() => <View style={{ height: 12 }} />}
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
    flexDirection: 'row', backgroundColor: Colores.tarjeta, borderRadius: Radios.tarjeta, paddingVertical: 18,
    marginBottom: 14, ...Sombra.suave,
  },
  cifra: { fontSize: 22, fontWeight: '800' },
  etiquetaCifra: { fontSize: 12, color: Colores.textoSuave, marginTop: 2 },
  filtrosFuera: { flexGrow: 0, marginHorizontal: -16, marginBottom: 14 },
  filtros: { flexDirection: 'row', gap: 8, paddingHorizontal: 16 },
  filtro: { paddingHorizontal: 14, paddingVertical: 8, borderRadius: Radios.chip, backgroundColor: Colores.tarjeta, borderWidth: 1.5, borderColor: Colores.borde },
  filtroActivo: { backgroundColor: Colores.primario, borderColor: Colores.primario },
  textoFiltro: { color: Colores.texto, fontWeight: '700', fontSize: 13 },
  fila: {
    flexDirection: 'row', alignItems: 'center', gap: 8, backgroundColor: Colores.tarjeta, padding: 16,
    borderRadius: 22, ...Sombra.suave,
  },
  destino: { fontSize: 16, fontWeight: '800', color: Colores.texto },
  suave: { fontSize: 13, color: Colores.textoSuave, marginTop: 2 },
  analisis: { overflow: 'hidden',
    flexDirection: 'row', alignItems: 'center', gap: 12, backgroundColor: Colores.tinta, padding: 16,
    borderRadius: Radios.tarjeta, marginBottom: 14,
  },
  iconoIA: { width: 40, height: 40, borderRadius: 20, backgroundColor: Colores.primario, alignItems: 'center', justifyContent: 'center' },
  vacio: { alignItems: 'center', marginTop: 40, gap: 6, paddingHorizontal: 30 },
  textoVacio: { fontSize: 16, color: Colores.textoSuave },
  ayuda: { fontSize: 13, color: Colores.textoSuave, textAlign: 'center' },
});
