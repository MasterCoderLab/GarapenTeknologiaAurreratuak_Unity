# A11.11 — Ruta de revisión manual (Ion)

**Cómo ir a cada punto sin tocar tu partida:** menú `ECLIPSE/QA/Ikuskapen-puntuak (A11.11 + A10.4)`, botón **Joan**.
- Abre una sesión QA (partida y preferencias aisladas), abre la escena, entra en Play y coloca a HypJo en el punto.
- Al salir de Play, la sesión se verifica sola (`ECL_QA_OK` en la consola). Tu partida (`eclipse_partida.json`) no cambia.
- Para jugar la partida real desde el menú, abre `00_Hasiera` y pulsa Play **sin** usar el menú QA.

Coordenadas: pies de HypJo. Yaw en grados (0 = +z, 90 = +x).

| # | Qué comprobar | Escena | Resultado esperado |
|---|---|---|---|
| A | **Partida completa desde el menú** | `00_Hasiera` | PARTIDA BERRIA → intro (Esc la salta) → M1 en la esclusa. Comprobado con QA: M1 → M2 → M3 → cinemática final, sin duplicados ni errores |
| B | **Intro** | `A11_Sarrera` | ≈ 50 s, subtítulos, paso a M1 |
| C | **Aula 2AG3 (banco)** | `A11_Ikasgela` | Mobiliario Poly Haven + propio, monitores con Java, diagramas y errores, pizarra con fórmulas, carteles físicos 2AG3/1AG3/ZERBITZARIAK. ¿Saturado? ¿Escala? ¿Luz? |
| D | **Profesor** | banco | Escribe en la pizarra; al acercarte (≈ 4 m) se gira y te mira; E para hablar. Respuesta 3 → transformación → combate. Pregunta «Java ala Python?» (broma DAM) |
| E | **Archivo de documentos (13)** | banco | J o cruceta ← abre. W/S o ↑↓ elige, A/D o LB/RB cambia de pestaña, PgUp/PgDn o stick derecho desplaza, rueda del ratón, Esc/J/B cierra. Al cerrar, el cursor vuelve bloqueado y no se abre la pausa. **Ratón real pendiente de tu prueba** (el ratón virtual no llega con el Editor sin foco) |
| F | **Aula 2AG3 en M1** | M1 (64,55; 0,05; 3,6), yaw 90 | Versión compacta: pizarra, profesor, tableta, terminal del commit. Las camas médicas que tapaban la pizarra están ocultas |
| G | **Dra. Olano** | M1 (62,5; 0,05; 4,3), yaw 180 | Conversación con respuestas 1–4 |
| H | **Sala de servidores** | M1 (75,0; 0,05; 42,5), yaw 110 | Nueva fila de armarios en el lado este; terminal de registros al norte |
| I | **Sala de control** | M1 (56,6; 0,05; 97,0), yaw 270 | Puesto de seguridad con pantallas; terminal de emergencia |
| J | **Katana** | `04_BorrokaProba` | 3: desenvainar; clic/RT: combo de 3; mantener: ataque pesado; 1: vuelve la EMP y la katana se envaina. Opción A/B de ataques en Aukerak |
| K | **Cinemática final** | `07_AmaieraZinematika` | Completa (28 s) |
| L | **Cartel ajustado (M2)** | M2 (58,7; 0,05; 35,0), yaw 180 | TURBINAK desplazado +0,60 m y a escala 0,80 para no atravesar la columna. ¿Sigue claro a qué puerta pertenece? |
| — | **Voces en euskera (A11.12)** | puntos D y G (banco y M1) | Aukerak → AHOTSAK (A/B): B = Piper (por defecto), A = espeak y murmullo. Habla con el profesor, Olano o Lasa: cada línea tiene voz, cambia al avanzar y se corta al cerrar. La radio de Agintaritza espera a que termines la conversación |
| — | **Cierre completo (A11.12)** | punto K, o terminando M3 en una partida | Mensaje de radio con subtítulo → pantalla de victoria con epílogo según tus decisiones y estadísticas → HASIERARA vuelve al menú |
| M | **Marcha A/B** | `03_JokalariProba` | Pausa → Aukerak → IBILERA (A/B) y vuelve a cargar la escena. A = actual (113 pasos/min, paso 1,65 m); B = 154 pasos/min, paso 1,17 m, misma velocidad. Vídeo: `~/ECLIPSE_babeskopia/a11_20261127/kapturak/ibilera_ab2/ibilera_AB.mp4` |

Los puntos A10.4 (barandillas, pasamanos, luces de pasillo) siguen en el mismo menú: `docs/qa/A10_4_ikuskapen_ibilbidea.md`.

## Qué decides tú

1. **Marcha:** A (actual, por defecto) o B.
2. **Carteles físicos** frente a los antiguos de textura: ¿legibles, bien colocados y a buena escala?
3. **Aula:** densidad del mobiliario y textos de los monitores y la pizarra.
4. **Voces en euskera:** B (Piper, por defecto) o A (espeak); para la radio, procesado moderado (`_C`) o más suave (`_D`); ¿algún personaje necesita otra velocidad o tono?

## Muestras de voz (A11.12)

`~/ECLIPSE_babeskopia/a11_20261127/audio/piper/laginak_v2/`: por cada papel, `_A_espeak_lehengoa` (actual), `_B_piper_gordina` (Piper sin procesar) y `_C_piper_prozesatua` (con su entorno). Para la radio hay además `_D_irrati_arina` (procesado más suave). Papeles: operador de radio, científicos (Olano, Lasa), profesor, ingeniera (Arana), capitán (Etxeberria), sargento (Goikoetxea), superviviente (Zabala), mensaje de emergencia, introducción y cinemática final. Textos y parámetros: `TESTUAK.json`. **No he podido escucharlas: la valoración auditiva es vuestra.**
