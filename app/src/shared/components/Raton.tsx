import Svg, { Circle, Ellipse, G, Line, Path } from 'react-native-svg';

const PIEL = '#DDD6CA';
const OREJA = '#F6B3C0';
const TINTA = '#3A2A12';

/** El ratoncito de la marca. Con queso entre las manos si `conQueso`. */
export function RatonCara({ tamano = 120, conQueso = true }: { tamano?: number; conQueso?: boolean }) {
  return (
    <Svg width={tamano} height={tamano} viewBox="0 0 120 120">
      {/* orejas */}
      <Circle cx={27} cy={32} r={21} fill={PIEL} />
      <Circle cx={27} cy={32} r={13} fill={OREJA} />
      <Circle cx={93} cy={32} r={21} fill={PIEL} />
      <Circle cx={93} cy={32} r={13} fill={OREJA} />
      {/* cabeza */}
      <Ellipse cx={60} cy={62} rx={40} ry={36} fill={PIEL} />
      <Ellipse cx={60} cy={70} rx={26} ry={20} fill="#F1ECE3" />
      {/* cara */}
      <Circle cx={43} cy={56} r={6} fill={TINTA} />
      <Circle cx={77} cy={56} r={6} fill={TINTA} />
      <Circle cx={45} cy={54} r={2} fill="#fff" />
      <Circle cx={79} cy={54} r={2} fill="#fff" />
      <Circle cx={31} cy={70} r={6} fill={OREJA} opacity={0.65} />
      <Circle cx={89} cy={70} r={6} fill={OREJA} opacity={0.65} />
      <Ellipse cx={60} cy={67} rx={6} ry={4.6} fill="#EE8798" />
      <Path d="M52 75 Q60 83 68 75" stroke={TINTA} strokeWidth={2.6} fill="none" strokeLinecap="round" />
      {/* bigotes */}
      <Line x1={14} y1={64} x2={34} y2={68} stroke={TINTA} strokeWidth={1.6} strokeLinecap="round" />
      <Line x1={14} y1={74} x2={34} y2={73} stroke={TINTA} strokeWidth={1.6} strokeLinecap="round" />
      <Line x1={106} y1={64} x2={86} y2={68} stroke={TINTA} strokeWidth={1.6} strokeLinecap="round" />
      <Line x1={106} y1={74} x2={86} y2={73} stroke={TINTA} strokeWidth={1.6} strokeLinecap="round" />
      {conQueso && (
        <G>
          <Path d="M66 108 L108 88 Q114 86 114 92 L114 106 Q114 112 108 112 L72 112 Q64 112 66 108 Z" fill="#FFC21A" />
          <Path d="M66 108 L108 88 Q114 86 114 92 L114 95 L66 112 Z" fill="#FFD95E" />
          <Circle cx={82} cy={104} r={3.2} fill="#E5A200" />
          <Circle cx={98} cy={101} r={2.6} fill="#E5A200" />
          <Circle cx={106} cy={107} r={2} fill="#E5A200" />
        </G>
      )}
    </Svg>
  );
}

/** El robot visto desde arriba, dibujado como ratón. Va dentro de un <Svg>; mira hacia `rumbo` (radianes). */
export function RatonArriba({ x, y, rumbo, s = 12, conCarga }: { x: number; y: number; rumbo: number; s?: number; conCarga?: boolean }) {
  return (
    <G transform={`translate(${x} ${y}) rotate(${(rumbo * 180) / Math.PI})`}>
      <Path d={`M${-s} 0 Q${-1.7 * s} ${0.8 * s} ${-2.3 * s} ${0.2 * s}`} stroke={OREJA} strokeWidth={s * 0.22} fill="none" strokeLinecap="round" />
      <Ellipse cx={0} cy={0} rx={1.05 * s} ry={0.72 * s} fill={PIEL} stroke="#B9B1A3" strokeWidth={1} />
      <Circle cx={0.35 * s} cy={-0.62 * s} r={0.34 * s} fill={PIEL} stroke="#B9B1A3" strokeWidth={1} />
      <Circle cx={0.35 * s} cy={0.62 * s} r={0.34 * s} fill={PIEL} stroke="#B9B1A3" strokeWidth={1} />
      <Circle cx={0.35 * s} cy={-0.62 * s} r={0.18 * s} fill={OREJA} />
      <Circle cx={0.35 * s} cy={0.62 * s} r={0.18 * s} fill={OREJA} />
      <Circle cx={0.85 * s} cy={-0.26 * s} r={0.1 * s} fill={TINTA} />
      <Circle cx={0.85 * s} cy={0.26 * s} r={0.1 * s} fill={TINTA} />
      <Circle cx={1.12 * s} cy={0} r={0.17 * s} fill="#EE8798" />
      {conCarga && <Circle cx={-0.3 * s} cy={0} r={0.42 * s} fill="#FFC21A" stroke="#E5A200" strokeWidth={1.5} />}
    </G>
  );
}

/** Cuñita de queso para marcar destinos dentro de un <Svg>. */
export function QuesoMarca({ x, y, color = '#FFC21A', tam = 1 }: { x: number; y: number; color?: string; tam?: number }) {
  return (
    <G transform={`translate(${x - 14 * tam} ${y - 16 * tam}) scale(${tam * 0.45})`}>
      <Path d="M6 44 L55 22 Q60 20 60 26 L60 46 Q60 52 54 52 L12 52 Q6 52 6 46 Z" fill={color} stroke="#3A2A12" strokeWidth={3} strokeLinejoin="round" />
      <Circle cx={22} cy={43} r={4.2} fill="#3A2A12" opacity={0.35} />
      <Circle cx={40} cy={39} r={3.2} fill="#3A2A12" opacity={0.35} />
    </G>
  );
}
