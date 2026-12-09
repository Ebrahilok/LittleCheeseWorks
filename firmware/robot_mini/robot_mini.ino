// Firmware del ROBOT MINI (LittleCheeseWorks, cuarto de 2 x 2 m).
// Habla con la app por WebSocket (ws://192.168.4.1:81) con el protocolo de
// app/src/features/robot/modelo.ts, y se comporta como RobotSimulado.ts.
//
// Placa: ESP32 Dev Module / DOIT ESP32 DEVKIT V1, core ESP32 1.0.6.
// Bibliotecas: WebSockets 2.3.6 (Markus Sattler; la 2.4.x no compila en 1.0.6) y ArduinoJson 6.21.5.
// Control manual: con el telefono en la red del robot, abrir http://192.168.4.1
// (o la IP_CASA si se configuro la red de la casa en credenciales.h).
// Pruebas por el Monitor Serie (115200): i / d = una rueda, s = senal D0 de los F249,
// a = salida A0 de los F249, f = avanza 3 s, g = gira 3 s (calibracion).
// Pines: los del tutorial (docs/robot_mini_2x2.md).
//
// Coordenadas en metros desde la base: +x a la derecha, +y hacia abajo,
// rumbo en radianes (0 = +x). Al calibrar, el robot mira hacia +x.

#include <WiFi.h>
#include <WebSocketsServer.h>
#include <ArduinoJson.h>
#include <WebServer.h>
#include <rom/rtc.h>

// ---------------- Pines ----------------
const int PIN_PWMA = 25, PIN_AIN1 = 26, PIN_AIN2 = 27;  // motor izquierdo
const int PIN_PWMB = 13, PIN_BIN1 = 32, PIN_BIN2 = 33;  // motor derecho
const int PIN_RUEDA_IZQ = 18, PIN_RUEDA_DER = 16;       // sensores F249
const int PIN_TRIG = 23, PIN_ECHO = 36;                 // HC-SR04P
const int PIN_A0_IZQ = 34, PIN_A0_DER = 39;             // salida A0 de los F249 (prueba 'a')
const int CANAL_A = 0, CANAL_B = 1;

// Si una rueda gira al reves, cambia su valor a true (en vez de voltear sus cables)
const bool INVERTIR_IZQ = true;
const bool INVERTIR_DER = true;

// Sin pulsos de los sensores F249 la posicion se estima por tiempo con esta
// velocidad de rueda a PWM 255 (m/s). Medir: tiempo que tarda en avanzar 1 m.
const float V_MAX_RUEDA = 0.55;
// Un motor con poco PWM no se mueve: por debajo de este valor se cuenta como parado y por
// encima la velocidad crece lineal hasta 255. Medir: PWM minimo con el que la rueda arranca.
const int   PWM_ZONA_MUERTA = 0;
// Un motor casi siempre rinde distinto al otro y el robot se va de lado. Si al avanzar 'f'
// se desvia, subir el factor de la rueda que va mas lenta (1.00 = igual).
const float FACTOR_IZQ = 1.00, FACTOR_DER = 1.00;
// Al girar en su lugar las llantas patinan: el giro real por tiempo se corrige con
// este factor (medir con la prueba 'g': grados reales / grados estimados).
const float AJUSTE_GIRO = 1.0;
// Los F249 aun no cuentan: con false la posicion SIEMPRE se calcula por tiempo.
// (El ruido de los motores llego a sumar pulsos falsos y el robot "dejaba de moverse"
// en su calculo.) Poner true cuando los sensores funcionen.
const bool USAR_SENSORES = false;
// Robot conectado: con true manda su estado a la API cada INTERVALO_API_MS (ver conexion_api.h).
// Necesita URL_API y CLAVE_API en credenciales.h. Apagado hasta probarlo en el robot.
const bool USAR_API = false;
const unsigned long INTERVALO_API_MS = 1000;
const char* VERSION_FIRMWARE = "mini-1.1";

// ---------------- Ajustes (medir y corregir con el robot real) ----------------
const char* RED = "RobotCarga";
const char* CLAVE = "robot1234";
// Red de la casa (opcional): se define en credenciales.h, que NO se sube a git.
// Copiar credenciales.ejemplo.h como credenciales.h y llenarlo. Sin ese archivo
// el robot solo usa su propia red RobotCarga.
#if __has_include("credenciales.h")
#include "credenciales.h"
#else
const char* RED_CASA = "";
const char* CLAVE_CASA = "";
const IPAddress IP_CASA(192, 168, 1, 50);
#endif
// Si credenciales.h es de antes y no trae los datos de la API, quedan vacios
#ifndef URL_API
#define URL_API ""
#endif
#ifndef CLAVE_API
#define CLAVE_API ""
#endif

