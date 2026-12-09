import { useCallback, useState } from 'react';
import { ActivityIndicator, ScrollView, StyleSheet, Text, View } from 'react-native';
import { useFocusEffect, useLocalSearchParams } from 'expo-router';
import { Ionicons } from '@expo/vector-icons';
import { useCuarto } from '@/features/cuarto/CuartoContext';
import { useEntregas } from '@/features/entregas/EntregasContext';
import type { EntregaDetalle } from '@/features/entregas/entregasApi';
import { formatoDuracion } from '@/features/entregas/seguimiento';
import { MapaCuarto } from '@/shared/components/MapaCuarto';
import { ChipEstado } from '@/shared/components/ChipEstado';
import { Aviso, Tarjeta } from '@/shared/components/Ui';
import { Colores } from '@/constants/Theme';

const fecha = (t: string | null) => (t ? new Date(t).toLocaleString('es-MX', { dateStyle: 'medium', timeStyle: 'medium' }) : '—');
const hora = (t: string) => new Date(t).toLocaleTimeString('es-MX', { hour: '2-digit', minute: '2-digit', second: '2-digit' });

export default function DetalleEntrega() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const { cuarto } = useCuarto();
  const { detalle, activa } = useEntregas();
  const [d, setD] = useState<EntregaDetalle | null>(null);
  const [error, setError] = useState<string | null>(null);

  useFocusEffect(useCallback(() => {
    detalle(Number(id)).then(setD).catch((e: Error) => setError(e.message));
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [id, activa]));

  if (error && !d) return <View style={{ padding: 16 }}><Aviso texto={error} /></View>;
  if (!d) return <ActivityIndicator style={{ marginTop: 40 }} color={Colores.primario} />;

  const { entrega, objetos, alertas } = d;
  return (
    <ScrollView contentContainerStyle={{ padding: 16, paddingBottom: 32 }}>
      <Tarjeta>
        <View style={e.cabecera}>
          <Text style={e.titulo}>Entrega #{entrega.id}</Text>
          <ChipEstado estado={entrega.estado} />
        </View>
        <Dato etiqueta="Destino" valor={entrega.punto
          ? `${entrega.punto} · x ${entrega.destino.x.toFixed(2)} m, y ${entrega.destino.y.toFixed(2)} m`
          : `x ${entrega.destino.x.toFixed(2)} m, y ${entrega.destino.y.toFixed(2)} m (desde la base)`} />
        <Dato etiqueta="Salió" valor={fecha(entrega.fechaInicio)} />
        <Dato etiqueta="Terminó" valor={fecha(entrega.fechaFin)} />
        <Dato etiqueta="Duración" valor={formatoDuracion(entrega.duracionSegundos)} />
      </Tarjeta>

      <View style={{ marginTop: 12 }}>
        <MapaCuarto
          cuarto={cuarto}
          seleccionado={entrega.destino}
          objetos={objetos.map((o) => ({ id: o.id, x: o.x, y: o.y, w: o.ancho, h: o.alto }))}
          altoMax={260}
        />
      </View>

      <Text style={e.seccion}>Objetos en el camino ({objetos.length})</Text>
      {objetos.length === 0
        ? <Text style={e.suave}>El robot no encontró objetos en esta entrega.</Text>
        : objetos.map((o) => (
          <View key={o.id} style={e.fila}>
            <Ionicons name="cube-outline" size={20} color={Colores.objeto} />
            <Text style={e.texto}>({o.x.toFixed(2)}, {o.y.toFixed(2)}) m · {o.ancho} × {o.alto} m</Text>
            <Text style={e.suave}>{hora(o.fechaDeteccion)}</Text>
          </View>
        ))}

      <Text style={e.seccion}>Alertas ({alertas.length})</Text>
      {alertas.length === 0
        ? <Text style={e.suave}>Sin alertas en esta entrega.</Text>
        : alertas.map((a) => (
          <View key={a.id} style={e.fila}>
            <Ionicons name={a.atendida ? 'checkmark-circle' : 'warning'} size={20} color={a.atendida ? Colores.exito : Colores.peligro} />
            <Text style={e.texto}>{a.descripcion}</Text>
            <Text style={e.suave}>{hora(a.fecha)}</Text>
          </View>
        ))}
    </ScrollView>
  );
}

function Dato({ etiqueta, valor }: { etiqueta: string; valor: string }) {
  return (
    <View style={e.dato}>
      <Text style={e.etiqueta}>{etiqueta}</Text>
      <Text style={e.valor}>{valor}</Text>
    </View>
  );
}

const e = StyleSheet.create({
  cabecera: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', marginBottom: 8 },
  titulo: { fontSize: 22, fontWeight: '800', color: Colores.texto },
  dato: { paddingVertical: 8, borderTopWidth: 1, borderColor: Colores.borde },
  etiqueta: { fontSize: 13, color: Colores.textoSuave },
  valor: { fontSize: 16, color: Colores.texto, marginTop: 2 },
  seccion: { fontSize: 13, fontWeight: '800', color: Colores.textoSuave, letterSpacing: 0.8, textTransform: 'uppercase', marginTop: 22, marginBottom: 10 },
  fila: {
    flexDirection: 'row', alignItems: 'center', gap: 10, backgroundColor: Colores.tarjeta, padding: 14,
    borderRadius: 18, marginBottom: 8,
  },
  texto: { flex: 1, fontSize: 14, color: Colores.texto },
  suave: { fontSize: 13, color: Colores.textoSuave },
});
