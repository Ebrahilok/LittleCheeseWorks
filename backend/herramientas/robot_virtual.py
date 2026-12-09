"""Robot virtual: hace lo mismo que el ESP32 con USAR_API = true, pero desde la computadora.

Manda su estado a POST /api/dispositivo/telemetria una vez por segundo (con la clave del robot
en X-Robot-Key) mientras va de la base a los puntos guardados y regresa. Sirve para probar el
tablero de la feria (/feria/) sin el robot físico, y de respaldo si el robot falla ese día.

Uso (solo Python 3, sin instalar nada):
    python robot_virtual.py --api http://localhost:5150 --clave lcw_1_... --destinos 1.5,1.5 0.3,1.7
Los destinos van en metros desde la base, igual que los manda el robot real.
"""
import argparse
import json
import math
import random
import time
import urllib.error
import urllib.request

VELOCIDAD = 0.15        # m/s, parecido al robot mini
INTERVALO = 1.0         # s entre lecturas


def publicar(api, clave, ruta, cuerpo):
    req = urllib.request.Request(
        api.rstrip("/") + ruta, data=json.dumps(cuerpo).encode(), method="POST",
        headers={"Content-Type": "application/json", "X-Robot-Key": clave})
    try:
        with urllib.request.urlopen(req, timeout=3) as r:
            return r.status
    except urllib.error.HTTPError as e:
        return e.code
    except OSError:
        return None


def main():
    p = argparse.ArgumentParser(description="Robot virtual para probar la API y el tablero de la feria.")
    p.add_argument("--api", default="http://localhost:5150")
    p.add_argument("--clave", required=True, help="La que regresa POST /api/robots/{id}/clave")
    p.add_argument("--destinos", nargs="+", default=["1.4,1.4", "0.2,1.5", "1.5,0.3"],
                   help="x,y en metros desde la base")
    p.add_argument("--vueltas", type=int, default=0, help="0 = sin fin")
    a = p.parse_args()
    destinos = [tuple(float(v) for v in d.split(",")) for d in a.destinos]

    x = y = rumbo = 0.0
    vuelta = 0

    def enviar(estado, carga, obstaculo=False):
        cuerpo = {"estado": estado, "x": round(x, 3), "y": round(y, 3), "rumbo": round(rumbo, 3),
                  "distanciaCm": 9.0 if obstaculo else round(random.uniform(35, 180), 1),
                  "conCarga": carga, "obstaculo": obstaculo, "version": "virtual"}
        codigo = publicar(a.api, a.clave, "/api/dispositivo/telemetria", cuerpo)
        print(f"{estado:<16} x={x:5.2f} y={y:5.2f}  -> HTTP {codigo}")
        if codigo == 401:
            raise SystemExit("La API rechazó la clave. Genera una nueva con POST /api/robots/{id}/clave.")
        time.sleep(INTERVALO)

    def ir(tx, ty, estado, carga):
        nonlocal x, y, rumbo
        rumbo = math.atan2(ty - y, tx - x)
        obstaculo_en = random.random() < 0.3 and estado == "EN_RUTA"
        while math.hypot(tx - x, ty - y) > 0.05:
            if obstaculo_en and math.hypot(tx - x, ty - y) < 0.6:
                for _ in range(3):
                    enviar("OBSTACULO", carga, True)
                obstaculo_en = False
            paso = min(VELOCIDAD * INTERVALO, math.hypot(tx - x, ty - y))
            x += math.cos(rumbo) * paso
            y += math.sin(rumbo) * paso
            enviar(estado, carga)

    enviar("ESPERANDO_CARGA", False)
    while a.vueltas == 0 or vuelta < a.vueltas:
        tx, ty = destinos[vuelta % len(destinos)]
        enviar("LISTO", True)
        ir(tx, ty, "EN_RUTA", True)
        for _ in range(4):
            enviar("ENTREGANDO", True)
        ir(0, 0, "REGRESANDO", False)
        for _ in range(3):
            enviar("ESPERANDO_CARGA", False)
        vuelta += 1


if __name__ == "__main__":
    try:
        main()
    except KeyboardInterrupt:
        pass
