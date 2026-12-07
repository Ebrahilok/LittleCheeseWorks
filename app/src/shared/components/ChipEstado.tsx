import { StyleSheet, Text, View } from 'react-native';
import { ETIQUETA_ENTREGA } from '@/features/entregas/seguimiento';
import type { EstadoEntrega } from '@/features/entregas/seguimiento';
import { Colores } from '@/constants/Theme';

const COLOR: Record<EstadoEntrega, [string, string]> = {
  Pendiente: ['#ECEFF1', '#546E7A'],
  EnRuta: ['#E3F2FD', Colores.info],
  Entregada: ['#E8F5E9', Colores.exito],
  Cancelada: ['#FFF3E0', Colores.primarioOscuro],
  Fallida: [Colores.peligroSuave, Colores.peligro],
};

/** Etiqueta de color con el estado de una entrega. */
export function ChipEstado({ estado }: { estado: EstadoEntrega }) {
  const [fondo, texto] = COLOR[estado] ?? COLOR.Pendiente;
  return (
    <View style={[e.chip, { backgroundColor: fondo }]}>
      <Text style={[e.texto, { color: texto }]}>{ETIQUETA_ENTREGA[estado] ?? estado}</Text>
    </View>
  );
}

const e = StyleSheet.create({
  chip: { paddingHorizontal: 10, paddingVertical: 4, borderRadius: 12 },
  texto: { fontSize: 12, fontWeight: '700' },
});