const float DIAMETRO_LLANTA = 0.065;   // m
const int   RANURAS_DISCO = 20;        // pulsos por vuelta de rueda
const float ANCHO_EJES = 0.13;         // m, distancia entre las dos llantas
const float M_POR_PULSO = PI * DIAMETRO_LLANTA / RANURAS_DISCO;
const unsigned long REBOTE_US = 8000;  // ignora pulsos mas juntos (ruido del F249)

const int   VEL_AVANCE = 170;          // PWM 0-255 al ir derecho
const int   VEL_GIRO = 150;            // PWM al girar en su lugar (lejos del angulo)
const int   VEL_GIRO_MIN = 110;        // PWM al girar cerca del angulo
const unsigned long MAX_GIRO_MS = 6000; // si gira mas que esto sin orientarse, se detiene
const float CORRECCION = 120;          // PWM extra por radian de error al avanzar
const float LLEGADA = 0.05;            // m: se considera que llego
const float TOLERANCIA_GIRO = 0.08;    // rad: deja de girar y avanza (~5 grados)
const float TOLERANCIA_REGIRO = 0.35;  // rad: si al ir derecho se desvia tanto, se detiene a reorientarse
const float PASO_DE_LARGO = 0.10;      // m: si se aleja asi de lo mas cerca que estuvo, ya llego
const int   LECTURAS_PARA_PARAR = 2;   // lecturas seguidas del sonar para dar por hecho un obstaculo
const float DISTANCIA_PARO = 15;       // cm: obstaculo al frente
const unsigned long ESPERA_OBSTACULO_MS = 30000;
const unsigned long ESPERA_RETIRO_MS = 60000;

// Limite de seguridad del destino (m desde la base). La app ya recorta los
// puntos al cuarto que se configure en Perfil (hasta 20 x 20 m).
const float MIN_X = -20, MIN_Y = -20, MAX_X = 20, MAX_Y = 20;

// ---------------- Estado ----------------
enum Estado { ESPERANDO_CARGA, LISTO, EN_RUTA, OBSTACULO, ENTREGANDO, REGRESANDO, ERROR_, PARO };
const char* NOMBRE_ESTADO[] = {"ESPERANDO_CARGA", "LISTO", "EN_RUTA", "OBSTACULO",
                               "ENTREGANDO", "REGRESANDO", "ERROR", "PARO"};

Estado estado = ESPERANDO_CARGA, estadoAntesObstaculo = EN_RUTA;
float x = 0, y = 0, rumbo = 0;
bool conCarga = false, calibrado = false, hayDestino = false, obstaculo = false;
float destX = 0, destY = 0;
bool girando = true;                 // histeresis del giro (ver manejar)
float menorDistancia = 1e9;          // la mas corta al destino: detecta si se paso
unsigned long inicioGiro = 0;
unsigned long desdeEstado = 0;

WebSocketsServer ws(81);
int clientes = 0;

#include "conexion_api.h"
extern float ultimaDistancia;   // se define mas abajo, junto al sonar

// ---------------- Sensores de rueda ----------------
volatile long pulsosIzq = 0, pulsosDer = 0;
volatile unsigned long ultimoIzq = 0, ultimoDer = 0;
void IRAM_ATTR isrIzq() {
  unsigned long t = micros();
  if (t - ultimoIzq > REBOTE_US) { pulsosIzq++; ultimoIzq = t; }
}
void IRAM_ATTR isrDer() {
  unsigned long t = micros();
  if (t - ultimoDer > REBOTE_US) { pulsosDer++; ultimoDer = t; }
}

// Sentido que se ordeno a cada motor: el F249 no sabe hacia donde gira
int sentidoIzq = 0, sentidoDer = 0;
int velIzq = 0, velDer = 0;      // ultimo PWM ordenado (sentido logico)
bool sensoresVivos = false;      // se vuelve true al recibir el primer pulso
long leidoIzq = 0, leidoDer = 0;

// ---------------- Motores ----------------
void motor(int canal, int in1, int in2, int vel) {
  vel = constrain(vel, -255, 255);
  digitalWrite(in1, vel > 0);
  digitalWrite(in2, vel < 0);
  ledcWrite(canal, abs(vel));
}
// Arranque suave: el PWM sube RAMPA por cada ciclo de 50 ms en vez de saltar de
// golpe. Un arranque brusco baja el voltaje y puede reiniciar el ESP32.
const int RAMPA = 35;
int objIzq = 0, objDer = 0;

int acercar(int actual, int objetivo) {
  if (actual == objetivo) return objetivo;
  // Si cambia de sentido, primero pasa por 0
  if ((actual > 0 && objetivo < 0) || (actual < 0 && objetivo > 0)) objetivo = 0;
  if (objetivo > actual) return min(actual + RAMPA, objetivo);
  return max(actual - RAMPA, objetivo);
}

