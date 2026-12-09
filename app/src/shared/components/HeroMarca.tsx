import { StyleSheet, Text, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { HuecosQueso } from '@/shared/components/HuecosQueso';
import { RatonCara } from '@/shared/components/Raton';
import { Colores } from '@/constants/Theme';

/** Cabecera de marca: queso con huecos, el ratoncito y el nombre de la app. */
export function HeroMarca({ subtitulo }: { subtitulo: string }) {
  const { top } = useSafeAreaInsets();
  return (
    <View style={[e.hero, { paddingTop: top + 18 }]}>
      <HuecosQueso diseno="hero" opacidad={0.35} />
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
