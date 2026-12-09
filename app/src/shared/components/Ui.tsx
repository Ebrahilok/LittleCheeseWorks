import { useState } from 'react';
import { ActivityIndicator, Pressable, StyleSheet, Text, TextInput, View } from 'react-native';
import type { ReactNode } from 'react';
import type { StyleProp, TextInputProps, ViewStyle } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { Colores, Radios, Sombra } from '@/constants/Theme';

type Variante = 'primario' | 'oscuro' | 'contorno' | 'peligro' | 'texto';

interface BotonProps {
  titulo: string;
  onPress: () => void;
  variante?: Variante;
  icono?: keyof typeof Ionicons.glyphMap;
  deshabilitado?: boolean;
  cargando?: boolean;
  estilo?: StyleProp<ViewStyle>;
}

const FONDO: Record<Variante, ViewStyle> = {
  primario: { backgroundColor: Colores.primario, borderBottomWidth: 4, borderBottomColor: Colores.quesoProfundo, ...Sombra.suave },
  oscuro: { backgroundColor: Colores.tinta, borderBottomWidth: 4, borderBottomColor: '#1E1508' },
  peligro: { backgroundColor: Colores.peligro },
  contorno: { backgroundColor: Colores.tarjeta, borderWidth: 2, borderColor: Colores.borde },
  texto: { backgroundColor: 'transparent', minHeight: 44 },
};
const TEXTO: Record<Variante, string> = {
  primario: Colores.sobrePrimario,
  oscuro: '#FFFFFF',
  peligro: '#FFFFFF',
  contorno: Colores.texto,
  texto: Colores.primarioOscuro,
};

/** Botón en forma de píldora. "primario" es el amarillo queso: uno por pantalla. */
export function BotonAccion({ titulo, onPress, variante = 'primario', icono, deshabilitado, cargando, estilo }: BotonProps) {
  const inactivo = deshabilitado || cargando;
  const color = TEXTO[variante];
  const apagado = inactivo && !cargando && (variante === 'primario' || variante === 'oscuro' || variante === 'peligro');
  return (
    <Pressable
      accessibilityRole="button"
      onPress={onPress}
      disabled={inactivo}
      style={({ pressed }) => [
        e.boton,
        FONDO[variante],
        pressed && { transform: [{ scale: 0.97 }], opacity: 0.9 },
        inactivo && (variante === 'primario' || variante === 'oscuro' || variante === 'peligro' ? e.apagado : { opacity: 0.45 }),
        estilo,
      ]}
    >
      {cargando ? <ActivityIndicator color={color} /> : (
        <>
          {icono && <Ionicons name={icono} size={19} color={apagado ? '#A39878' : variante === 'contorno' ? Colores.primarioOscuro : color} />}
          <Text style={[e.textoBoton, { color: apagado ? '#A39878' : color }]}>{titulo}</Text>
        </>
      )}
    </Pressable>
  );
}

interface CampoProps extends TextInputProps {
  etiqueta: string;
  error?: string | null;
  ayuda?: string;
}

export function CampoTexto({ etiqueta, error, ayuda, style, onFocus, onBlur, ...props }: CampoProps) {
  const [enfocado, setEnfocado] = useState(false);
  return (
    <View style={e.campo}>
      <Text style={e.etiqueta}>{etiqueta}</Text>
      <TextInput
        placeholderTextColor="#A39D90"
        style={[
          e.input,
          enfocado && { borderColor: Colores.primario, backgroundColor: '#FFFFFF' },
          error ? { borderColor: Colores.peligro } : null,
          style,
        ]}
        onFocus={(ev) => { setEnfocado(true); onFocus?.(ev); }}
        onBlur={(ev) => { setEnfocado(false); onBlur?.(ev); }}
        {...props}
      />
      {error ? <Text style={e.error}>{error}</Text> : ayuda ? <Text style={e.ayuda}>{ayuda}</Text> : null}
    </View>
  );
}

export function Tarjeta({ children, estilo }: { children: ReactNode; estilo?: StyleProp<ViewStyle> }) {
  return <View style={[e.tarjeta, estilo]}>{children}</View>;
}

/** Encabezado pequeño de sección dentro de una pantalla. */
export function Seccion({ titulo, derecha }: { titulo: string; derecha?: ReactNode }) {
  return (
    <View style={e.seccion}>
      <Text style={e.textoSeccion}>{titulo}</Text>
      {derecha}
    </View>
  );
}

export function Aviso({ texto, tipo = 'error' }: { texto: string; tipo?: 'error' | 'info' }) {
  const error = tipo === 'error';
  return (
    <View style={[e.aviso, !error && { backgroundColor: Colores.primarioSuave }]}>
      <Ionicons name={error ? 'alert-circle' : 'information-circle'} size={20}
        color={error ? Colores.peligro : Colores.primarioOscuro} />
      <Text style={[e.textoAviso, !error && { color: Colores.texto }]}>{texto}</Text>
    </View>
  );
}

const e = StyleSheet.create({
  boton: {
    minHeight: 56, borderRadius: Radios.boton, paddingHorizontal: 22, flexDirection: 'row',
    alignItems: 'center', justifyContent: 'center', gap: 8,
  },
  textoBoton: { fontSize: 16, fontWeight: '800', letterSpacing: 0.2 },
  apagado: { backgroundColor: '#EFE6C8', borderBottomColor: '#E2D6AE', shadowOpacity: 0, elevation: 0 },
  campo: { marginBottom: 14 },
  etiqueta: { fontSize: 13, fontWeight: '700', color: Colores.textoSuave, marginBottom: 6, marginLeft: 4, letterSpacing: 0.3 },
  input: {
    minHeight: 54, borderWidth: 1.5, borderColor: Colores.borde, borderRadius: Radios.campo,
    paddingHorizontal: 16, fontSize: 16, backgroundColor: Colores.tarjeta, color: Colores.texto,
  },
  error: { color: Colores.peligro, fontSize: 13, marginTop: 5, marginLeft: 4 },
  ayuda: { color: Colores.textoSuave, fontSize: 13, marginTop: 5, marginLeft: 4 },
  tarjeta: { backgroundColor: Colores.tarjeta, borderRadius: Radios.tarjeta, padding: 18, ...Sombra.suave },
  seccion: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', marginTop: 22, marginBottom: 10, marginHorizontal: 4 },
  textoSeccion: { fontSize: 13, fontWeight: '800', color: Colores.textoSuave, letterSpacing: 0.8, textTransform: 'uppercase' },
  aviso: {
    flexDirection: 'row', gap: 10, alignItems: 'flex-start', padding: 14, borderRadius: 18,
    backgroundColor: Colores.peligroSuave, marginBottom: 12,
  },
  textoAviso: { flex: 1, color: Colores.peligro, fontSize: 14, lineHeight: 20 },
});