void aplicarMotores() {
  velIzq = acercar(velIzq, objIzq);
  velDer = acercar(velDer, objDer);
  sentidoIzq = (velIzq > 0) - (velIzq < 0);
  sentidoDer = (velDer > 0) - (velDer < 0);
  motor(CANAL_A, PIN_AIN1, PIN_AIN2, INVERTIR_IZQ ? -velIzq : velIzq);
  motor(CANAL_B, PIN_BIN1, PIN_BIN2, INVERTIR_DER ? -velDer : velDer);
}

void ruedas(int izq, int der) {
  objIzq = constrain(izq, -255, 255);
  objDer = constrain(der, -255, 255);
}

void parar() {  // frenar si es inmediato
  objIzq = objDer = velIzq = velDer = 0;
  aplicarMotores();
}

// ---------------- Utilidades ----------------
float envolver(float a) {
  while (a > PI) a -= 2 * PI;
  while (a < -PI) a += 2 * PI;
  return a;
}

float distanciaCm() {
  digitalWrite(PIN_TRIG, LOW);  delayMicroseconds(2);
  digitalWrite(PIN_TRIG, HIGH); delayMicroseconds(10);
  digitalWrite(PIN_TRIG, LOW);
  unsigned long us = pulseIn(PIN_ECHO, HIGH, 25000);  // hasta ~4 m
  return us == 0 ? -1 : us / 58.0;
}

// ---------------- Mensajes a la app ----------------
void enviarStatus() {
  StaticJsonDocument<320> j;
  j["state"] = NOMBRE_ESTADO[estado];
  j["x"] = x;
  j["y"] = y;
  j["heading"] = rumbo;
  j["load"] = conCarga;
  j["calibrated"] = calibrado;
  if (hayDestino) {
    JsonObject t = j.createNestedObject("target");
    t["x"] = destX;
    t["y"] = destY;
  } else {
    j["target"] = nullptr;
  }
  j["obstacle"] = obstaculo;
  String s;
  serializeJson(j, s);
  ws.broadcastTXT(s);
  if (USAR_API) tomarFoto({NOMBRE_ESTADO[estado], x, y, rumbo, ultimaDistancia, conCarga, obstaculo});
}

void enviarError(const char* codigo) {
  StaticJsonDocument<96> j;
  j["event"] = "error";
  j["code"] = codigo;
  String s;
  serializeJson(j, s);
  ws.broadcastTXT(s);
  avisarEventoApi(codigo);
  Serial.printf("Evento: %s\n", codigo);
}

void cambiar(Estado nuevo) {
  if (nuevo != estado) {
    Serial.printf("Estado: %s -> %s\n", NOMBRE_ESTADO[estado], NOMBRE_ESTADO[nuevo]);
    desdeEstado = millis();
  }
  estado = nuevo;
  enviarStatus();
}

void regresar() {
  conCarga = false;
  hayDestino = true;
  destX = 0;
  destY = 0;
  girando = true;
  inicioGiro = 0;
  menorDistancia = 1e9;
  cambiar(REGRESANDO);
}

// ---------------- Comandos de la app ----------------
void alComando(const char* texto) {
  StaticJsonDocument<192> j;
  if (deserializeJson(j, texto)) return;
  const char* cmd = j["cmd"] | "";
  Serial.printf("Comando: %s\n", texto);

  bool falla = estado == ERROR_ || estado == PARO;
  if (!strcmp(cmd, "calibrate")) {
    if (estado == ESPERANDO_CARGA) {
      x = y = rumbo = 0;
      conCarga = calibrado = true;
      hayDestino = false;
      cambiar(LISTO);
    }
  } else if (!strcmp(cmd, "goto")) {
    // Calibrado se acepta un destino nuevo en cualquier momento: en ruta, despues de un
    // PARO o de una falla, al llegar o desde la base (ahi se da por puesta la carga).
    // Sin calibrar (p. ej. ubicacion perdida) no: el robot ya no sabe donde esta.
    if (calibrado && j["x"].is<float>() && j["y"].is<float>()) {
      destX = constrain(j["x"].as<float>(), MIN_X, MAX_X);
      destY = constrain(j["y"].as<float>(), MIN_Y, MAX_Y);
      if (estado == ESPERANDO_CARGA) conCarga = true;
      hayDestino = true;
      obstaculo = false;
      girando = true;          // primero se orienta hacia el nuevo destino
      inicioGiro = 0;
      menorDistancia = 1e9;
      cambiar(EN_RUTA);
    }
  } else if (!strcmp(cmd, "unload")) {
    if (estado == ENTREGANDO) regresar();
  } else if (!strcmp(cmd, "stop")) {
    parar();
    obstaculo = false;
    cambiar(PARO);
  } else if (!strcmp(cmd, "reset")) {
    if (falla) {
      hayDestino = false;
      obstaculo = false;
      cambiar(calibrado ? LISTO : ESPERANDO_CARGA);
    }
  }
}

