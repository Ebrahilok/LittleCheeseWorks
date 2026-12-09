import { useState } from 'react';
import { Alert, Platform, Pressable, StyleSheet, Text, TextInput, View } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { useCuarto } from '@/features/cuarto/CuartoContext';
import type { PuntoGuardado } from '@/features/cuarto/cuartoApi';
import type { Punto } from '@/features/robot/modelo';
import { LogoQueso } from '@/shared/components/LogoQueso';
import { RatonCara } from '@/shared/components/Raton';
import { Aviso, BotonAccion } from '@/shared/components/Ui';
import { Colores, Sombra } from '@/constants/Theme';

/** Dos puntos son "el mismo lugar" si están a menos de medio centímetro. */
export const mismoLugar = (a: Punto, b: Punto) => Math.abs(a.x - b.x) < 0.005 && Math.abs(a.y - b.y) < 0.005;

/** Pide el nombre y guarda el lugar marcado en el mapa. */
export function GuardarLugar({ punto, alGuardar }: { punto: Punto; alGuardar: () => void }) {
  const { crearPunto } = useCuarto();
  const [nombre, setNombre] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [guardando, setGuardando] = useState(false);

  const guardar = async () => {
    if (!nombre.trim()) { setError('Escribe un nombre.'); return; }
    setGuardando(true);
    setError(null);
    try {
      await crearPunto(nombre.trim(), punto);
      setNombre('');
      alGuardar();
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setGuardando(false);
    }
  };

  return (
    <View style={e.guardar}>
      {error && <Aviso texto={error} />}
      <Text style={e.pista}>¿Cómo se llama este lugar?</Text>
      <View style={e.filaGuardar}>
        <TextInput value={nombre} onChangeText={setNombre} placeholder="Escritorio, Cocina…" maxLength={80}
          placeholderTextColor="#9AA1B2" style={e.input} onSubmitEditing={guardar} autoFocus />
        <BotonAccion titulo="Guardar" icono="bookmark" onPress={guardar} cargando={guardando} estilo={{ minHeight: 50 }} />
      </View>
    </View>
  );
}

interface ListaProps {
  puntos: PuntoGuardado[];
  seleccionado: Punto | null;
  onElegir: (p: Punto) => void;
}

