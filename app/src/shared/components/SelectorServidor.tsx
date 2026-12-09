import { useState } from 'react';
import { Pressable, StyleSheet, Text } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { CampoTexto } from '@/shared/components/Ui';
import { Colores } from '@/constants/Theme';

/**
 * "Servidor: …" que se despliega para escribir la dirección de la API.
 * Lo usan el login y el registro; la pantalla guarda el valor con guardarServidor() antes de llamar a la API.
 */
export function SelectorServidor({ valor, onCambiar }: { valor: string; onCambiar: (url: string) => void }) {
  const [abierto, setAbierto] = useState(false);
  return (
    <>
      <Pressable onPress={() => setAbierto((v) => !v)} style={e.fila} accessibilityRole="button"
        accessibilityLabel="Cambiar la dirección del servidor">
        <Ionicons name={abierto ? 'chevron-down' : 'chevron-forward'} size={16} color={Colores.textoSuave} />
        <Text style={e.texto}>Servidor: {valor}</Text>
      </Pressable>
      {abierto && (
        <CampoTexto etiqueta="Dirección de la API" value={valor} onChangeText={onCambiar}
          autoCapitalize="none" autoCorrect={false} keyboardType="url"
          ayuda="IP de la computadora donde corre la API, por ejemplo http://192.168.1.70:5150" />
      )}
    </>
  );
}

const e = StyleSheet.create({
  fila: { flexDirection: 'row', alignItems: 'center', gap: 4, paddingVertical: 8, marginBottom: 4 },
  texto: { color: Colores.textoSuave, fontSize: 13, flex: 1 },
});
