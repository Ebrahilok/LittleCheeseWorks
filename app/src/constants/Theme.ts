// Paleta "queso y ratón": amarillo queso en encabezados y acciones, marrón de corteza
// para texto y superficies oscuras, crema de fondo y gris-rosa del ratoncito.
export const Colores = {
  primario: '#FFC21A',          // amarillo queso: acción principal
  primarioOscuro: '#9A5B00',    // queso tostado: legible como texto sobre claro
  primarioSuave: '#FFEFB8',
  sobrePrimario: '#3A2A12',     // texto marrón encima del queso
  queso: '#FFC21A',
  quesoProfundo: '#F2A100',     // sombra del queso, huecos
  quesoSuave: '#FFF1C2',
  tinta: '#3A2A12',             // marrón oscuro (corteza):             // superficies oscuras (estado del robot, botón oscuro)
  fondo: '#FFF7DE',
  tarjeta: '#FFFFFF',
  texto: '#2E2210',
  textoSuave: '#7A6A4F',
  borde: '#EADFBF',
  peligro: '#EF4444',
  peligroSuave: '#FEE8E8',
  exito: '#16A34A',
  exitoSuave: '#DDF5E6',
  aviso: '#F59E0B',
  avisoSuave: '#FEF0D2',
  info: '#2F7BF5',
  infoSuave: '#E1EDFE',
  // Mapa
  piso: '#FFFCF1',
  base: '#3A2A12',
  punto: '#E8590C',
  puntoSuave: '#FFE3D1',
  objeto: '#F97316',
  robot: '#CFC8BD',
  rumbo: '#FFC21A',
  carga: '#F59E0B',
  destino: '#EF4444',
  seleccion: '#E8590C',
  recorrido: 'rgba(242,161,0,0.55)',
};

export const Radios = { campo: 16, tarjeta: 24, boton: 999, chip: 999 };

/** Sombra suave en lugar de bordes: da profundidad sin ensuciar. */
export const Sombra = {
  suave: {
    shadowColor: '#6B4A00', shadowOpacity: 0.08, shadowRadius: 14, shadowOffset: { width: 0, height: 4 }, elevation: 2,
  },
  media: {
    shadowColor: '#6B4A00', shadowOpacity: 0.16, shadowRadius: 18, shadowOffset: { width: 0, height: 8 }, elevation: 6,
  },
};

export const COLOR_ESTADO: Record<string, string> = {
  ESPERANDO_CARGA: '#9C8E72',
  LISTO: Colores.exito,
  EN_RUTA: Colores.info,
  REGRESANDO: Colores.info,
  OBSTACULO: Colores.aviso,
  ENTREGANDO: '#0EA5A5',
  ERROR: Colores.peligro,
  PARO: Colores.peligro,
};

/** Encabezado común: sin línea ni sombra, título grande a la izquierda. */
export const ENCABEZADO = {
  headerStyle: { backgroundColor: Colores.primario },
  headerShadowVisible: false,
  headerTitleAlign: 'left' as const,
  headerTitleStyle: { fontWeight: '900' as const, fontSize: 22, color: Colores.tinta },
  headerTintColor: Colores.tinta,
  contentStyle: { backgroundColor: Colores.fondo },
};
