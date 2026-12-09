import Svg, { Circle, Path } from 'react-native-svg';

/** Cuña de queso con huecos: la marca de la app. */
export function LogoQueso({ tamano = 64 }: { tamano?: number }) {
  return (
    <Svg width={tamano} height={tamano} viewBox="0 -2 64 64">
      <Path d="M6 44 L55 22 Q60 20 60 26 L60 46 Q60 52 54 52 L12 52 Q6 52 6 46 Z" fill="#FFC21A" />
      <Path d="M6 44 L55 22 Q60 20 60 26 L60 31 L6 49 Z" fill="#FFD95E" />
      <Circle cx={22} cy={43} r={4.2} fill="#E5A200" />
      <Circle cx={39} cy={39} r={3.2} fill="#E5A200" />
      <Circle cx={50} cy={44} r={2.8} fill="#E5A200" />
      <Circle cx={33} cy={47} r={2} fill="#E5A200" />
    </Svg>
  );
}