void alEventoWs(uint8_t num, WStype_t tipo, uint8_t* datos, size_t largo) {
  switch (tipo) {
    case WStype_CONNECTED:
      clientes++;
      Serial.printf("App conectada (%d)\n", clientes);
      enviarStatus();
      break;
    case WStype_DISCONNECTED:
      if (clientes > 0) clientes--;
      Serial.printf("App desconectada (%d)\n", clientes);
      // Sin app no se mueve: frena por seguridad
      if (clientes == 0 && (estado == EN_RUTA || estado == REGRESANDO || estado == OBSTACULO)) {
        parar();
        obstaculo = false;
        cambiar(PARO);
      }
      break;
    case WStype_TEXT: {
      char texto[192];
      size_t n = min(largo, sizeof(texto) - 1);
      memcpy(texto, datos, n);
      texto[n] = 0;
      alComando(texto);
      break;
    }
    default:
      break;
  }
}

// ---------------- Odometria ----------------
// Velocidad estimada de una rueda (m/s) para un PWM ordenado, con zona muerta
float velocidadRueda(int pwm) {
  int a = abs(pwm);
  if (a <= PWM_ZONA_MUERTA) return 0;
  float v = (float)(a - PWM_ZONA_MUERTA) / (255 - PWM_ZONA_MUERTA) * V_MAX_RUEDA;
  return pwm < 0 ? -v : v;
}
unsigned long ultimaOdometria = 0;
float giroTotal = 0;  // giro acumulado sin envolver (para calibrar)

void actualizarPosicion() {
  noInterrupts();
  long pi = pulsosIzq, pd = pulsosDer;
  interrupts();
  unsigned long ahora = micros();
  float dt = ultimaOdometria ? (ahora - ultimaOdometria) / 1e6 : 0;
  if (dt > 0.5) dt = 0.5;   // si el programa se trabo, no se inventa avance
  ultimaOdometria = ahora;

  // Confia en los sensores cuando ambos ya contaron varios pulsos
  if (USAR_SENSORES && !sensoresVivos && pi >= 10 && pd >= 10) {
    sensoresVivos = true;
    Serial.println("Sensores de rueda funcionando: posicion por pulsos");
  }
  float dIzq, dDer;
  if (sensoresVivos) {
    dIzq = (pi - leidoIzq) * M_POR_PULSO * sentidoIzq;
    dDer = (pd - leidoDer) * M_POR_PULSO * sentidoDer;
  } else {
    // Sin sensores: por tiempo y velocidad ordenada (aproximado)
    dIzq = velocidadRueda(velIzq) * FACTOR_IZQ * dt;
    dDer = velocidadRueda(velDer) * FACTOR_DER * dt;
  }
  leidoIzq = pi;
  leidoDer = pd;
  if (dIzq == 0 && dDer == 0) return;
  float avance = (dIzq + dDer) / 2;
  // +y hacia abajo: girar a la derecha (rueda izq. mas rapida) aumenta el rumbo
  float giro = (dIzq - dDer) / ANCHO_EJES;
  if (!sensoresVivos) giro *= AJUSTE_GIRO;
  giroTotal += giro;
  float medio = rumbo + giro / 2;
  x += avance * cos(medio);
  y += avance * sin(medio);
  rumbo = envolver(rumbo + giro);
}

// ---------------- Manejo ----------------
float ultimaDistancia = -1;
int lecturasCerca = 0;          // lecturas seguidas con algo al frente (filtra falsos ecos)

void llegar() {
  parar();
  if (estado == EN_RUTA) {
    if (conCarga) {
      cambiar(ENTREGANDO);
    } else {
      hayDestino = false;
      cambiar(LISTO);
    }
  } else {  // REGRESANDO
    x = y = 0;  // vuelve a la base: se corrige el error acumulado
    hayDestino = false;
    conCarga = false;
    cambiar(ESPERANDO_CARGA);
  }
}

