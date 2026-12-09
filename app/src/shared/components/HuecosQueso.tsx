import { useEffect, useRef, useState } from 'react';
import { AccessibilityInfo, Animated, Easing, StyleSheet, View } from 'react-native';
import { Colores } from '@/constants/Theme';

interface Hueco { x: string; y: number; d: number; ms: number }

// Posición (% del ancho, px desde arriba), diámetro y duración del ciclo de cada hueco
const DISENOS = {
  encabezado: [
    { x: '38%', y: 56, d: 30, ms: 3600 }, { x: '56%', y: 6, d: 20, ms: 2900 },
    { x: '64%', y: 84, d: 40, ms: 4300 }, { x: '90%', y: 12, d: 26, ms: 3300 },
  ],
  hero: [
    { x: '6%', y: 40, d: 46, ms: 4200 }, { x: '78%', y: 24, d: 64, ms: 5000 }, { x: '88%', y: 150, d: 34, ms: 3500 },
    { x: '-4%', y: 150, d: 70, ms: 4800 }, { x: '60%', y: 190, d: 26, ms: 3000 }, { x: '30%', y: 14, d: 22, ms: 3800 },
  ],
  tarjeta: [
    { x: '80%', y: -14, d: 54, ms: 4600 }, { x: '92%', y: 40, d: 28, ms: 3400 }, { x: '66%', y: 60, d: 18, ms: 3000 },
  ],
} satisfies Record<string, Hueco[]>;

function Burbuja({ h, color, opacidad, quieto }: { h: Hueco; color: string; opacidad: number; quieto: boolean }) {
  const t = useRef(new Animated.Value(0)).current;
  useEffect(() => {
    if (quieto) return;
    const ciclo = Animated.loop(Animated.sequence([
      Animated.timing(t, { toValue: 1, duration: h.ms, easing: Easing.inOut(Easing.sin), useNativeDriver: true }),
      Animated.timing(t, { toValue: 0, duration: h.ms, easing: Easing.inOut(Easing.sin), useNativeDriver: true }),
    ]));
    ciclo.start();
    return () => ciclo.stop();
  }, [t, h.ms, quieto]);

  return (
    <Animated.View style={{
      position: 'absolute', left: h.x as `${number}%`, top: h.y, width: h.d, height: h.d, borderRadius: h.d / 2,
      backgroundColor: color, opacity: opacidad,
      transform: [
        { translateY: t.interpolate({ inputRange: [0, 1], outputRange: [0, -h.d * 0.14] }) },
        { scale: t.interpolate({ inputRange: [0, 1], outputRange: [1, 1.14] }) },
      ],
    }} />
  );
}

/** Huecos de queso decorativos que respiran despacio. Se pone dentro de un contenedor con overflow oculto. */
export function HuecosQueso({ diseno, color = Colores.quesoProfundo, opacidad = 0.32 }: {
  diseno: keyof typeof DISENOS; color?: string; opacidad?: number;
}) {
  const [quieto, setQuieto] = useState(false);
  useEffect(() => {
    AccessibilityInfo.isReduceMotionEnabled().then(setQuieto).catch(() => {});
  }, []);
  return (
    <View pointerEvents="none" style={StyleSheet.absoluteFill}>
      {DISENOS[diseno].map((h, i) => <Burbuja key={i} h={h} color={color} opacidad={opacidad} quieto={quieto} />)}
    </View>
  );
}

/** Fondo de los encabezados: amarillo queso con huecos. */
export function FondoEncabezado() {
  return (
    <View style={{ flex: 1, backgroundColor: Colores.primario, overflow: 'hidden' }}>
      <HuecosQueso diseno="encabezado" />
    </View>
  );
}
