import { Stack } from 'expo-router';
import { FondoEncabezado } from '@/shared/components/HuecosQueso';
import { BotonParo } from '@/shared/components/BarraRobot';
import { ENCABEZADO } from '@/constants/Theme';

export default function HistorialLayout() {
  return (
    <Stack screenOptions={{
      ...ENCABEZADO,
        headerBackground: () => <FondoEncabezado />,
      headerRight: () => <BotonParo />,
    }}>
      <Stack.Screen name="index" options={{ title: 'Historial de entregas' }} />
      <Stack.Screen name="[id]" options={{ title: 'Detalle de la entrega' }} />
      <Stack.Screen name="analisis" options={{ title: 'Análisis de datos' }} />
    </Stack>
  );
}
