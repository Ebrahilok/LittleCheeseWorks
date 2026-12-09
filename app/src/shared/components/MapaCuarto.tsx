import { useState } from 'react';
import { Pressable, View } from 'react-native';
import type { GestureResponderEvent, LayoutChangeEvent } from 'react-native';
import Svg, { Circle, G, Line, Path, Polyline, Rect, Text as SvgText } from 'react-native-svg';
import { ajustarAlCuarto, distancia, limites } from '@/features/robot/modelo';
import type { Cuarto, ObjetoDetectado, Punto, StatusRobot } from '@/features/robot/modelo';
import { QuesoMarca, RatonArriba } from '@/shared/components/Raton';
import { Colores } from '@/constants/Theme';

interface Props {
  cuarto: Cuarto;
  status?: StatusRobot | null;
  objetos?: ObjetoDetectado[];
  puntos?: { nombre: string; x: number; y: number }[];
  recorrido?: Punto[];
  seleccionado?: Punto | null;
  onTocar?: (p: Punto) => void;
  onMantener?: (p: Punto) => void;
  /** Alto máximo en píxeles (el ancho se ajusta al espacio disponible). */
  altoMax?: number;
}

/** Vista superior del cuarto: base, puntos guardados, objetos, recorrido y robot. */
export function MapaCuarto({ cuarto, status, objetos = [], puntos = [], recorrido = [], seleccionado, onTocar, onMantener, altoMax = 520 }: Props) {
  const [anchoDisp, setAnchoDisp] = useState(0);
  const l = limites(cuarto);
  const proporcion = cuarto.largo / cuarto.ancho;
  let ancho = anchoDisp;
  let alto = ancho * proporcion;
  if (alto > altoMax) {
    alto = altoMax;
    ancho = alto / proporcion;
  }
  const escala = ancho / cuarto.ancho;
  const px = (x: number) => (x - l.minX) * escala;
  const py = (y: number) => (y - l.minY) * escala;

  // En Android/iOS el toque trae locationX/Y; en la versión web viene como offsetX/Y
  const aMetros = (e: GestureResponderEvent): Punto | null => {
    const n = e.nativeEvent as unknown as Record<string, number | undefined>;
    const lx = Number.isFinite(n.locationX) ? n.locationX! : n.offsetX;
    const ly = Number.isFinite(n.locationY) ? n.locationY! : n.offsetY;
    if (!Number.isFinite(lx) || !Number.isFinite(ly)) return null;
    return ajustarAlCuarto(cuarto, { x: l.minX + lx! / escala, y: l.minY + ly! / escala });
  };
  const alTocar = (f?: (p: Punto) => void) => (f ? (e: GestureResponderEvent) => {
    const p = aMetros(e);
    if (p) f(p);
  } : undefined);

  const lineas: number[] = [];
  for (let x = Math.ceil(l.minX); x <= l.maxX; x++) lineas.push(x);
  const lineasY: number[] = [];
  for (let y = Math.ceil(l.minY); y <= l.maxY; y++) lineasY.push(y);

  const destino = status?.destino ?? null;
  const mostrarSeleccion = seleccionado && (!destino || distancia(seleccionado, destino) > 0.01);

  return (
    <View onLayout={(e: LayoutChangeEvent) => setAnchoDisp(e.nativeEvent.layout.width)} style={{ width: '100%', alignItems: 'center' }}>
      {ancho > 0 && (
        <Pressable
          onPress={alTocar(onTocar)}
          onLongPress={alTocar(onMantener)}
          accessibilityLabel="Mapa del cuarto"
          style={{ width: ancho, height: alto }}
        >
          <Svg width={ancho} height={alto} pointerEvents="none">
            <Rect x={0} y={0} width={ancho} height={alto} fill={Colores.piso} />
            {lineas.map((x) => <Line key={`x${x}`} x1={px(x)} y1={0} x2={px(x)} y2={alto} stroke="rgba(154,91,0,0.10)" strokeWidth={1} />)}
            {lineasY.map((y) => <Line key={`y${y}`} x1={0} y1={py(y)} x2={ancho} y2={py(y)} stroke="rgba(154,91,0,0.10)" strokeWidth={1} />)}

            {/* Base: la madriguera del ratón */}
            <Path d={`M${px(-0.25)} ${py(0.22)} L${px(-0.25)} ${py(-0.02)} Q${px(0)} ${py(-0.36)} ${px(0.25)} ${py(-0.02)} L${px(0.25)} ${py(0.22)} Z`}
              fill={Colores.base} />
            <SvgText x={px(0)} y={py(0.22) + 13} fontSize={11} fontWeight="800" fill={Colores.primarioOscuro} textAnchor="middle">Base</SvgText>

            {puntos.map((p, i) => (
              <G key={`p${i}`}>
                <QuesoMarca x={px(p.x)} y={py(p.y)} color={Colores.queso} />
                <SvgText x={px(p.x)} y={py(p.y) + 17} fontSize={11} fontWeight="700" fill={Colores.texto} textAnchor="middle">{p.nombre}</SvgText>
              </G>
            ))}

            {objetos.map((o) => (
              <Rect key={`o${o.id}`} x={px(o.x - o.w / 2)} y={py(o.y - o.h / 2)} width={o.w * escala} height={o.h * escala} fill={Colores.objeto} />
            ))}

            {recorrido.length > 1 && (
              <Polyline points={recorrido.map((p) => `${px(p.x)},${py(p.y)}`).join(' ')} fill="none"
                stroke={Colores.recorrido} strokeWidth={3} strokeLinejoin="round" />
            )}

            {status && destino && (
              <>
                <Line x1={px(status.x)} y1={py(status.y)} x2={px(destino.x)} y2={py(destino.y)} stroke={Colores.primarioOscuro} strokeWidth={2.5} strokeDasharray="2 7" strokeLinecap="round" />
                <Marcador x={px(destino.x)} y={py(destino.y)} color={Colores.destino} />
              </>
            )}
            {mostrarSeleccion && <Marcador x={px(seleccionado!.x)} y={py(seleccionado!.y)} color={Colores.seleccion} r={11} />}

            {status && <RatonArriba x={px(status.x)} y={py(status.y)} rumbo={status.rumbo} s={11} conCarga={status.conCarga} />}
          </Svg>
        </Pressable>
      )}
    </View>
  );
}

/** Destino: un queso grande dentro de un aro. */
function Marcador({ x, y, color, r = 9 }: { x: number; y: number; color: string; r?: number }) {
  return (
    <G>
      <Circle cx={x} cy={y} r={r + 9} fill={color} opacity={0.18} />
      <Circle cx={x} cy={y} r={r + 9} fill="none" stroke={color} strokeWidth={2.5} strokeDasharray="5 4" />
      <QuesoMarca x={x} y={y} tam={1.5} />
    </G>
  );
}
