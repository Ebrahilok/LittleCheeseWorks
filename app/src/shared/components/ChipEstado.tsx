import { StyleSheet, Text, View } from 'react-native';
import { ETIQUETA_ENTREGA } from '@/features/entregas/seguimiento';
import type { EstadoEntrega } from '@/features/entregas/seguimiento';
import { Colores } from '@/constants/Theme';

const COLOR: Record<EstadoEntrega, [string, string]> = {
  Pendiente: ['#EEF0F3', '#5E6673'],
  EnRuta: [Colores.infoSuave, Colores.info],
  Entregada: [Colores.exitoSuave, Colores.exito],
  Cancelada: [Colores.avisoSuave, '#B36500'],
  Fallida: [Colores.peligroSuave, Colores.peligro],
};

/** Etiqueta de color con el estado de una entrega. */
export function ChipEstado({ estado }: { estado: EstadoEntrega }) {
  const [fondo, texto] = COLOR[estado] ?? COLOR.Pendiente;
  return (
    <View style={[e.chip, { backgroundColor: fondo }]}>
      <View style={[e.punto, { backgroundColor: texto }]} />
      <Text style={[e.texto, { color: texto }]}>{ETIQUETA_ENTREGA[estado] ?? estado}</Text>
    </View>
  );
}

const e = StyleSheet.create({
  chip: { flexDirection: 'row', alignItems: 'center', gap: 6, paddingHorizontal: 11, paddingVertical: 5, borderRadius: 999 },
  punto: { width: 6, height: 6, borderRadius: 3 },
  texto: { fontSize: 12, fontWeight: '700' },
});
