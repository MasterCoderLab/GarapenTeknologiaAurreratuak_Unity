# A13 — Ruta de revisión manual (Ion)

**Sin tocar tu partida:** en el menú `ECLIPSE/QA`, abre una sesión QA (partida y preferencias aisladas) antes de entrar en Play. Tu partida real (`eclipse_partida.json`, `6200c874…`) no se ha modificado en A13.

**Lo que yo no he podido comprobar:**
- **Un DualSense físico:** todo lo he probado con mandos simulados (HID por USB y por Bluetooth, el joystick SDL de Linux y un mando genérico).
- **Las esclusas dentro de las misiones:** M1–M3 usan el kit de la Asset Store, así que allí no hay capturas (cláusula de IA del EULA). La esclusa sí la vi en `04_BorrokaProba`, con piezas propias. En las misiones la he comprobado solo con datos: posiciones, estados, tiempos y memoria.

Coordenadas: pies de HypJo. Yaw en grados (0 = +z, 90 = +x).

## 1. DualSense físico (lo que solo puedes probar tú)

**Para jugar en el Editor:** Unity queda abierto en `00_Hasiera`. Conecta el mando (antes o durante Play) y pulsa Play con la ventana de Unity delante. El mando llega al juego aunque el foco esté en otra vista del Editor (ajuste por defecto del Input System). Si cambias a otra aplicación, Unity desactiva el mando hasta que vuelvas. Sin sesión QA, el Play usa y guarda **tu partida real**; para probar sin tocarla, abre antes una sesión desde `ECLIPSE/QA`.

| # | Qué comprobar | Cómo | Resultado esperado |
|---|---|---|---|
| A | **USB, sin hacer nada en el sistema** | Conecta el mando por cable y abre `00_Hasiera` en Play | Fedora no deja a Unity leer `/dev/hidraw*` (solo root), así que Unity lo ve como joystick SDL «DualSense». El puente `DualSenseLinuxZubia` lo convierte en un mando «ECLIPSE_DualSense_Linux». El menú se mueve con la cruceta, ✕ acepta y ○ vuelve. Los iconos del HUD pasan a PlayStation |
| B | **Gatillos L2 y R2 (SDL)** | En una misión: L2 apunta y R2 dispara | En SDL los gatillos empiezan en un valor falso hasta que se tocan por primera vez. El puente espera al reposo real, así que **si la primera pulsación no hace nada, es eso**: a partir de la segunda deben ir bien. Avísame si fallan siempre |
| C | **Bluetooth** | Empareja el mando en GNOME (PS + Create hasta que parpadee) y repite A | Igual que por USB (SDL). **Sin vibración**: Unity no la admite ni por Bluetooth ni en SDL |
| D | **Vibración (USB con la regla udev, sección 2)** | AUKERAK → KONTROLAK → BIBRAZIOA (ajustar el valor da una vibración de prueba). En misión: disparar, bloquear o hacer una parada con la katana, y recibir daño | Vibra en las cuatro situaciones. Con BIBRAZIOA en ITZALITA no vibra nunca |
| E | **Panel táctil** | Púlsalo en una misión (solo con la regla udev) | Abre el inventario. En SDL el panel táctil no llega a Unity: el inventario se abre desde el mapa (Create) cambiando de pestaña con L1/R1 |
| F | **Sensibilidad y zonas muertas** | AUKERAK → KONTROLAK: «MANDOA: SENTIKORTASUN HORIZONTALA / BERTIKALA», «EZKERREKO / ESKUINEKO MAKILA: ZONA HILA» | Cada valor cambia solo su eje o su stick. Con la zona muerta al 15 % (por defecto), un mando con algo de deriva no mueve la cámara en reposo. Si la tuya deriva, súbela |
| G | **Avisos que siguen al último dispositivo** | Toca el teclado y luego el mando, delante de una puerta o un NPC | Con el teclado, «[E]»; con el mando, △. Lo mismo en diálogos, paneles, pausa y «Saltatu» de las cinemáticas |
| H | **Diálogos con el mando** | Habla con el profesor (M1) | La cruceta ↑↓ elige respuesta y ✕ confirma. **Corregido en A13:** antes, si saltabas el texto con ✕, las respuestas no aparecían hasta pulsar ↑↓ |
| I | **Partida entera sin teclado ni ratón** | `00_Hasiera` → PARTIDA BERRIA con ✕ | La hizo el robot con el mando virtual (sección 3). Interesa tu sensación con el mando real: comodidad, sensibilidad y si algún botón te resulta raro |

