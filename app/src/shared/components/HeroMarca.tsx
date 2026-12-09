import { StyleSheet, Text, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { RatonCara } from '@/shared/components/Raton';
import { Colores } from '@/constants/Theme';

// Huecos del queso: posición (% del ancho, px desde arriba) y diámetro
const HUECOS = [
  { l: '6%', t: 40, d: 46 }, { l: '78%', t: 24, d: 64 }, { l: '88%', t: 150, d: 34 },
  { l: '-4%', t: 150, d: 70 }, { l: '60%', t: 190, d: 26 }, { l: '30%', t: 14, d: 22 },
];

/** Cabecera de marca: queso con huecos, el ratoncito y el nombre de la app. */
export function HeroMarca({ subtitulo }: { subtitulo: string }) {
  const { top } = useSafeAreaInsets();
  return (
    <View style={[e.hero, { paddingTop: top + 18 }]}>
      {HUECOS.map((h, i) => (
        <View key={i} style={{ position: 'absolute', left: h.l as `${number}%`, top: h.t, width: h.d, height: h.d, borderRadius: h.d / 2, backgroundColor: Colores.quesoProfundo, opacity: 0.35 }} />
      ))}
      <View style={e.raton}><RatonCara tamano={118} /></View>
      <Text style={e.titulo}>El Pequeño Queso Trabaja</Text>
      <Text style={e.subtitulo}>{subtitulo}</Text>
    </View>
  );
}

const e = StyleSheet.create({
  hero: {
    backgroundColor: Colores.primario, alignItems: 'center', paddingBottom: 30, paddingHorizontal: 24,
    borderBottomLeftRadius: 44, borderBottomRightRadius: 44, overflow: 'hidden',
  },
  raton: {
    width: 138, height: 138, borderRadius: 69, backgroundColor: '#FFE08A', alignItems: 'center', justifyContent: 'center',
    borderWidth: 4, borderColor: '#FFF7DE',
  },
  titulo: { fontSize: 27, fontWeight: '900', color: Colores.tinta, marginTop: 16, textAlign: 'center', letterSpacing: -0.5 },
  subtitulo: { fontSize: 15, color: Colores.tinta, opacity: 0.8, marginTop: 4, textAlign: 'center', fontWeight: '600' },
});
