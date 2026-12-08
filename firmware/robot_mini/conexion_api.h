// Robot conectado: manda su estado a la API (POST /api/dispositivo/telemetria)
// y sus fallas (POST /api/dispositivo/eventos), con su clave en X-Robot-Key.
//
// Corre en su propia tarea en el nucleo 0 para que una peticion lenta nunca
// detenga el control de los motores, que corre en loop() en el nucleo 1.
// Si la API no responde, el robot sigue igual: solo se pierden esas lecturas.
//
// Se activa con USAR_API = true y con URL_API y CLAVE_API en credenciales.h.
// La clave la genera un administrador en POST /api/robots/{id}/clave.
#pragma once
#include <HTTPClient.h>

// Lo que la tarea manda. loop() lo copia en tomarFoto() y la tarea lo lee.
struct FotoRobot {
  const char* estado;
  float x, y, rumbo, distanciaCm;
  int bateria;          // -1 = no se puede medir
  bool conCarga, obstaculo;
};

static FotoRobot foto = {"ESPERANDO_CARGA", 0, 0, 0, -1, -1, false, false};
static portMUX_TYPE candadoFoto = portMUX_INITIALIZER_UNLOCKED;
static QueueHandle_t colaEventos = nullptr;
static volatile int fallasSeguidas = 0;
static volatile bool apiOk = false;

// Lo llama loop() cada vez que manda el estado a la app
void tomarFoto(const FotoRobot& f) {
  portENTER_CRITICAL(&candadoFoto);
  foto = f;
  portEXIT_CRITICAL(&candadoFoto);
}

// Lo llama enviarError(): la falla se manda en la siguiente vuelta de la tarea
void avisarEventoApi(const char* codigo) {
  if (!colaEventos) return;
  char c[40];
  strncpy(c, codigo, sizeof(c) - 1);
  c[sizeof(c) - 1] = 0;
  xQueueSend(colaEventos, c, 0);   // si la cola esta llena, no espera
}

static bool hayRed() {
  return WiFi.status() == WL_CONNECTED || WiFi.softAPgetStationNum() > 0;
}

static int publicar(const char* ruta, const String& cuerpo) {
  HTTPClient http;
  http.setConnectTimeout(800);
  http.setTimeout(800);
  if (!http.begin(String(URL_API) + ruta)) return -1;
  http.addHeader("Content-Type", "application/json");
  http.addHeader("X-Robot-Key", CLAVE_API);
  int codigo = http.POST(cuerpo);
  http.end();
  return codigo;
}

static void tareaApi(void*) {
  for (;;) {
    unsigned long t0 = millis();
    if (hayRed()) {
      FotoRobot f;
      portENTER_CRITICAL(&candadoFoto);
      f = foto;
      portEXIT_CRITICAL(&candadoFoto);

      StaticJsonDocument<320> j;
      j["estado"] = f.estado;
      j["x"] = f.x;
      j["y"] = f.y;
      j["rumbo"] = f.rumbo;
      if (f.bateria >= 0) j["bateria"] = f.bateria;
      if (f.distanciaCm >= 0) j["distanciaCm"] = f.distanciaCm;
      j["conCarga"] = f.conCarga;
      j["obstaculo"] = f.obstaculo;
      j["version"] = VERSION_FIRMWARE;
      String s;
      serializeJson(j, s);
      int codigo = publicar("/api/dispositivo/telemetria", s);
      bool ok = codigo == 200;
      if (ok != apiOk || (!ok && fallasSeguidas % 30 == 0))
        Serial.printf("API: %s (HTTP %d)\n", ok ? "conectada" : "sin respuesta", codigo);
      apiOk = ok;
      fallasSeguidas = ok ? 0 : fallasSeguidas + 1;

      char evento[40];
      while (ok && xQueueReceive(colaEventos, evento, 0) == pdTRUE) {
        StaticJsonDocument<96> e;
        e["codigo"] = evento;
        String se;
        serializeJson(e, se);
        publicar("/api/dispositivo/eventos", se);
      }
    }
    // Una lectura por INTERVALO_API_MS; si la API no contesta, espera mas para no saturar la red
    unsigned long espera = fallasSeguidas > 5 ? 5000 : INTERVALO_API_MS;
    unsigned long usado = millis() - t0;
    vTaskDelay(pdMS_TO_TICKS(usado < espera ? espera - usado : 10));
  }
}

void iniciarApi() {
  if (!USAR_API) return;
  if (!URL_API[0] || !CLAVE_API[0]) {
    Serial.println("API: USAR_API es true pero faltan URL_API o CLAVE_API en credenciales.h");
    return;
  }
  colaEventos = xQueueCreate(8, 40);
  // Nucleo 0, prioridad baja: el control de motores (nucleo 1) siempre va primero
  xTaskCreatePinnedToCore(tareaApi, "api", 6144, nullptr, 1, nullptr, 0);
  Serial.printf("API: mandando el estado a %s cada %lu ms\n", URL_API, INTERVALO_API_MS);
}
