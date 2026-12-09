import { StyleSheet, View } from 'react-native';
import { Tabs } from 'expo-router';
import { Ionicons } from '@expo/vector-icons';
import { useRobot } from '@/features/robot/RobotContext';
import { BotonParo } from '@/shared/components/BarraRobot';
import { Colores, ENCABEZADO, Sombra } from '@/constants/Theme';

type NombreIcono = keyof typeof Ionicons.glyphMap;

// El icono de la pestaña activa va relleno y sobre una píldora amarilla
const icono = (activo: NombreIcono, inactivo: NombreIcono) => ({ focused }: { focused: boolean }) => (
  <View style={[e.pildora, focused && e.pildoraActiva]}>
    <Ionicons name={focused ? activo : inactivo} size={21} color={focused ? Colores.sobrePrimario : Colores.textoSuave} />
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
      <Tabs.Screen name="mapa" options={{ title: 'Mapa', tabBarIcon: icono('map', 'map-outline') }} />
      <Tabs.Screen name="puntos" options={{ title: 'Puntos', headerShown: false, tabBarIcon: icono('bookmark', 'bookmark-outline') }} />
      <Tabs.Screen name="robot" options={{ title: 'Robot', tabBarIcon: icono('hardware-chip', 'hardware-chip-outline') }} />
      <Tabs.Screen
        name="alertas"
        options={{ title: 'Alertas', tabBarIcon: icono('notifications', 'notifications-outline'), tabBarBadge: sinLeer > 0 ? sinLeer : undefined }}
        listeners={{ focus: marcarAlertasLeidas }}
      />
      <Tabs.Screen name="historial" options={{ title: 'Historial', headerShown: false, tabBarIcon: icono('time', 'time-outline') }} />
      <Tabs.Screen name="perfil" options={{ title: 'Perfil', tabBarIcon: icono('person-circle', 'person-circle-outline') }} />
    </Tabs>
  );
}

const e = StyleSheet.create({
  barra: {
    height: 72, paddingTop: 6, paddingBottom: 10, backgroundColor: Colores.tarjeta,
    borderTopWidth: 0, borderTopLeftRadius: 28, borderTopRightRadius: 28, ...Sombra.media,
  },
  pildora: { width: 52, height: 30, borderRadius: 15, alignItems: 'center', justifyContent: 'center' },
  pildoraActiva: { backgroundColor: Colores.primario },
});
