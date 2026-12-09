import { StyleSheet, View } from 'react-native';
import { Tabs } from 'expo-router';
import { Ionicons } from '@expo/vector-icons';
import { useRobot } from '@/features/robot/RobotContext';
import { BotonParo } from '@/shared/components/BarraRobot';
import { COLOR_SECCION, Colores, ENCABEZADO, Sombra } from '@/constants/Theme';

type NombreIcono = keyof typeof Ionicons.glyphMap;

// El icono de la pestaña activa va relleno y sobre una píldora del color de su sección
const icono = (activo: NombreIcono, inactivo: NombreIcono, color: string) => ({ focused }: { focused: boolean }) => (
  <View style={[e.pildora, focused && { backgroundColor: color }]}>
    <Ionicons name={focused ? activo : inactivo} size={21} color={focused ? '#fff' : Colores.textoSuave} />
  </View>
);

export default function TabsLayout() {
  const { sinLeer, marcarAlertasLeidas } = useRobot();
  return (
    <Tabs
      screenOptions={{
        ...ENCABEZADO,
        sceneStyle: { backgroundColor: Colores.fondo },
        headerRight: () => <BotonParo />,
        tabBarActiveTintColor: Colores.texto,
        tabBarInactiveTintColor: Colores.textoSuave,
        tabBarLabelStyle: { fontSize: 11, fontWeight: '700' },
        tabBarStyle: e.barra,
        tabBarItemStyle: { paddingTop: 2 },
        tabBarBadgeStyle: { backgroundColor: Colores.peligro, color: '#fff', fontWeight: '800' },
      }}
    >
      <Tabs.Screen name="mapa" options={{ title: 'Mapa', tabBarIcon: icono('map', 'map-outline', COLOR_SECCION.mapa) }} />
      <Tabs.Screen name="robot" options={{ title: 'Robot', tabBarIcon: icono('hardware-chip', 'hardware-chip-outline', COLOR_SECCION.robot) }} />
      <Tabs.Screen
        name="alertas"
        options={{ title: 'Alertas', tabBarIcon: icono('notifications', 'notifications-outline', COLOR_SECCION.alertas), tabBarBadge: sinLeer > 0 ? sinLeer : undefined }}
        listeners={{ focus: marcarAlertasLeidas }}
      />
      <Tabs.Screen name="historial" options={{ title: 'Historial', headerShown: false, tabBarIcon: icono('time', 'time-outline', COLOR_SECCION.historial) }} />
      <Tabs.Screen name="perfil" options={{ title: 'Perfil', tabBarIcon: icono('person-circle', 'person-circle-outline', COLOR_SECCION.perfil) }} />
    </Tabs>
  );
}

const e = StyleSheet.create({
  barra: {
    height: 72, paddingTop: 6, paddingBottom: 10, backgroundColor: Colores.tarjeta,
    borderTopWidth: 0, borderTopLeftRadius: 28, borderTopRightRadius: 28, ...Sombra.media,
  },
  pildora: { width: 52, height: 30, borderRadius: 15, alignItems: 'center', justifyContent: 'center' },
});
