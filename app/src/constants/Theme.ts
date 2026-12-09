// Paleta "queso y tinta": amarillo queso para lo importante, tinta oscura para
// el texto y las superficies fuertes, y un fondo crema que se siente cálido.
export const Colores = {
  primario: '#FFBE0B',          // amarillo queso
  primarioOscuro: '#8A5F00',    // el mismo tono, legible como texto sobre claro
  primarioSuave: '#FFF3CC',
  sobrePrimario: '#2A2000',     // texto encima del amarillo
  tinta: '#1F1D1A',             // superficies oscuras (hero del robot, botón oscuro)
  fondo: '#FAF7F0',
  tarjeta: '#FFFFFF',
  texto: '#1C1B19',
  textoSuave: '#6B665D',
  borde: '#E9E4D8',
  peligro: '#E5484D',
  peligroSuave: '#FDECEC',
  exito: '#2F9E6B',
  exitoSuave: '#E3F5EC',
  aviso: '#F08C00',
  avisoSuave: '#FFF1DB',
  info: '#3B6FE0',
  infoSuave: '#E6EDFC',
  // Mapa
  piso: '#FFFDF7',
  base: 'rgba(47,158,107,0.35)',
  punto: '#7C4DDB',
  puntoSuave: '#EFE8FC',
  objeto: '#D9480F',
  robot: '#3B6FE0',
  rumbo: '#FFBE0B',
  carga: '#F08C00',
  destino: '#E5484D',
  seleccion: '#F08C00',
  recorrido: 'rgba(59,111,224,0.4)',
};

export const Radios = { campo: 16, tarjeta: 24, boton: 999, chip: 999 };

/** Sombra suave en lugar de bordes: da profundidad sin ensuciar. */
export const Sombra = {
  suave: {
    shadowColor: '#3A2E10', shadowOpacity: 0.07, shadowRadius: 14, shadowOffset: { width: 0, height: 4 }, elevation: 2,
  },
  media: {
    shadowColor: '#3A2E10', shadowOpacity: 0.14, shadowRadius: 18, shadowOffset: { width: 0, height: 8 }, elevation: 6,
  },
};

export const COLOR_ESTADO: Record<string, string> = {
  ESPERANDO_CARGA: '#8A93A0',
  LISTO: Colores.exito,
  EN_RUTA: Colores.info,
  REGRESANDO: Colores.info,
  OBSTACULO: Colores.aviso,
  ENTREGANDO: '#14A38B',
  ERROR: Colores.peligro,
  PARO: Colores.peligro,
};

/** Encabezado común: sin línea ni sombra, título grande a la izquierda. */
export const ENCABEZADO = {
  headerStyle: { backgroundColor: Colores.fondo },
  headerShadowVisible: false,
  headerTitleAlign: 'left' as const,
  headerTitleStyle: { fontWeight: '800' as const, fontSize: 22, color: Colores.texto },
  headerTintColor: Colores.texto,
  contentStyle: { backgroundColor: Colores.fondo },
};