**Disposición PS5** (la misma que se ve en AUKERAK → KONTROLAK):

| Acción | Botón |
|---|---|
| Mover / mirar | Stick izquierdo / stick derecho |
| Correr | L1 (mantener) o L3 (alternar) |
| Agacharse / saltar | ○ (alternar) / ✕ |
| Usar (puertas, terminales, NPC, esclusas) | △ |
| Apuntar · katana: bloqueo y parada | L2 |
| Disparar · katana: toque = combo, mantener = golpe pesado | R2 |
| Recargar | □ |
| EMP · fusil · katana / siguiente arma | Cruceta ← ↑ → / R1 |
| Linterna / cámara 1.ª–3.ª persona | Cruceta ↓ / R3 |
| Mapa / inventario | Create / panel táctil (o pestañas L1/R1 desde el mapa) |
| Pausa (guardar, continuar) | Options |
| Menús y paneles | Cruceta, ✕ acepta, ○ vuelve, L1/R1 pestañas |
| Saltar cinemática | ○ u Options |

## 2. Regla udev opcional (vibración y panel táctil por USB)

No la he aplicado: necesita `sudo` y cambia la configuración del sistema. Es la misma regla que instala Steam (`steam-devices`). Da acceso a los DualSense (`054c:0ce6`) y DualSense Edge (`054c:0df2`) solo al usuario con sesión activa:

```bash
sudo tee /etc/udev/rules.d/70-eclipse-dualsense.rules >/dev/null <<'EOF'
KERNEL=="hidraw*", ATTRS{idVendor}=="054c", ATTRS{idProduct}=="0ce6", MODE="0660", TAG+="uaccess"
KERNEL=="hidraw*", KERNELS=="*054C:0CE6*", MODE="0660", TAG+="uaccess"
KERNEL=="hidraw*", ATTRS{idVendor}=="054c", ATTRS{idProduct}=="0df2", MODE="0660", TAG+="uaccess"
KERNEL=="hidraw*", KERNELS=="*054C:0DF2*", MODE="0660", TAG+="uaccess"
EOF
sudo udevadm control --reload-rules && sudo udevadm trigger
```

Desconecta y vuelve a conectar el mando. Con la regla, Unity usa el `DualSenseGamepadHID` nativo, con vibración por USB y panel táctil. Para quitarla: `sudo rm /etc/udev/rules.d/70-eclipse-dualsense.rules`, y después el mismo `udevadm`.

## 3. Comprobado con el mando virtual (Pipeline, sesión QA aislada)

Robot con el mando virtual de la herramienta QA (`ECLIPSE_QA_Mandoa`): sticks, gatillos, cruceta y botones, sin teclado ni ratón. Datos en `~/ECLIPSE_babeskopia/a13_20261129/informes/bot_*.json`.