void manejar() {
  float dx = destX - x, dy = destY - y;
  float dist = sqrt(dx * dx + dy * dy);
  if (dist < menorDistancia) menorDistancia = dist;
  // Llego, o se paso de largo (se alejo del destino despues de estar muy cerca)
  if (dist <= LLEGADA || (menorDistancia < 0.25 && dist > menorDistancia + PASO_DE_LARGO)) {
    llegar();
    return;
  }
  float error = envolver(atan2(dy, dx) - rumbo);
  // Histeresis: empieza a girar con un error grande y no suelta el giro hasta quedar
  // bien alineado; ya yendo derecho solo se detiene a reorientarse si se desvia mucho.
  // Con un solo limite el robot tiembla entre girar y avanzar.
  if (girando) {
    if (fabs(error) < TOLERANCIA_GIRO) girando = false;
  } else if (fabs(error) > TOLERANCIA_REGIRO) {
    girando = true;
  }
  if (girando) {
    if (inicioGiro == 0) inicioGiro = millis();
    if (millis() - inicioGiro > MAX_GIRO_MS) {
      // Los sensores de rueda no estan contando bien: no sigue dando vueltas
      parar();
      inicioGiro = 0;
      Serial.println("Giro demasiado largo: revisa los sensores de rueda");
      enviarError("LOCALIZATION_LOST");
      calibrado = false;
      cambiar(ERROR_);
      return;
    }
    // Gira en su lugar, mas lento cerca del angulo. Error positivo = derecha (+y abajo)
    int v = fabs(error) > 0.8 ? VEL_GIRO : VEL_GIRO_MIN;
    if (error > 0) ruedas(v, -v);
    else           ruedas(-v, v);
    return;
  }
  inicioGiro = 0;
  if (lecturasCerca >= LECTURAS_PARA_PARAR) {
    parar();
    estadoAntesObstaculo = estado;
    obstaculo = true;
    cambiar(OBSTACULO);
    return;
  }
  int c = (int)(CORRECCION * error);
  // Frena al llegar: la velocidad baja con la distancia que falta, sin pasar de un minimo
  int vel = VEL_AVANCE;
  if (dist < 0.30) vel = max((int)(VEL_AVANCE * dist / 0.30), VEL_AVANCE * 6 / 10);
  ruedas(vel + c, vel - c);
}

// ---------------- Control manual (pagina web en http://192.168.4.1) ----------------
// Mientras se mantiene un boton, el telefono manda /m?i=..&d=.. cada 150 ms.
// Si deja de llegar por 400 ms, el robot se detiene solo.
WebServer web(80);
int manIzq = 0, manDer = 0;
unsigned long ultimoManual = 0;

bool manualActivo() { return ultimoManual && millis() - ultimoManual < 400; }

