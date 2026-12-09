// Paleta "gris y color": fondo gris azulado para que las tarjetas blancas resalten,
// índigo para la acción principal y un color propio para cada sección.
// El amarillo queso queda como acento de marca (logo, rumbo del robot).
export const Colores = {
  primario: '#5B5FEF',          // índigo: acción principal
  primarioOscuro: '#4044C9',    // el mismo tono, legible como texto sobre claro
  primarioSuave: '#E6E7FD',
  sobrePrimario: '#FFFFFF',     // texto encima del índigo
  queso: '#FFC21A',             // acento de marca
  quesoSuave: '#FFF1C2',
  tinta: '#1C2033',             // superficies oscuras (estado del robot, botón oscuro)
  fondo: '#EBEDF2',
  tarjeta: '#FFFFFF',
  texto: '#161A23',
  textoSuave: '#5C6475',
  borde: '#D8DCE6',
  peligro: '#EF4444',
  peligroSuave: '#FEE8E8',
  exito: '#16A34A',
  exitoSuave: '#DDF5E6',
  aviso: '#F59E0B',
  avisoSuave: '#FEF0D2',
  info: '#2F7BF5',
  infoSuave: '#E1EDFE',
  // Mapa
  piso: '#FFFFFF',
  base: 'rgba(22,163,74,0.28)',
  punto: '#8B5CF6',
  puntoSuave: '#EDE7FE',
  objeto: '#F97316',
  robot: '#2F7BF5',
  rumbo: '#FFC21A',
  carga: '#F59E0B',
  destino: '#EF4444',
  seleccion: '#EC4899',
  recorrido: 'rgba(47,123,245,0.4)',
};

/** Cada sección tiene su color: así se sabe dónde se está sin leer. */
export const COLOR_SECCION = {
  mapa: '#2F7BF5',
  robot: '#8B5CF6',
  alertas: '#F97316',
  historial: '#14B8A6',
  perfil: '#EC4899',
};

export const Radios = { campo: 16, tarjeta: 24, boton: 999, chip: 999 };

/** Sombra suave en lugar de bordes: da profundidad sin ensuciar. */
export const Sombra = {
  suave: {
    shadowColor: '#1B2340', shadowOpacity: 0.08, shadowRadius: 14, shadowOffset: { width: 0, height: 4 }, elevation: 2,
  },
  media: {
    shadowColor: '#1B2340', shadowOpacity: 0.16, shadowRadius: 18, shadowOffset: { width: 0, height: 8 }, elevation: 6,
  },
};

export const COLOR_ESTADO: Record<string, string> = {
  ESPERANDO_CARGA: '#8A93A5',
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
  headerStyle: { backgroundColor: Colores.fondo },
  headerShadowVisible: false,
  headerTitleAlign: 'left' as const,
  headerTitleStyle: { fontWeight: '800' as const, fontSize: 22, color: Colores.texto },
  headerTintColor: Colores.texto,
  contentStyle: { backgroundColor: Colores.fondo },
};