| Paso | Con el mando | Resultado |
|---|---|---|
| Menú principal | Cruceta y ✕ en PARTIDA BERRIA | Intro `A11_Sarrera`; ○ la salta; M1 a los 13,5 s. HUD en modo mando |
| Esclusa bloqueada (M1) | △ delante de la puerta, con los objetivos sin cumplir. Para llegar, QA coloca a HypJo delante: la barrera J6 lo impide en juego | Puerta cerrada, rótulo «Esklusa blokeatuta · 2. SEKTOREA · ENERGIA» y en el HUD «SARBIDEA BLOKEATUTA · …» con el objetivo pendiente |
| M1 | Sticks para moverse y apuntar, L2/R2, △ con el profesor y los terminales; respuestas con la cruceta y ✕ | Objetivos `irakaslea`, `kodea` y `segurtasuna` cumplidos. Una muerte real y reaparición |
| M1 → M2 | △ abre; stick izquierdo para entrar | Carga 3,19 s, activación 1,30 s; llega a M2 y sale de la esclusa |
| JARRAITU (M2) | ✕ en el menú (dos veces, tras el apagado) | Aparece dentro de la esclusa de llegada (0, 0, −0,3), con la puerta abierta; munición, vida y objetivos recuperados |
| M2 | □ recarga (añadido al robot tras 6 muertes reales sin recargar); ○ agacharse bajo el tubo de la pasarela, en los dos sentidos | `fusibleak2`, `pasabidea` y `sarea` cumplidos |
| M2 → M3 | △ y stick | Carga 3,20 s, activación 1,01 s |
| Pausa | Options → cruceta hasta MISIOA BERRABIARAZI → ✕ → confirmación (EZ por defecto) → ↑ BAI → ✕ | M3 se recarga en 2,8 s, en la esclusa de llegada |
| M3 | Igual que en M1; documento Protocol Zero con △ y ○ | `behea`, `iparra`, `hegoa`, `egia` y `protokoloa` en 97 s |
| Zona del jefe | L2/R2 y sticks contra los guardias y el jefe | Mata a los guardias con el mando (Creep Bortitza, soldado corrompido; combo ×2). **Al jefe lo derrota la herramienta QA:** en 843 s el robot solo le quitó 6 de 2200 puntos (no esquiva ni para; el equilibrio del jefe se midió en A12) |
| Salida final | Stick a través de la puerta del jefe (ya abierta) hasta la nave | `07_AmaieraZinematika` y pantalla de victoria (la cinemática terminó antes de que el robot pudiera saltarla) |
| Saltar cinemática | ○ en `07_AmaieraZinematika` (prueba aparte en la misma sesión) | Pantalla de victoria a los 0,2 s |
| Victoria → menú | ✕ en HASIERARA | `00_Hasiera`; partida marcada como terminada (8084 puntos, 10 bajas) y PARTIDA BERRIA seleccionada |

**Otras comprobaciones:**
- EditMode: 211 superados y 2 inconclusos (solo en batch).
- Consola sin errores del juego; el único error de la sesión vino de un script mío de diagnóstico, fuera del proyecto.
- Partida real `6200c874…`, escenas oficiales, datos de luz, `ProjectSettings` y `Packages` sin cambios (hashes).

**Ayudas de QA (no son del juego):**
- Tras 7 muertes reales en M1–M2, el robot rellena la vida de HypJo cuando baja del 50 %. Esquivar no es lo que se prueba aquí, y las muertes y reapariciones ya estaban comprobadas.
- El robot calcula su camino con el NavMesh y lo ajusta en tres sitios: los huecos de las barreras J6, la pared de la sala de inicio de M3 y el interior de la esclusa (sin NavMesh a propósito, para que no entren enemigos). Todos los movimientos son igualmente con el stick.

## 4. Esclusas entre misiones

