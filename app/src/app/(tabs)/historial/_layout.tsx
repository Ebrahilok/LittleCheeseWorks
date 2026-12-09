import { Stack } from 'expo-router';
import { BotonParo } from '@/shared/components/BarraRobot';
import { Colores } from '@/constants/Theme';

export default function HistorialLayout() {
  return (
    <Stack screenOptions={{
      headerTitleStyle: { fontWeight: '700' },
      headerRight: () => <BotonParo />,
      contentStyle: { backgroundColor: Colores.fondo },
    }}>
      <Stack.Screen name="index" options={{ title: 'Historial de entregas' }} />
      <Stack.Screen name="[id]" options={{ title: 'Detalle de la entrega' }} />
      <Stack.Screen name="analisis" options={{ title: 'Análisis de datos' }} />
    </Stack>
  );
}