const char PAGINA[] PROGMEM = R"HTML(<!DOCTYPE html>
<html lang="es"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1,user-scalable=no">
<title>Control del robot</title>
<style>
:root{--fondo:#f4f1ea;--texto:#1d1d1b;--boton:#ffffff;--borde:#cfc8b8;--activo:#e8a33d;--alto:#c8423b}
@media (prefers-color-scheme:dark){:root{--fondo:#1b1a18;--texto:#f1ede4;--boton:#2a2825;--borde:#4a463f;--activo:#d08a25;--alto:#b23a33}}
*{box-sizing:border-box;-webkit-user-select:none;user-select:none;-webkit-tap-highlight-color:transparent}
body{margin:0;padding:16px;background:var(--fondo);color:var(--texto);font-family:system-ui,sans-serif;text-align:center}
h1{font-size:20px;margin:4px 0 2px}
#estado{font-size:15px;min-height:22px;margin-bottom:14px;opacity:.8}
.pad{display:grid;grid-template-columns:repeat(3,1fr);gap:10px;max-width:330px;margin:0 auto}
button{font-size:30px;height:92px;border-radius:18px;border:2px solid var(--borde);background:var(--boton);color:var(--texto);touch-action:none}
button.on{background:var(--activo);border-color:var(--activo);color:#fff}
#alto{background:var(--alto);border-color:var(--alto);color:#fff;font-size:18px;font-weight:600}
label{display:block;margin:22px auto 6px;font-size:15px}
input[type=range]{width:100%;max-width:330px}
p{font-size:13px;opacity:.7;max-width:330px;margin:16px auto 0}
</style></head><body>
<h1>Control del robot</h1>
<div id="estado">Conectando...</div>
<div class="pad">
<span></span><button data-i="1" data-d="1">&#9650;</button><span></span>
<button data-i="-1" data-d="1">&#9664;</button><button id="alto">ALTO</button><button data-i="1" data-d="-1">&#9654;</button>
<span></span><button data-i="-1" data-d="-1">&#9660;</button><span></span>
</div>
<label>Velocidad: <b id="vtxt">170</b></label>
<input id="vel" type="range" min="90" max="255" value="170">
<p>Mant&eacute;n presionado un bot&oacute;n para moverlo. Al soltar se detiene. Hacia adelante frena solo si hay algo a menos de 15 cm.</p>
<script>
var vel=document.getElementById('vel'),vtxt=document.getElementById('vtxt'),est=document.getElementById('estado');
var dir=null,timer=null;
vel.oninput=function(){vtxt.textContent=vel.value};
function enviar(i,d){fetch('/m?i='+i+'&d='+d).then(function(r){return r.text()}).then(function(t){est.textContent=t}).catch(function(){est.textContent='Sin conexión con el robot'})}
function mandar(){var v=+vel.value;if(dir){enviar(dir[0]*v,dir[1]*v)}}
function iniciar(b){dir=[+b.dataset.i,+b.dataset.d];b.classList.add('on');mandar();clearInterval(timer);timer=setInterval(mandar,150)}
function soltar(){clearInterval(timer);timer=null;dir=null;document.querySelectorAll('button.on').forEach(function(b){b.classList.remove('on')});enviar(0,0)}
document.querySelectorAll('button[data-i]').forEach(function(b){
b.addEventListener('pointerdown',function(e){e.preventDefault();b.setPointerCapture(e.pointerId);iniciar(b)});
b.addEventListener('pointerup',soltar);b.addEventListener('pointercancel',soltar);b.addEventListener('contextmenu',function(e){e.preventDefault()})});
document.getElementById('alto').addEventListener('pointerdown',function(e){e.preventDefault();soltar()});
setInterval(function(){if(!dir)enviar(0,0)},1000);
</script></body></html>)HTML";

void paginaControl() { web.send_P(200, "text/html", PAGINA); }

void comandoManual() {
  bool ocupado = estado == EN_RUTA || estado == REGRESANDO || estado == OBSTACULO;
  int i = constrain(web.arg("i").toInt(), -255, 255);
  int d = constrain(web.arg("d").toInt(), -255, 255);
  String r;
  if (ocupado) {
    r = "El robot va en ruta: usa PARO en la app";
  } else if (i == 0 && d == 0) {
    manIzq = manDer = 0;
    ultimoManual = 0;
    r = "Detenido";
  } else {
    manIzq = i;
    manDer = d;
    ultimoManual = millis();
    r = "Moviendo";
  }
  if (ultimaDistancia > 0) r += " | frente: " + String(ultimaDistancia, 0) + " cm";
  else r += " | frente: libre";
  web.send(200, "text/plain", r);
}

// Aplica el control manual; devuelve true si esta activo
bool manejarManual() {
  if (!manualActivo()) return false;
  int i = manIzq, d = manDer;
  // Hacia adelante (las dos ruedas al frente) frena ante un obstaculo
  if (i > 0 && d > 0 && ultimaDistancia > 0 && ultimaDistancia < DISTANCIA_PARO) i = d = 0;
  ruedas(i, d);
  return true;
}

const char* motivoReinicio() {
  switch (rtc_get_reset_reason(0)) {
    case 1: return "encendido";
    case 15: return "BAJO VOLTAJE (brownout): los motores bajaron la alimentacion";
    case 12: return "reinicio por software";
    case 7: case 8: case 9: case 11: case 13: case 14: case 16: return "watchdog (programa trabado)";
    default: return "otro";
  }
}

// ---------------- Arranque y ciclo ----------------
void setup() {
  Serial.begin(115200);
  for (int p : {PIN_AIN1, PIN_AIN2, PIN_BIN1, PIN_BIN2, PIN_TRIG}) {
    pinMode(p, OUTPUT);
    digitalWrite(p, LOW);
  }
  ledcSetup(CANAL_A, 1000, 8); ledcAttachPin(PIN_PWMA, CANAL_A);
  ledcSetup(CANAL_B, 1000, 8); ledcAttachPin(PIN_PWMB, CANAL_B);
  parar();
  pinMode(PIN_ECHO, INPUT);
  pinMode(PIN_RUEDA_IZQ, INPUT_PULLDOWN);  // sin sensor, no capta ruido
  pinMode(PIN_RUEDA_DER, INPUT_PULLDOWN);
  attachInterrupt(digitalPinToInterrupt(PIN_RUEDA_IZQ), isrIzq, RISING);
  attachInterrupt(digitalPinToInterrupt(PIN_RUEDA_DER), isrDer, RISING);

  // Red propia RobotCarga (192.168.4.1) y ademas la red de la casa (192.168.1.50).
  // Con las dos, la radio usa el canal de la red de la casa.
  WiFi.mode(RED_CASA[0] ? WIFI_AP_STA : WIFI_AP);
  WiFi.softAP(RED, CLAVE, 11);
  WiFi.setSleep(false);
  if (RED_CASA[0]) {
    WiFi.config(IP_CASA, IPAddress(192, 168, 1, 1), IPAddress(255, 255, 255, 0), IPAddress(192, 168, 1, 1));
    WiFi.begin(RED_CASA, CLAVE_CASA);
    Serial.printf("Conectando a la red de la casa %s", RED_CASA);
    unsigned long t0 = millis();
    while (WiFi.status() != WL_CONNECTED && millis() - t0 < 15000) { delay(250); Serial.print("."); }
    if (WiFi.status() == WL_CONNECTED) {
      WiFi.setAutoReconnect(true);
      Serial.printf("\nEn la red de la casa: http://%s\n", WiFi.localIP().toString().c_str());
    } else {
      // Sin la red de la casa deja de buscarla: buscar interrumpe la red RobotCarga
      WiFi.disconnect(true);
      WiFi.mode(WIFI_AP);
      WiFi.softAP(RED, CLAVE, 11);
      Serial.println("\nNo se encontro la red de la casa: solo RobotCarga");
    }
  }
  ws.begin();
  ws.onEvent(alEventoWs);
  // Si el telefono se va sin cerrar (se le acaba la senal), se entera en ~8 s y frena
  ws.enableHeartbeat(4000, 2000, 2);
  web.on("/", paginaControl);
  web.on("/m", comandoManual);
  web.begin();
  iniciarApi();

  Serial.println("\n== Robot mini ==");
  Serial.printf("Motivo del arranque: %s\n", motivoReinicio());
  Serial.println("Control manual: http://192.168.4.1 (red RobotCarga) o http://192.168.1.50 (red de la casa)");
  Serial.printf("Red WiFi: %s  clave: %s\n", RED, CLAVE);
  Serial.printf("En la app, IP del robot: %s  (puerto 81)\n", WiFi.softAPIP().toString().c_str());
  desdeEstado = millis();
}

unsigned long ultimoControl = 0, ultimoStatus = 0, ultimoSonar = 0;

void loop() {
  ws.loop();
  web.handleClient();
  unsigned long ahora = millis();

  if (ahora - ultimoSonar >= 100) {
    ultimoSonar = ahora;
    ultimaDistancia = distanciaCm();
    bool cerca = ultimaDistancia > 0 && ultimaDistancia < DISTANCIA_PARO;
    lecturasCerca = cerca ? min(lecturasCerca + 1, 10) : 0;
  }

  if (ahora - ultimoControl >= 50) {
    ultimoControl = ahora;
    actualizarPosicion();
    switch (estado) {
      case EN_RUTA:
      case REGRESANDO:
        manejar();
        break;
      case OBSTACULO:
        if (lecturasCerca == 0) {
          obstaculo = false;
          cambiar(estadoAntesObstaculo);
        } else if (ahora - desdeEstado >= ESPERA_OBSTACULO_MS) {
          enviarError("OBSTACLE_TIMEOUT");
          obstaculo = false;
          cambiar(ERROR_);
        }
        break;
      case ENTREGANDO:
        if (ahora - desdeEstado >= ESPERA_RETIRO_MS) regresar();
        if (!manejarManual()) parar();
        break;
      default:
        if (!manejarManual()) parar();
        break;
    }
    aplicarMotores();
  }

  // Pruebas desde el Monitor Serie (sin app): i = rueda izq., d = rueda der., cada una 1.5 s adelante
  if (Serial.available()) {
    char c = Serial.read();
    if ((c == 'i' || c == 'd') && (estado == LISTO || estado == ESPERANDO_CARGA || estado == PARO)) {
      noInterrupts(); long a0 = pulsosIzq, b0 = pulsosDer; interrupts();
      Serial.printf("Prueba: solo rueda %s ADELANTE 1.5 s\n", c == 'i' ? "IZQUIERDA" : "DERECHA");
      if (c == 'i') ruedas(170, 0); else ruedas(0, 170);
      unsigned long t0 = millis();
      while (millis() - t0 < 1500) { ws.loop(); aplicarMotores(); delay(50); }
      parar();
      noInterrupts(); long a1 = pulsosIzq, b1 = pulsosDer; interrupts();
      leidoIzq = a1; leidoDer = b1;  // no cuenta como avance del robot
      Serial.printf("  pulsos izq: %ld  der: %ld\n", a1 - a0, b1 - b0);
    } else if ((c == 'f' || c == 'g') && (estado == LISTO || estado == ESPERANDO_CARGA || estado == PARO)) {
      // Calibracion en el piso: f = avanza 3 s a VEL_AVANCE, g = gira 3 s a VEL_GIRO.
      // Imprime lo que el robot CREE que se movio; se compara con lo medido.
      float x0 = x, y0 = y, g0 = giroTotal;
      Serial.printf("Calibracion: %s 3 s\n", c == 'f' ? "AVANZA" : "GIRA a la derecha");
      unsigned long t0 = millis(), u = 0;
      while (millis() - t0 < 3000) {
        ws.loop(); web.handleClient();
        if (millis() - u >= 50) {
          u = millis();
          if (c == 'f') {
            ultimaDistancia = distanciaCm();
            if (ultimaDistancia > 0 && ultimaDistancia < DISTANCIA_PARO) { Serial.println("  obstaculo: se detiene"); break; }
            ruedas(VEL_AVANCE, VEL_AVANCE);
          } else {
            ruedas(VEL_GIRO, -VEL_GIRO);
          }
          actualizarPosicion();
          aplicarMotores();
        }
      }
      parar();
      actualizarPosicion();
      float d = sqrt((x - x0) * (x - x0) + (y - y0) * (y - y0));
      if (c == 'f') {
        Serial.printf("  el robot cree que avanzo: %.1f cm\n", d * 100);
        Serial.printf("  mide con una regla lo que avanzo de verdad (R cm): V_MAX_RUEDA nuevo = %.2f * R / %.1f\n", V_MAX_RUEDA, d * 100);
      }
      else {
        float g = (giroTotal - g0) * 180 / PI;
        Serial.printf("  el robot cree que giro: %.0f grados\n", g);
        Serial.printf("  mide cuantos grados giro de verdad (G): AJUSTE_GIRO nuevo = %.2f * G / %.0f\n", AJUSTE_GIRO, g);
      }
    } else if (c == 'a' && (estado == LISTO || estado == ESPERANDO_CARGA || estado == PARO)) {
      // Salida analogica A0 de los F249 (izq. en D34, der. en VN/GPIO39):
      // 5 s gira la rueda izquierda y 5 s la derecha; imprime minimo y maximo
      Serial.println("A0 de los sensores (0-4095): 5 s rueda IZQ., 5 s rueda DER.");
      unsigned long t0 = millis();
      while (millis() - t0 < 10000) {
        bool izq = millis() - t0 < 5000;
        if (izq) ruedas(170, 0); else ruedas(0, 170);
        aplicarMotores();
        int minI = 4095, maxI = 0, minD = 4095, maxD = 0;
        unsigned long v0 = millis();
        while (millis() - v0 < 250) {
          int a = analogRead(PIN_A0_IZQ), b = analogRead(PIN_A0_DER);
          minI = min(minI, a); maxI = max(maxI, a);
          minD = min(minD, b); maxD = max(maxD, b);
          delayMicroseconds(500);
        }
        ws.loop();
        Serial.printf("  gira %s | A0 izq: %4d - %4d   A0 der: %4d - %4d\n",
                      izq ? "IZQ" : "DER", minI, maxI, minD, maxD);
      }
      parar();
      noInterrupts(); leidoIzq = pulsosIzq; leidoDer = pulsosDer; interrupts();
    } else if (c == 's') {
      // Senal de los sensores durante 10 s: gira las ruedas con la mano
      Serial.println("Sensores 10 s (gira las ruedas a mano): nivel D18 / RX2 y pulsos");
      unsigned long t0 = millis();
      while (millis() - t0 < 10000) {
        ws.loop();
        noInterrupts(); long a = pulsosIzq, b = pulsosDer; interrupts();
        // Lee cada pin con pull-up y con pull-down: si cambia, el cable esta suelto
        pinMode(PIN_RUEDA_IZQ, INPUT_PULLUP); pinMode(PIN_RUEDA_DER, INPUT_PULLUP);
        delayMicroseconds(200);
        int izqUp = digitalRead(PIN_RUEDA_IZQ), derUp = digitalRead(PIN_RUEDA_DER);
        pinMode(PIN_RUEDA_IZQ, INPUT_PULLDOWN); pinMode(PIN_RUEDA_DER, INPUT_PULLDOWN);
        delayMicroseconds(200);
        int izqDown = digitalRead(PIN_RUEDA_IZQ), derDown = digitalRead(PIN_RUEDA_DER);
        auto txt = [](int up, int down) {
          return up != down ? "SUELTO (no llega senal)" : (up ? "senal 1" : "senal 0");
        };
        Serial.printf("  izq: %s pulsos %ld   |   der: %s pulsos %ld\n",
                      txt(izqUp, izqDown), a, txt(derUp, derDown), b);
        delay(250);
      }
      noInterrupts(); leidoIzq = pulsosIzq; leidoDer = pulsosDer; interrupts();
    }
  }

  // Diagnostico mientras se mueve
  static unsigned long ultimoDiag = 0;
  if ((estado == EN_RUTA || estado == REGRESANDO) && ahora - ultimoDiag >= 300) {
    ultimoDiag = ahora;
    noInterrupts(); long pi = pulsosIzq, pd = pulsosDer; interrupts();
    Serial.printf("x=%.2f y=%.2f rumbo=%.0f grados  destino=(%.2f, %.2f)  pulsos izq=%ld der=%ld  dist=%.0f cm\n",
                  x, y, rumbo * 180 / PI, destX, destY, pi, pd, ultimaDistancia);
  }

  // La app da por perdida la conexion si pasan 5 s sin mensajes
  if (ahora - ultimoStatus >= 250) {
    ultimoStatus = ahora;
    enviarStatus();
  }
}
