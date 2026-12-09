import { Stack } from 'expo-router';
import { BotonParo } from '@/shared/components/BarraRobot';
import { ENCABEZADO } from '@/constants/Theme';

export default function PuntosLayout() {
  return (
    <Stack screenOptions={{
      ...ENCABEZADO,
      headerRight: () => <BotonParo />,
    }}>
      <Stack.Screen name="index" options={{ title: 'Puntos guardados' }} />
      <Stack.Screen name="[id]" options={{ title: 'Detalle del punto' }} />
      <Stack.Screen name="formulario" options={{ title: 'Punto' }} />
    </Stack>
  );
}
