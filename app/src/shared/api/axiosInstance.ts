import axios, { AxiosError } from 'axios';
import { servidorActual } from './servidor';

let token: string | null = null;
let alExpirar: (() => void) | null = null;

export const ponerToken = (t: string | null) => {
  token = t;
};
export const registrarAlExpirarSesion = (fn: (() => void) | null) => {
  alExpirar = fn;
};

export const api = axios.create({ timeout: 8000 });

// Cada petición sale con la dirección del servidor y el token de la sesión
api.interceptors.request.use((config) => {
  config.baseURL = `${servidorActual()}/api`;
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

// Un 401 con sesión abierta significa que el token venció: se cierra la sesión
api.interceptors.response.use(undefined, (error: AxiosError) => {
  if (error.response?.status === 401 && token && alExpirar) alExpirar();
  return Promise.reject(error);
});
