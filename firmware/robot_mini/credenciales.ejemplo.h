// Copiar este archivo como credenciales.h (en la misma carpeta) y llenarlo.
// credenciales.h no se sube a git. Sin el, el robot solo usa su red RobotCarga.
const char* RED_CASA = "NombreDeTuRed";   // solo redes de 2.4 GHz
const char* CLAVE_CASA = "ClaveDeTuRed";
const IPAddress IP_CASA(192, 168, 1, 50); // IP fija libre en tu red

// Robot conectado (opcional, se usa con USAR_API = true en robot_mini.ino).
// URL_API: la computadora donde corre la API, vista desde el robot.
//   - En la red de la casa: la IP de la computadora, por ejemplo http://192.168.1.70:5150
//   - Sin red de casa (feria): conectar la laptop a la red RobotCarga; suele quedar en http://192.168.4.2:5150
// CLAVE_API: la que regresa POST /api/robots/{id}/clave (solo se muestra una vez).
#define URL_API "http://192.168.1.70:5150"
#define CLAVE_API "lcw_1_pega_aqui_la_clave"
