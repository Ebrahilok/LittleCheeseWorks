import { useState } from 'react';
import { ScrollView, StyleSheet, Text, View } from 'react-native';
import { useCuarto } from '@/features/cuarto/CuartoContext';
import { useRobot } from '@/features/robot/RobotContext';
import { distancia, esFalla } from '@/features/robot/modelo';
import type { Punto } from '@/features/robot/modelo';
import { MapaCuarto } from '@/shared/components/MapaCuarto';
import { BandaReconexion } from '@/shared/components/BarraRobot';
import { EstadoRapido } from '@/shared/components/EstadoRapido';
import { GuardarLugar, ListaLugares, mismoLugar } from '@/shared/components/LugaresGuardados';
import { BotonAccion, Tarjeta } from '@/shared/components/Ui';
import { Colores, Radios, Sombra } from '@/constants/Theme';

export default function Mapa() {
  const robot = useRobot();
  const { cuarto, puntos } = useCuarto();
  const [seleccionado, setSeleccionado] = useState<Punto | null>(null);
  const [nombrando, setNombrando] = useState(false);
  const st = robot.status;

  // Calibrado se puede mandar a otro punto en cualquier momento: en ruta, tras un PARO o una falla
  const robotListo = robot.conectado && st.calibrado;
  const puedeEnviar = robotListo && seleccionado !== null;
  const yaGuardado = !!seleccionado && puntos.some((p) => mismoLugar(p, seleccionado));

  const elegir = (p: Punto) => { setSeleccionado(p); setNombrando(false); };

  const motivo = !robot.conectado
    ? 'Conecta el robot o usa la simulación en la pestaña Robot.'
    : !st.calibrado
      ? 'Primero calibra el robot en la base (pestaña Robot).'
      : null;
  // Con el robot parado o con falla, "Llevar aquí" también lo reanuda hacia el nuevo punto
  const reanuda = robotListo && esFalla(st.estado);

  return (
    <View style={{ flex: 1 }}>
      <BandaReconexion />
      <ScrollView contentContainerStyle={e.contenido} keyboardShouldPersistTaps="handled">
        <EstadoRapido />

        <View style={e.mapaSombra}>
          <View style={e.mapa}>
            <MapaCuarto
              cuarto={cuarto}
              status={robot.conectado ? st : null}
              objetos={robot.objetos}
              puntos={puntos}
              recorrido={robot.recorrido}
              seleccionado={seleccionado}
              onTocar={elegir}
              onMantener={robot.simulado ? robot.colocarObjeto : undefined}
              altoMax={380}
            />
          </View>
        </View>

        <Tarjeta estilo={{ marginTop: 14 }}>
          <Text style={e.etiquetaDestino}>{seleccionado ? 'DESTINO' : 'PASO 1'}</Text>
          <Text style={e.destino}>
            {seleccionado
              ? `(${seleccionado.x.toFixed(2)}, ${seleccionado.y.toFixed(2)}) m${robot.conectado ? ` · a ${distancia(seleccionado, st).toFixed(2)} m del robot` : ''}`
              : 'Toca el mapa o uno de tus lugares'}
          </Text>

          <View style={e.fila}>
            <BotonAccion titulo={reanuda ? 'Reanudar' : 'Llevar aquí'} icono="send" onPress={() => robot.irA(seleccionado!)}
              deshabilitado={!puedeEnviar} estilo={{ flex: 1 }} />
            {seleccionado && !yaGuardado && !nombrando && (
              <BotonAccion titulo="Guardar lugar" icono="bookmark-outline" variante="contorno" onPress={() => setNombrando(true)} />
            )}
          </View>
          {nombrando && seleccionado && !yaGuardado && (
            <GuardarLugar punto={seleccionado} alGuardar={() => setNombrando(false)} />
          )}
          {!puedeEnviar && seleccionado && motivo && <Text style={e.nota}>{motivo}</Text>}
          {robot.simulado && <Text style={e.nota}>Simulación: mantén pulsado el mapa para poner un objeto.</Text>}
        </Tarjeta>

        <Text style={e.titulo}>Mis lugares</Text>
        <ListaLugares puntos={puntos} seleccionado={seleccionado} onElegir={elegir} />
      </ScrollView>
    </View>
  );
}

const e = StyleSheet.create({
  contenido: { padding: 16, paddingBottom: 28 },
  mapaSombra: { borderRadius: Radios.tarjeta, ...Sombra.suave },
  mapa: { borderRadius: Radios.tarjeta, overflow: 'hidden', backgroundColor: Colores.piso },
  etiquetaDestino: { fontSize: 11, fontWeight: '800', color: Colores.primarioOscuro, letterSpacing: 1 },
  destino: { fontSize: 17, color: Colores.texto, fontWeight: '800', marginTop: 4 },
  fila: { flexDirection: 'row', gap: 10, marginTop: 14, alignItems: 'center' },
  nota: { color: Colores.textoSuave, fontSize: 13, marginTop: 10 },
  titulo: { fontSize: 20, fontWeight: '800', color: Colores.texto, marginTop: 22, marginBottom: 10, marginLeft: 4 },
});
