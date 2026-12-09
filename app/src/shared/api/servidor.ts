import AsyncStorage from '@react-native-async-storage/async-storage';

// Dirección del backend. En el celular no existe "localhost": hay que poner la
// IP de la computadora donde corre la API, por ejemplo http://192.168.1.70:5150.
// En el emulador de Android la computadora es 10.0.2.2.
const CLAVE_SERVIDOR = 'servidor_url';
export const SERVIDOR_POR_DEFECTO = 'http://10.0.2.2:5150';

let servidor = SERVIDOR_POR_DEFECTO;

export async function cargarServidor(): Promise<string> {
  servidor = (await AsyncStorage.getItem(CLAVE_SERVIDOR).catch(() => null)) ?? SERVIDOR_POR_DEFECTO;
  return servidor;
}

export async function guardarServidor(url: string) {
  servidor = url.trim().replace(/\/+$/, '');
  if (!/^https?:\/\//.test(servidor)) servidor = `http://${servidor}`;
  await AsyncStorage.setItem(CLAVE_SERVIDOR, servidor).catch(() => {});
}

export const servidorActual = () => servidor;
