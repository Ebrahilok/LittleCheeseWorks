import { Pressable, StyleSheet, Text, View } from 'react-native';
import { router } from 'expo-router';
import { Ionicons } from '@expo/vector-icons';
import { useRobot } from '@/features/robot/RobotContext';
import { distancia, esFalla, ETIQUETA_ESTADO } from '@/features/robot/modelo';
import { COLOR_ESTADO, Colores, Sombra } from '@/constants/Theme';

type Icono = keyof typeof Ionicons.glyphMap;

/** Resumen del robot con lo que sigue: un toque lleva a la pestaña Robot. */
export function EstadoRapido() {
  const r = useRobot();
  const st = r.status;

  let color: string = Colores.textoSuave;
  let icono: Icono = 'hardware-chip-outline';
  let titulo = 'Robot sin conectar';
  let detalle = 'Toca para conectarlo o usar la simulación';

  if (r.reconectando) {
    color = Colores.aviso; icono = 'sync'; titulo = 'Reconectando…'; detalle = 'Se perdió la conexión con el robot';
  } else if (r.conectado && !st.calibrado) {
    color = Colores.aviso; icono = 'locate'; titulo = 'Falta calibrar'; detalle = 'Déjalo en la base con la carga y toca para calibrar';
  } else if (r.conectado && esFalla(st.estado)) {
    color = Colores.peligro; icono = 'warning'; titulo = ETIQUETA_ESTADO[st.estado]; detalle = st.estado === 'PARO' ? 'Elige un destino para continuar' : 'Elige un destino o reinícialo';
  } else if (r.conectado) {
    color = COLOR_ESTADO[st.estado] ?? Colores.exito; icono = 'checkmark-circle'; titulo = ETIQUETA_ESTADO[st.estado];
    detalle = st.destino ? `Faltan ${distancia(st, st.destino).toFixed(2)} m al destino` : st.estado === 'PARO' ? 'Elige un destino para continuar' : 'Elige un destino en el mapa';
  }

  return (
    <Pressable onPress={() => router.navigate('/robot')} accessibilityRole="button" accessibilityLabel="Estado del robot"
      style={({ pressed }) => [e.tarjeta, pressed && { opacity: 0.85 }]}>
      <View style={[e.icono, { backgroundColor: `${color}22` }]}>
        <Ionicons name={icono} size={22} color={color} />
      </View>
      <View style={{ flex: 1 }}>
        <Text style={e.titulo} numberOfLines={1}>{titulo}</Text>
        <Text style={e.detalle} numberOfLines={1}>{detalle}</Text>
      </View>
      <Ionicons name="chevron-forward" size={18} color={Colores.textoSuave} />
    </Pressable>
  );
}

const e = StyleSheet.create({
  tarjeta: {
    flexDirection: 'row', alignItems: 'center', gap: 12, backgroundColor: Colores.tarjeta,
    borderRadius: 22, padding: 12, marginBottom: 14, ...Sombra.suave,
  },
  icono: { width: 44, height: 44, borderRadius: 22, alignItems: 'center', justifyContent: 'center' },
  titulo: { fontSize: 16, fontWeight: '800', color: Colores.texto },
  detalle: { fontSize: 13, color: Colores.textoSuave, marginTop: 2 },
});