| # | Qué comprobar | Dónde | Resultado esperado |
|---|---|---|---|
| J | **Esclusa de salida, bloqueada** | M1, fondo este (x 86–93, z 78) | Antes de terminar la misión, la barrera de energía J6 ya impide llegar. Si llegaras: luces rojas, rótulo «SARBIDEA BLOKEATUTA» y, al pulsar △, sonido de denegación y el objetivo pendiente en el HUD |
| K | **Desbloqueo y apertura** | M1 con la misión terminada; M2 con la red activada (x 82–89, z 84) | Luces verdes y △ abre: cerrojos, barra central y dos hojas, con sonido hidráulico y metálico. Dentro: niebla y luz ámbar; la puerta trasera se cierra |
| L | **Paso a la misión siguiente** | Dentro de la esclusa | Sin teletransporte: mientras la esclusa cicla (unos 3 s de carga, ventilación y presión), la escena siguiente se carga oculta; un parpadeo corto y apareces dentro de la esclusa gemela, en la misma posición relativa y mirando igual. Se abre la puerta delantera y sales al sector nuevo |
| M | **Rótulos** | A ambos lados de cada esclusa | «2. SEKTOREA · ENERGIA», «3. SEKTOREA · ERREAKTOREA» y el sector de procedencia por dentro; código E-12 / E-23 |
| N | **Continuar, reiniciar y reaparecer** | Guarda en M2 o M3 y usa JARRAITU, o pausa → MISIOA BERRABIARAZI; muere en M2 | La partida guardada no tiene posición: la misión empieza siempre en su inicio, que ahora es la esclusa de llegada. Apareces dentro y la puerta delantera se abre a los 0,9 s, sin ciclo. Al morir en M2 o M3, reapareces en ese mismo inicio (dentro de la esclusa, con la puerta ya abierta; los enemigos no pueden entrar). Junto al jefe, como antes, en la entrada de su zona |
| O | **Salida final** | M3 | Sin cambios: puerta del jefe → pasillo → nave → cinemática |

## 5. Corregido durante la validación

- **Diálogos con ✕/E (A13.1):** al saltar el texto, las respuestas no aparecían y ✕ no confirmaba hasta pulsar ↑↓. Ahora salen al momento (`NarratibaKudeatzailea.IdazketaOsatu`). Venía de antes de A13.
- **NavMesh de la misión anterior (A13.2):** `MisioEdukiKargatzailea` registraba el NavMesh de cada misión y no lo quitaba nunca. Al cambiar de misión (por esclusa, JARRAITU o reinicio) quedaba activo el de la misión anterior: en la sala de inicio de M3, el de M2 «atravesaba» una pared, y enemigos y aliados podían calcular rutas por ahí. Ahora el componente de cada misión lo quita al descargarse (`BorrokaDemoa.NavMeshKendu`). Comprobado: M3 tras la esclusa tiene 2219 vértices, los mismos que M3 cargada sola (antes se sumaban los 2610 de M2). Venía de A4; Unity lo avisaba como «leaked navmesh data». Al salir de Play queda un único aviso: el de la escena abierta, que Unity limpia antes de que se ejecute `OnDestroy`.

## 6. Observaciones (sin cambiar)

- **NavMesh en las barreras J6 de M1 y M2:** queda un hueco de 0,75 m también con la barrera abierta, porque el NavMesh se horneó con ella cerrada. En M1 está en x 72,0–72,5, z 99,4; en M2, en x 68,25–68,75, z 65,6. HypJo pasa sin problema; los enemigos con NavMesh no lo cruzan. No lo he rehorneado (A13 no admite horneados). Se corrige horneando el NavMesh con las barreras desactivadas.
- **EMP al cambiar de misión:** empieza siempre con 8/24 (regla de A9: el EMP se crea en cada misión, y el fusil y el inventario pasan por la sesión). Con las esclusas sigue igual: no es un cambio de A13.
- **Pasarela del terminal `pasabidea` (M2):** se llega agachado (○) bajo el tubo de x ≈ 58,1; el robot lo hizo con el mando en ambos sentidos. Es el refugio que ya documentó A10.4 (D4).

## 7. Qué decides tú

1. **Regla udev** (sección 2): opcional; solo hace falta para la vibración y el panel táctil en Fedora.
2. **Disposición de botones:** si algún botón te resulta incómodo con el mando real, se cambia en `KontrolTaula.cs` y la pestaña KONTROLAK se actualiza sola.
3. **Commit** (tuyo), con el mensaje del informe final.
