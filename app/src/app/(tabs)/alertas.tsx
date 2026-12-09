import { useCallback, useState } from 'react';
import { RatonCara } from '@/shared/components/Raton';
import { FlatList, Pressable, RefreshControl, StyleSheet, Text, View } from 'react-native';
import { router, useFocusEffect } from 'expo-router';
import { Ionicons } from '@expo/vector-icons';
import { useEntregas } from '@/features/entregas/EntregasContext';
import type { AlertaVista } from '@/features/entregas/EntregasContext';
import { EVENTOS } from '@/features/robot/modelo';
import { Aviso, BotonAccion } from '@/shared/components/Ui';
import { Colores, Radios, Sombra } from '@/constants/Theme';

type Icono = keyof typeof Ionicons.glyphMap;

// Las fallas van en rojo; las detecciones de objetos solo informan
function apariencia(codigo: string): [Icono, string] {
  switch (codigo) {
    case EVENTOS.objetoDetectado: return ['scan', '#546E7A'];
    case EVENTOS.bateriaBaja: return ['battery-dead', Colores.aviso];
    case EVENTOS.conexionPerdida: return ['cloud-offline', Colores.peligro];
    case EVENTOS.obstaculoProlongado: return ['hand-left', Colores.peligro];
    case EVENTOS.ubicacionPerdida: return ['navigate-circle', Colores.peligro];
    default: return ['warning', Colores.peligro];
  }
}

const hora = (t: number) => new Date(t).toLocaleString('es-MX', {
  day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit', second: '2-digit',
});

export default function Alertas() {
  const { alertas, recargarAlertas, atender, atenderTodas, errorRegistro } = useEntregas();
  const [verAtendidas, setVerAtendidas] = useState(false);
  const [cargando, setCargando] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const recargar = useCallback(async () => {
    setCargando(true);
    await recargarAlertas();
    setCargando(false);
  }, [recargarAlertas]);

  useFocusEffect(useCallback(() => { void recargar(); }, [recargar]));

  const intentar = async (f: () => Promise<void>) => {
    setError(null);
    try {
      await f();
    } catch (e) {
      setError((e as Error).message);
    }
  };

  const pendientes = alertas.filter((a) => !a.atendida);
  const visibles = verAtendidas ? alertas : pendientes;

  return (
    <FlatList
      data={visibles}
      keyExtractor={(a) => a.clave}
      refreshControl={<RefreshControl refreshing={cargando} onRefresh={recargar} />}
      contentContainerStyle={visibles.length === 0 ? { flexGrow: 1 } : { paddingBottom: 28 }}
      ListHeaderComponent={
        <View style={e.cabecera}>
          {(error || errorRegistro) && <Aviso texto={error ?? errorRegistro!} />}
          <View style={e.filaCabecera}>
            <Pressable onPress={() => setVerAtendidas((v) => !v)} style={e.interruptor}>
              <Ionicons name={verAtendidas ? 'checkbox' : 'square-outline'} size={22} color={Colores.primarioOscuro} />
              <Text style={e.textoInterruptor}>Ver también las atendidas</Text>
            </Pressable>
            {pendientes.length > 0 && (
              <BotonAccion titulo="Atender todas" icono="checkmark-done" variante="texto"
                onPress={() => intentar(atenderTodas)} />
            )}
          </View>
        </View>
      }
      ListEmptyComponent={
        <View style={e.vacio}>
          <RatonCara tamano={96} conQueso={false} />
          <Text style={e.textoVacio}>{alertas.length === 0 ? 'Todo tranquilo, sin alertas.' : 'No hay alertas pendientes.'}</Text>
        </View>
      }
      ItemSeparatorComponent={() => <View style={e.separador} />}
      renderItem={({ item }) => <Fila alerta={item} onAtender={() => intentar(() => atender(item))} />}
    />
  );
}

function Fila({ alerta, onAtender }: { alerta: AlertaVista; onAtender: () => void }) {
  const [icono, color] = apariencia(alerta.codigo);
  return (
    <View style={[e.fila, alerta.atendida && { opacity: 0.55 }]}>
      <View style={[e.icono, { backgroundColor: `${color}22` }]}>
        <Ionicons name={icono} size={22} color={color} />
      </View>
      <View style={{ flex: 1 }}>
        <Text style={e.titulo}>{alerta.descripcion}</Text>
        <Text style={e.hora}>
          {hora(alerta.fecha)}
          {alerta.entregaId === null && ' · fuera de una entrega, solo en este teléfono'}
        </Text>
        {alerta.entregaId !== null && (
          <Pressable onPress={() => router.push(`/historial/${alerta.entregaId}`)}>
            <Text style={e.enlace}>Entrega #{alerta.entregaId}</Text>
          </Pressable>
        )}
      </View>
      {alerta.atendida
        ? <Ionicons name="checkmark-circle" size={22} color={Colores.exito} />
        : (
          <Pressable onPress={onAtender} style={e.botonAtender} accessibilityRole="button">
            <Text style={e.textoAtender}>Atender</Text>
          </Pressable>
        )}
    </View>
  );
}

const e = StyleSheet.create({
  cabecera: { paddingHorizontal: 16, paddingTop: 6 },
  filaCabecera: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', marginBottom: 6 },
  interruptor: { flexDirection: 'row', alignItems: 'center', gap: 6, paddingVertical: 8 },
  textoInterruptor: { color: Colores.texto, fontSize: 14 },
  vacio: { flex: 1, alignItems: 'center', justifyContent: 'center', gap: 8 },
  textoVacio: { color: Colores.textoSuave, fontSize: 16 },
  fila: {
    flexDirection: 'row', gap: 14, alignItems: 'center', padding: 14, marginHorizontal: 16,
    backgroundColor: Colores.tarjeta, borderRadius: 22, ...Sombra.suave,
  },
  icono: { width: 44, height: 44, borderRadius: 22, alignItems: 'center', justifyContent: 'center' },
  titulo: { fontSize: 15, fontWeight: '600', color: Colores.texto, lineHeight: 21 },
  hora: { fontSize: 13, color: Colores.textoSuave, marginTop: 2 },
  enlace: { fontSize: 13, color: Colores.info, fontWeight: '600', marginTop: 2 },
  botonAtender: { paddingHorizontal: 14, paddingVertical: 9, borderRadius: Radios.boton, backgroundColor: Colores.primario },
  textoAtender: { color: Colores.sobrePrimario, fontWeight: '800', fontSize: 13 },
  separador: { height: 10 },
});