/** Los lugares guardados: tocar uno lo elige como destino; también se renombran, mueven y borran. */
export function ListaLugares({ puntos, seleccionado, onElegir }: ListaProps) {
  const { editarPunto, eliminarPunto } = useCuarto();
  const [editando, setEditando] = useState<number | null>(null);
  const [nombre, setNombre] = useState('');
  const [error, setError] = useState<string | null>(null);

  const intentar = async (f: () => Promise<unknown>) => {
    setError(null);
    try { await f(); } catch (err) { setError((err as Error).message); }
  };

  const borrar = (p: PuntoGuardado) => {
    const pregunta = `¿Seguro que quieres eliminar "${p.nombre}"?`;
    if (Platform.OS === 'web') {
      if (window.confirm(pregunta)) void intentar(() => eliminarPunto(p.id));
      return;
    }
    Alert.alert('Eliminar lugar', pregunta, [
      { text: 'Cancelar', style: 'cancel' },
      { text: 'Eliminar', style: 'destructive', onPress: () => void intentar(() => eliminarPunto(p.id)) },
    ]);
  };

  const guardarEdicion = (p: PuntoGuardado, destino: Punto) => intentar(async () => {
    if (!nombre.trim()) throw new Error('Escribe un nombre.');
    await editarPunto(p.id, nombre.trim(), destino);
    setEditando(null);
  });

  if (puntos.length === 0) {
    return (
      <View style={e.vacio}>
        <RatonCara tamano={84} conQueso={false} />
        <Text style={e.textoVacio}>Aún no hay quesitos guardados</Text>
        <Text style={e.ayuda}>Toca un lugar en el mapa y pulsa «Guardar lugar» para tenerlo a un toque.</Text>
      </View>
    );
  }

  return (
    <View style={{ gap: 10 }}>
      {error && <Aviso texto={error} />}
      {puntos.map((p) => {
        const activo = !!seleccionado && mismoLugar(seleccionado, p);
        if (editando === p.id) {
          return (
            <View key={p.id} style={[e.fila, e.filaEditando]}>
              <TextInput value={nombre} onChangeText={setNombre} maxLength={80} style={e.input} autoFocus
                placeholderTextColor="#9AA1B2" onSubmitEditing={() => guardarEdicion(p, p)} />
              <View style={e.accionesEdicion}>
                <BotonAccion titulo="Guardar" onPress={() => guardarEdicion(p, p)} estilo={{ flex: 1, minHeight: 44 }} />
                {seleccionado && !activo && (
                  <BotonAccion titulo="Mover aquí" icono="pin" variante="contorno" estilo={{ flex: 1, minHeight: 44 }}
                    onPress={() => guardarEdicion(p, seleccionado)} />
                )}
                <BotonAccion titulo="Cancelar" variante="texto" onPress={() => { setEditando(null); setError(null); }}
                  estilo={{ minHeight: 44 }} />
              </View>
            </View>
          );
        }
        return (
          <Pressable key={p.id} onPress={() => onElegir({ x: p.x, y: p.y })} accessibilityRole="button"
            style={({ pressed }) => [e.fila, activo && e.filaActiva, pressed && { opacity: 0.85 }]}>
            <View style={[e.icono, activo && { backgroundColor: Colores.primario }]}>
              <LogoQueso tamano={28} />
            </View>
            <View style={{ flex: 1 }}>
              <Text style={e.nombre} numberOfLines={1}>{p.nombre}</Text>
              <Text style={e.coords}>x {p.x.toFixed(2)} m · y {p.y.toFixed(2)} m</Text>
            </View>
            <Pressable hitSlop={8} accessibilityLabel={`Editar ${p.nombre}`} style={e.accion}
              onPress={() => { setEditando(p.id); setNombre(p.nombre); setError(null); }}>
              <Ionicons name="create-outline" size={20} color={Colores.textoSuave} />
            </Pressable>
            <Pressable hitSlop={8} accessibilityLabel={`Eliminar ${p.nombre}`} style={e.accion} onPress={() => borrar(p)}>
              <Ionicons name="trash-outline" size={20} color={Colores.peligro} />
            </Pressable>
          </Pressable>
        );
      })}
    </View>
  );
}

const e = StyleSheet.create({
  guardar: { marginTop: 14, paddingTop: 14, borderTopWidth: 1, borderTopColor: Colores.borde },
  pista: { fontSize: 13, fontWeight: '700', color: Colores.textoSuave, marginBottom: 8, marginLeft: 4 },
  filaGuardar: { flexDirection: 'row', gap: 10, alignItems: 'center' },
  input: {
    flex: 1, minHeight: 50, borderWidth: 1.5, borderColor: Colores.primario, borderRadius: 16, paddingHorizontal: 14,
    fontSize: 16, color: Colores.texto, backgroundColor: '#fff',
  },
  fila: {
    flexDirection: 'row', alignItems: 'center', gap: 12, backgroundColor: Colores.tarjeta, padding: 12,
    borderRadius: 20, borderWidth: 2, borderColor: 'transparent', ...Sombra.suave,
  },
  filaActiva: { borderColor: Colores.primario, backgroundColor: Colores.primarioSuave },
  filaEditando: { flexDirection: 'column', alignItems: 'stretch', borderColor: Colores.primario },
  accionesEdicion: { flexDirection: 'row', gap: 8, alignItems: 'center' },
  icono: { width: 42, height: 42, borderRadius: 21, backgroundColor: Colores.primarioSuave, alignItems: 'center', justifyContent: 'center' },
  nombre: { fontSize: 16, fontWeight: '800', color: Colores.texto },
  coords: { fontSize: 12, color: Colores.textoSuave, marginTop: 2 },
  accion: { width: 36, height: 36, borderRadius: 18, alignItems: 'center', justifyContent: 'center' },
  vacio: { alignItems: 'center', backgroundColor: Colores.tarjeta, borderRadius: 24, padding: 22, gap: 6, ...Sombra.suave },
  iconoVacio: { width: 52, height: 52, borderRadius: 26, backgroundColor: Colores.puntoSuave, alignItems: 'center', justifyContent: 'center', marginBottom: 4 },
  textoVacio: { fontSize: 16, fontWeight: '800', color: Colores.texto },
  ayuda: { fontSize: 13, color: Colores.textoSuave, textAlign: 'center', lineHeight: 19 },
});
