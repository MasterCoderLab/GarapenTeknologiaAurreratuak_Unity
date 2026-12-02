# ECLIPSE — Estado del trabajo

> Lo actualiza el agente al cerrar cada bloque de trabajo y lo revisa Ion. Lo más reciente, arriba.

## Ahora

- **A14.7 (02/12/2026) · Munición del fusil y adaptación del mapa.** Base probada por Ion: `eclipse-a14.6` (`61ed8070`). A14.7 implementada y probada en el Editor; pendiente de revisión personal y commit de Ion.
  - Fusil 30/90 al adquirirlo, máximo de reserva 180. Una caja fija de 30 balas por misión en M2 y M3. Comprobada por contacto una sola entrega de 30 por caja. Guardar y continuar, morir y reaparecer, y cruzar E-23 conservaron 17/11. El botín de enemigos conserva su configuración y su ruta de recogida.
  - Mapa y columna lateral dentro del fotograma en M2 y M3 a 1920 × 779, 1920 × 1080 y 1280 × 720. A 16:9 se verificaron las coordenadas del diseño original. El ajuste solo afecta al mapa.
  - EditMode: 248 superadas, 0 fallos y 2 inconclusas exclusivas de batch. Cierre `ECL_QA_OK`; partida real y preferencias del juego verificadas. Detalle de las mediciones, respaldo e incidencia de fuentes TMP en [el informe A14.7](qa/A147_berrikuspena.md).

- **A14.6 (30/11/2026): fusil tras las esclusas y aumento de enemigos.** Hecho con QA aislado y **sin commit** (A13–A14.5 tampoco). Punto de recuperación `f1e512fe` / `eclipse-a12.12` sin tocar.
  - **Fusil (regresión de A13, corregida):** desde las esclusas, M2 y M3 empiezan dentro de la cámara y `FusilaJarri` no encontraba sitio: no había fusil.
    - Ahora aparece justo al salir por la puerta delantera de la esclusa de entrada (`FusilKokapena`, datos fijos de `MisioTrantsizioak`), si no está ya en el inventario ni en la escena.
    - Se comprueban suelo (NavMesh), camino desde la puerta, línea de visión y volumen libre (paredes, objetos y colisiones de A14.3).
    - **Comprobado:** M2 (8,89; 43,13) y M3 (8,89; 39,38); guardar/continuar y morir, antes y después de recogerlo: nunca duplicado; recogido con mando (M2) y teclado (M3); se conserva de M2 a M3 con su munición (30/60).
  - **Enemigos (A14.6):** marcadores de A12 sin cambios + `Resources/Misioak/EG_*` (`MisioEtsaiGehigarriak`, generado por `MisioEtsaiakTresna`). Ninguna escena tocada.

    | Misión | Antes | Ahora | Dónde |
    |---|---|---|---|
    | M1 | 2 | 4 | 2 infectados tras la barrera de salida (inicio narrativo intacto) |
    | M2 | 5 | 16 | túnel de entrada, emboscada en J3, Fusibleak2, túnel J4–J5, J5, Bobinak y emboscada final antes de la salida |
    | M3 | 6 | 16 | túnel, Deskontaminazioa, emboscada en J3, Kontrola2, J5 (puerta sur del reactor), Mantentzea y los dos pasillos del jefe (J4, J6) |

    - Sin contar los profesores transformados ni el jefe y sus esbirros.
    - Familias mezcladas: infectados (recientes y avanzados), rápidos, Creep (normal, rápido, brutal) y soldados corrompidos.
    - Intensidad 1 → 4 hacia el reactor (en M2, hacia la salida al reactor).
    - **Recursos:** cada muerte ya deja EMP, a veces balas y botiquín. Además: M2 botiquín en Fusibleak2 y caja (balas, EMP, botiquín) tras la barrera; M3 botiquín + EMP en Kontrola2 y caja en la puerta norte del reactor.
    - **Respetado:** ningún enemigo cerca de LANA, Arana, Etxeberria, las terminales de examen, XANI, el protocolo ni la arena del jefe (distancias en el test).
  - **Ajustes tras jugar (bot de mando):** el disparo del fusil alerta a 32 m a través de las paredes y encadenaba grupos.
    - J3 y J5 de M3 pasan a infectados; el de J5 queda fuera de ese radio.
    - Se quitan los dos grupos pegados al reactor (norte y este): con ellos se juntaban 7 enemigos en el reactor.
  - **Comprobado:**
    - Todos los nuevos aparecen sobre la NavMesh, en volumen libre y con camino completo (los de detrás de las barreras solo al abrirlas).
    - EditMode 248/250 (2 inconclusos, solo batch; 7 tests nuevos en `A146Tests`).
    - Bot con mando, sin asistencia ni esquivas:
      - M2: los 11 nuevos derrotados con 3 muertes; EMP siempre llena.
      - M3, ruta principal: 5 muertes (el M3 original ya costaba 3, todas en el reactor); aliados combatiendo (100+ impactos).
      - Mantentzea (opcional, Creep brutal): 3 muertes.
      - M1: la pareja final, 0 muertes.
    - Cadena completa M1 → M2 → M3 → jefe → salida → cinemática → victoria → menú.
    - XANI: su conversación se abre con 0 enemigos en combate a 40 m.
    - Consola sin errores.
  - **Limitaciones conocidas:**
    - En M2 la NavMesh sigue cortada en la barrera Kontrola→J6 aunque se abra (A13): los aliados no te siguen hasta la salida y la emboscada final se lucha sin ellos. Arreglarlo exige rehornear la NavMesh (no hecho).
    - El bot no esquiva: sus muertes exageran la dificultad.
  - **Pendiente (Ion):** jugar M2 y M3 y decir si sobran o faltan enemigos (una sola tabla: `MisioEtsaiakTresna.Gehigarriak`); revisión visual (el kit no se captura).
  - **Guía de revisión:** `docs/qa/A146_berrikuspena.md`.
- **A14.5 (30/11/2026): Java, bases de datos y XML enlazados en la narrativa.** Hecho con QA aislado y **sin commit** (A13 y A14 tampoco). Punto de recuperación `f1e512fe` / `eclipse-a12.12` sin tocar.
  - **M1, examen final de Java** (terminal en el aula; solo tras Iruzkieta satisfecho o derrotado; objetivo `azterketa`):
    - eliges fragmentos: `ArrayList` (`removeIf`), validación (`&&`) e inyección SQL con JDBC (`Statement` concatenado → `PreparedStatement` con `setString(1…)`/`(2…)`); un fallo explica y repite;
    - al final, el registro de accesos muestra que alguien ya usó `' OR '1'='1' --` contra ECLIPSE-DB → M2.
  - **M2, LANA** (profesora ficticia de Datu-baseak; Rocketbox `Medical_Female_03` MIT con texturas propias; objetivo `lana`):
    - explica la inyección, la cuenta `eclipse_app` con todos los permisos, los registros alterados y la integridad perdida, con un impacto realista;
    - 4 preguntas (PK, INNER JOIN/FK, mínimo privilegio, ROLLBACK); aciertos → alegría; fallos → enfado creciente y gracioso;
    - 0–2 fallos → aliada; 3 → infectada (sistema de A12, 300 de vida). Derrotarla también completa la misión; guardar/continuar correcto en los tres estados.
  - **M2, incidencia de BD** (terminal junto a LANA, solo con ella aliada o derrotada; objetivo `datubasea`):
    - esquema ficticio de 5 tablas; 3 pasos: localizar los registros alterados, `INNER JOIN` y recuperación desde la copia verificada en una transacción; resultados simulados;
    - se recupera una parte; los datos de Protocol Zero están en `/erreaktorea/protokoloa_zero.xml` (XANI) → M3.
  - **M3:** solo dos frases de XANI enlazan con la BD y el XML. Lo demás, sin tocar.
  - **Interfaz y voces:** el panel de código colorea SQL y tablas de resultados; líneas ≤ 76 caracteres; 71 voces Piper nuevas y 2 de XANI regeneradas.
  - **Herramientas:** `LanaTresna` (nueva), `NarratibaEdukia` y `NarratibaMisioTresna`; idempotentes.
  - **Corregido durante el QA:**
    - LANA estaba en una isla de NavMesh (entre una estantería y la pared) y, infectada, no podía moverse → movida a la NavMesh principal;
    - la terminal de BD se activaba al transformarse LANA → ahora exige aliada o derrotada, como el examen de Java;
    - las etiquetas de la espalda de LANA y XANI salían boca abajo (UV girada) → texturas regeneradas.
  - **Comprobado:**
    - EditMode 241/243 (2 inconclusos, solo batch; 9 tests nuevos);
    - Play solo con mando virtual: M1 en las dos ramas; M2 con 0, 1, 2 y 3 fallos (los 8 errores), combate real con katana y paradas (5,5 s), terminal bloqueada durante la transformación, examen de BD con fallos, guardar/continuar y recorrido a pie desde la esclusa; esclusa M2→M3;
    - capturas solo de interfaz y de la sala de pruebas propia;
    - consola sin errores.
  - **Incidencia:** Unity se cerró una vez por una consulta mía de QA, no del juego. La copia de escena que dejó (M2 sin cambios) está guardada, sin restaurar, en `~/ECLIPSE_babeskopia/a14_20261130/informes/Backupscenes_crash_20261130/`.
  - **Encontrado fuera de esta fase (A13):** M2 empieza dentro de la esclusa y el fusil no aparecía (`FusilaJarri` no encontraba sitio). **Corregido en A14.6.**
  - **Pendiente (Ion):** revisión visual de LANA y las terminales en las misiones; sensación del combate con LANA.
  - **Guía de revisión:** `docs/qa/A145_berrikuspena.md`.
- **A14 (30/11/2026): ejercicios de Java, XANI, colisiones y linterna.** Últimos detalles. Hecho con QA aislado y **sin commit** (A13 tampoco está commiteado). Punto de recuperación `f1e512fe` / `eclipse-a12.12` sin tocar.
  - **A14.1, Iruzkieta (M1):**
    - al contestar BAI, dos ejercicios: `handiena` (máximo de un array) y `badago` (`ArrayList` + `equalsIgnoreCase`). Tres comentarios cada uno, uno correcto, y una reacción distinta por respuesta;
    - un fallo → locura → transformación (A11);
    - panel de código con colores y números de línea; teclado, ratón y DualSense; 11 voces Piper nuevas.
    - Sin escopeta («no amplíes el alcance»).
  - **A14.2, XANI (M3, junto a `Kontrola1`, antes del jefe):**
    - profesor ficticio de Datu Atzipena (Rocketbox MIT con texturas propias), con cuchillo;
    - conversación al acercarse; terminal con dos preguntas de DOM (`getElementsByTagName`, «HypJo · 2AG3»); los fallos tienen réplica y vuelven al principio;
    - tras acertar: locura → hacha → minijefe (familia `Xani`, 650 de vida, 20 de daño, aviso rojo + gruñido + silbido, barra de jefe);
    - el protocolo queda bloqueado hasta derrotarlo; guardar/continuar correcto en los dos estados.
    - **Equilibrio:** XANI va encorvado y los tajos de katana le dan siempre en la cabeza (×2, como a los infectados de A12, sin cambiar), así que su katana va a ×0,6. Bot: con paradas perfectas, 9,5 s; sin defenderse, HypJo muere en 5,5 s.
    - **Corrección general:** los ataques encadenados de los enemigos (Eraso → Eraso) no tenían animación, sonido ni aviso. Ahora se reinician (`EtsaiErabakia.ErasoBerria`); comprobado en Azkarra, SoldaduUstela y XANI.
  - **A14.3, colisiones (M1–M3):**
    - auditoría numérica en Play: geometría visible frente a colisiones, alcanzable desde el inicio, cuerpo y cámara;
    - **encontrado:** paneles de los anillos de pasillo 11–14 cm y cámara en `Wall3`; bocas de pasillo (`WallIntersection`) 23–25 cm; columnas finas 18 cm; dos tuberías de A11;
    - **corrección** sin tocar las escenas: `TalkaTresna` (`ECLIPSE/Talkak`, idempotente) → `Resources/Talkak/TK_*` + `TalkaOsagarriKargatzailea`. Proyección de rayos + rectángulos (huecos libres); cápsulas en las columnas, en la capa Ignore Raycast (A10: sin saltos de cámara); cápsula en las dos tuberías de A11;
    - **A/B:** los grupos con defectos desaparecen; la superficie transitable baja un 0,8–1,1 %; no cambian las zonas de agacharse ni los puntos clave.
  - **A14.4, linterna:**
    - modos AUTOMATIKOA (por defecto) / ESKUZKOA / ITZALITA en AUKERAK; F y cruceta ↓ igual que antes;
    - automático con histéresis: encender < 0,085 (0,5 s), apagar > 0,20 (2 s), calibrado en 3 688 puntos de M1–M3 (`InguruArgitasuna`);
    - cookie propia, 58°/14°, 18 m, encendido y apagado suaves, atenuación junto a paredes;
    - luz de espalda solo para HypJo (capa de renderizado 2); el entorno no cambia.
  - **Comprobado:**
    - EditMode 232/234 (2 inconclusos, solo batch; 21 tests nuevos);
    - Play: las ramas de Iruzkieta y de XANI, combate (bot), A/B de colisiones en las tres misiones, modos de la linterna con teclado y mando virtual;
    - regresión: esclusa M1→M2 a pie, jefe final (QA) → salida → cinemática → victoria con ○;
    - consola sin errores; partida real y escenas sin cambios (hashes en el informe).
  - **Pendiente (Ion):**
    - revisión visual en las misiones: pasillos, haz de la linterna y XANI (el kit no se captura);
    - sensación de dificultad de XANI;
    - DualSense físico y Windows (A13).
  - **Guía de revisión:** `docs/qa/A14_berrikuspena.md`. Detalle: `~/ECLIPSE_babeskopia/a14_20261130/A14_AURRERAPENA.md`.
- **A13 (29/11/2026): mando PS5 DualSense y esclusas entre misiones.** Las dos últimas mejoras funcionales. Hecho con QA aislado y **sin commit**; punto de recuperación `f1e512fe` / tag `eclipse-a12.12`, sin tocar.
  - **A13.1, DualSense:**
    - **Tabla única de controles** (`Scriptak/Sarrera/KontrolTaula.cs`, lógica pura en `KontrolLogika`) y fachada `Kontrolak` sobre el Input System. Cubre todas las acciones: moverse, cámara, correr, linterna, apuntar, disparar, recargar, armas, ataques y combos de katana, bloqueo, parada y contraataque, puertas, terminales y NPC, respuestas de diálogo, mapa, inventario y archivo, cámara 1.ª/3.ª, menús, pausa, guardar y continuar, cinemáticas y victoria.
    - **Disposición PS5:** △ usar, ✕ saltar o aceptar, ○ agacharse o volver, □ recargar; L2 apuntar o bloquear, R2 disparar o atacar; L1 correr, R1 siguiente arma; cruceta ← ↑ → para EMP, fusil y katana, y ↓ para la linterna; R3 cámara; Create mapa; panel táctil inventario; Options pausa. Sin conflictos (test).
    - **Linux:** Fedora no da acceso a `/dev/hidraw*`, así que Unity ve el DualSense como joystick SDL. El puente `DualSenseLinuxZubia` lo convierte en un mando (cruceta leída en bruto; los gatillos esperan al reposo). Con la regla udev opcional (`docs/qa/A13_berrikuspena.md` §2) se usa el HID nativo: vibración por USB y panel táctil. Windows: HID nativo de Unity (pendiente de probar).
    - **AUKERAK** con pestañas OROKORRAK / KONTROLAK: sensibilidad horizontal y vertical del mando, zona muerta por stick, vibración con prueba, y dos secciones «PC — TEKLATUA ETA SAGUA» y «PS5 — DUALSENSE MANDOA» con los controles reales e iconos propios.
    - **Avisos del HUD** según el último dispositivo usado (puertas, NPC, diálogos, paneles, recarga, cinemáticas). El teclado y el ratón funcionan igual que antes.
    - **Corrección:** al saltar el texto de un diálogo con ✕/E, las respuestas no aparecían hasta pulsar ↑↓ (`NarratibaKudeatzailea.IdazketaOsatu`; fallo anterior a A13).
  - **A13.2, esclusas** M1 → M2 (E-12) y M2 → M3 (E-23):
    - **Esclusa industrial propia** (`EsklusaTresna`, idempotente; prefab `Resources/Misioak/PF_Esklusa`): dos puertas de dos hojas con cerrojos y barra, indicadores rojo/verde/ámbar, faros, pantallas, rótulos en euskera con el sector siguiente, niebla, luces y sonidos sintetizados.
    - **Sin tocar las escenas:** `MisioTrantsizioa` coloca las esclusas al cargar la misión, retira la salida antigua y conserva la arquitectura de escenas separadas.
    - **Flujo:** bloqueada hasta completar los objetivos (△ → denegación y objetivo pendiente en el HUD). △ abre, HypJo entra y la puerta trasera se cierra. Mientras la esclusa cicla (ventilación y presión), la misión siguiente se carga oculta (asíncrona, ≥ 3,2 s). Tras un parpadeo de 0,22 s y un fundido de 0,6 s, HypJo está en la esclusa gemela, en la misma posición relativa y con la misma orientación, y se abre la puerta delantera.
    - **Estado** según las reglas actuales: el EMP empieza cada misión con 8/24 (A9); el fusil, el inventario y la narrativa pasan por la sesión. JARRAITU, reiniciar y reaparecer empiezan en la esclusa de llegada. La salida final de M3 no cambia.
    - **Corrección (estabilidad de las transiciones):** `MisioEdukiKargatzailea` registraba el NavMesh de cada misión y no lo quitaba nunca (viene de A4). Al cambiar de misión, el de la anterior quedaba activo sobre la nueva: en M3, el de M2 atravesaba una pared de la sala de inicio. Ahora cada misión quita el suyo al descargarse (`BorrokaDemoa.NavMeshKendu`). M3 tras la esclusa: 2219 vértices, igual que cargada sola; antes se sumaban los 2610 de M2.
  - **Comprobado** (Pipeline, mando virtual, QA aislado):
    - mandos simulados: HID USB 19/19, HID Bluetooth 19/19, SDL 18/18, genérico 8/8;
    - menús y AUKERAK → KONTROLAK con la cruceta;
    - herramientas idempotentes (iconos: 25 → 0; esclusa: 29 → 0);
    - **partida con solo el mando:** menú → PARTIDA BERRIA (✕) → intro (○) → M1 (diálogo, terminales, 1 muerte y reaparición) → esclusa M1→M2 a pie (carga 3,19 s, activación 1,30 s) → JARRAITU en M2 (dos veces, tras el apagado) → pasarela agachado (○) → M2 → esclusa M2→M3 a pie (3,20 s / 1,01 s) → pausa → MISIOA BERRABIARAZI → BAI → M3 (97 s) → guardias → salida a la nave → victoria → HASIERARA (✕). Saltar la cinemática final con ○: victoria a los 0,2 s;
    - **ayudas de QA en esa partida**, declaradas: al jefe lo derrota la herramienta QA (en 843 s el robot solo le quitó 6 de 2200; no esquiva ni para). Tras 7 muertes reales, el robot rellena la vida de HypJo. Para entrar delante de la esclusa bloqueada, QA coloca a HypJo, porque en juego la barrera J6 lo impide antes. Todas las acciones del jugador, con el mando virtual;
    - esclusa bloqueada (M1, colocando a HypJo delante con QA): denegación y mensaje correctos;
    - memoria del proceso (RSS) en las transiciones: M1→M2 5388 → 6749 (pico, las dos escenas a la vez) → 5455 MB; M2→M3 5464 → 6786 → 5551 MB. Tras activar la escena queda a +67/+87 MB de antes (`informes/rss_m1m2.csv`, `rss_m2m3.csv`);
    - EditMode 211/213 (2 inconclusos, solo batch; 15 tests nuevos de A13);
    - consola sin errores del juego; partida real `6200c874…`, escenas oficiales, datos de luz, `ProjectSettings` y `Packages` sin cambios (hashes).
  - **Observaciones sin cambiar** (horneado no autorizado): huecos de NavMesh de 0,75 m en las barreras J6 de M1 y M2, horneados con la barrera cerrada (HypJo pasa; los enemigos con NavMesh no). Detalle en `docs/qa/A13_berrikuspena.md` §6.
  - **Pendiente:** DualSense físico por USB y Bluetooth (Ion), revisión visual de las esclusas en las misiones (kit no capturado) y prueba en Windows.
  - Detalle en `~/ECLIPSE_babeskopia/a13_20261129/A13_AURRERAPENA.md`; ruta de revisión: `docs/qa/A13_berrikuspena.md`.
- **A12.12 (29/11/2026): infectados avanzados e iluminación de personajes.** Hecho con QA aislado y **sin commit**. El Mutant de Mixamo sigue pendiente: Mixamo continúa sin sesión.
  - **Infectados avanzados** (variante `Aurreratua` del mismo personal: `Medical_Male_02` y `Medical_Male_04` de la familia Infektatua; `Medical_Female_03` de Azkarra). Los recientes no cambian.
    - Malla deformada y asimétrica, con bultos de hasta ~5 cm: tumor en el trapecio, brazo hinchado, cresta en la columna; los brazos opuestos, más delgados.
    - Ropa desgarrada con carne expuesta, piel necrótica, biomasa, goteos de sangre, venas cian del experimento y mapas propios de brillo y relieve.
    - Piezas propias de Blender colgadas de los huesos: tumor, espolones, implante de columna, puertos de cuello y pecho, garras.
    - Postura asimétrica y movimientos anómalos (`MunstroJarrera`): cabeza ladeada, hombro desigual, brazo colgante que se suelta al atacar, temblores, tirones de cabeza, tics de brazo y cojera.
    - Mismos perfiles de combate, vida, zonas de daño y animaciones; voz algo más grave.
    - **Reparto:** M1 sin cambios (recientes); M2: 2 de 5 marcadores avanzados (mismas cantidades por familia); M3: el rápido es avanzado; los esbirros del jefe en la fase 2, avanzados.
    - Herramientas: `RocketboxTresna` (más `RocketboxTresna.Aurreratua.cs`), `EtsaiFamiliaTresna` y `MisioEtsaiakTresna`, todas idempotentes.
  - **Iluminación** (medida con números en M1–M3, sin capturas del kit):
    - **Antes:** las caras solo se veían con la linterna (0,6–0,8, planas y casi quemadas; sin ella, 0,02–0,2) y los infectados a 3 m tenían el cuerpo en 0,03–0,07.
    - **Solución, solo para personajes:** capa de render propia (`PertsonaiArgiak`); en URP la máscara de luz se fija en `UniversalAdditionalLightData.renderingLayers`, porque con `Light.renderingLayerMask` solo no restringía.
      - Relleno de cámara.
      - Relleno frontal y contorno trasero para los 4 personajes más cercanos (hasta 14 m).
      - Luz de conversación a ~18° con la linterna atenuada al 35 % y el retrato con el posprocesado del juego.
      - Lámpara diegética en los aliados (los enemigos no la llevan).
    - **Después:** caras en conversación 0,57–0,72 con linterna y 0,31–0,46 sin ella; cuerpos de los infectados 0,054–0,134; el entorno igual o más oscuro (suelo 0,0008, frente a 0,0011 con el relleno antiguo).
    - **Descartado por medición:** luz de contorno direccional (URP la hace luz principal e iluminaba el suelo).
  - **Comprobado:**
    - EditMode 196/198 (2 inconclusos, solo batch; 11 tests nuevos);
    - prefabs idempotentes (0 cambios en la segunda pasada);
    - avanzados en Play: 0 materiales nulos, 10 zonas en huesos, perfiles iguales;
    - profesor y jefe correctos;
    - consola con 0 errores;
    - M1–M3 y la partida real sin cambios.
  - **Incidencia:** una recompilación con Play activo generó `NullReferenceException` espurias; se limpió la consola, la sesión nueva no da errores y la partida real no cambió.
  - **Pendiente:**
    - Mutant (A/B del jefe);
    - revisión de Ion en las misiones (kit y soldados de la Asset Store: no capturados);
    - HypJo sigue oscuro de espaldas: su armadura es casi toda metálica.
  - Detalle en `~/ECLIPSE_babeskopia/a12_20261128/a12_12/A12_12_AURRERAPENA.md`; ruta de revisión: `docs/qa/A12_berrikuspena.md` (P–S).
- **A12.11 (29/11/2026): corrección visual de los personajes Rocketbox.** Hecho con QA aislado y **sin commit**:
  - **Diagnóstico** (FBX y TGA originales en Blender frente a Unity): los originales están bien; los defectos venían de nuestra conversión:
    - pelo con brillo y reflejos de entorno (aspecto metálico);
    - tarjetas de pelo con la cara hacia dentro y la normal hacia fuera (rayas negras);
    - recorte alfa sin cobertura (pestañas pixeladas);
    - visera de malla recortada (panel negro);
    - normal map de cabeza de `Medical_Male_02` con el verde invertido de origen.
    La asignación de submallas era correcta (triángulos por ranura idénticos en Blender y Unity).
  - **Herramienta corregida** (`RocketboxTresna`, lógica en `RocketboxLogika`, 6 tests):
    - material propio por tipo de pieza: piel y ropa; pelo en dos pasadas; gafas y visera transparentes;
    - malla derivada con normales del pelo hacia fuera y doble cara en gafas y visera;
    - detección del normal map DirectX;
    - cobertura de mips en las texturas alfa;
    - validación de materiales de URP.
    Idempotente (segunda pasada: 0 cambios).
  - **Vestuario por puesto:**
    - científicos con bata;
    - ingenieros en grafito técnico (Arana, `Business_Female_02`);
    - mantenimiento con uniforme industrial «ECLIPSE · MANTENTZEA» (técnicos y `Construction_Male_01`, con visera transparente);
    - profesor con abrigo propio y sin estetoscopio;
    - infectados como versión deteriorada de cada puesto, incluido el nuevo `Construction_Male_01_Infektatua`.
  - **Comprobado:**
    - galerías de 7 vistas antes/después en `~/ECLIPSE_babeskopia/a12_20261128/a12_11/kapturak/alderaketa_*.png`;
    - EditMode 185/187 (2 inconclusos, solo batch);
    - M1 en Play con QA: NPC y infectados sin materiales nulos y transformación del profesor correcta;
    - consola con 0 errores; M1–M3 y la partida real sin cambios.
  - **Pendiente:** el Mutant de Mixamo como jefe alternativo, que espera a que Ion inicie sesión en Mixamo.
  Detalle en `~/ECLIPSE_babeskopia/a12_20261128/a12_11/A12_11_AURRERAPENA.md`.
- **Fase (29/11/2026): A12 terminado** (combate, personajes, enemigos, efectos, aliados y jefe final). Punto de recuperación: `7dd6c271` / tag `eclipse-a11.12`. Todo con QA aislado y **sin commit**:
  - **A12.1:** katana con bloqueo, parada, contraataque y guardia que se rompe.
  - **A12.2:** científicos humanos (Rocketbox, MIT).
  - **A12.3–A12.6:** infectados, infectado rápido, soldado corrompido, reacciones, cadáveres y distribución por misión.
  - **A12.8:** soldados aliados en M2 y M3.
  - **A12.9:** jefe final «ESPERIMENTUA 004» en M3, antes de la nave.
  - **A12.10:** partida completa menú → M1 → M2 → M3 → jefe → huida → cinemática → menú, y 180/182 tests EditMode (2 inconclusos, solo batch).
  Detalle en la sección A12, al final, y en `~/ECLIPSE_babeskopia/a12_20261128/A12_AURRERAPENA.md`. **Ruta de revisión para Ion:** `docs/qa/A12_berrikuspena.md`.
- **Fase anterior:** A11.12 terminado: voces en euskera con Piper (HiTZ/Aholab) en narración y diálogos, opción AHOTSAK (A/B) y cierre completo tras M3. Con QA aislado y **sin commit**. Detalle en la sección A11.12, al final.
- **Fase anterior:** A11.11 terminado (aula 2AG3, documentos, carteles físicos, profesor, marcha A/B, partida completa M1→M3) con QA aislado y **sin commit**. Detalle en la sección A11.11, al final; ruta de revisión en `docs/qa/A11_11_berrikuspena.md`.
- **Fase anterior:** A11.10 terminado en bancos y misiones con QA aislado y **sin commit**. El detalle está en la sección A11.10.
  - Grabaciones reales (audio v3, A/B/C).
  - Katana con UAL2.
  - Intro en la lista de compilación.
  - Patinaje de pies corregido.
  - PNJ con gestos y transformación del profesor.
- **Rama:** `feature/eclipse-a5-redesign` (`HEAD 7dd6c271`, tag `eclipse-a11.12`, que consolida A6–A11.12). Los cambios de A12 siguen sin commit: **Ion prueba y hace el commit**.
- **Siguiente:**
  - escucha y revisión visual de Ion (A/B/C de audio y A/B de katana en Opciones);
  - partida completa M1→M3 con la narrativa activa;
  - aula y documentos.
- **Historial (A2–A3):** A2 «Protagonista HypJo» aprobada y publicada (`09d2c73a`); antes, `feature/eclipse-hud` sobre `80d18f06` (estrategia v3.2), `716365f9` (A0) y `7992940e` (A1).
- **Kits:** `Sci Fi Modular Pack` (MagixBox) y `Sci-Fi Old rusty props PBR` (KMProd), en `Assets/ThirdParty/`, convertidos a URP. Protagonista: `Assets/ThirdParty/{HypJo_Cyborg,Quaternius_UAL}` (fuera de Git; respaldo privado `~/ECLIPSE_babeskopia/A2_ThirdParty_09d2c73a/`)
- **Visión fijada por Ion (14/11):** survival horror sci-fi inspirado en la atmósfera de Dead Space 3, sin copiar sus recursos.
  - **M1:** científicos y soldados; atmósfera y presentación.
  - **M2:** soldados, colapso y primer monstruo, con el primer combate real.
  - **M3:** invasión de monstruos, variantes, gore y huida.
  - Los NPC no son hostiles por defecto. Los encuentros se deciden por misión.
- **Siguiente paso:** A3, primer bloque:
  - lógica pura y tests;
  - pistola EMP, apuntado y enemigo provisional;
  - `04_BorrokaProba`.
  Revisión de Ion **antes** de tocar las misiones o introducir personajes definitivos.
- **Estrategia vigente:** `docs/estrategia/ECLIPSE_Estrategia_Definitiva_v3.2_2026-11-07.md`. Sustituye a v3.1 y a los prompts temporales de A1; `docs/Eclipse_Estrategia_Claude_v2.1_final.md` es solo histórica.

## Hecho

- 14/11 — **A3, primer bloque (sin commit, pendiente de la revisión de Ion jugando).** Informe: `docs/qa/tresnak/A3_Borroka_LehenBlokea_2026-11-14.md`.
  - **Qué hay:**
    - Lógica pura con 19 tests: `ArmaLogika`, `BizitzaLogika`, `GorputzKalteLogika` (zonas y partes separables) y `EtsaiEgoeraMakina`.
    - Pistola EMP: apuntado con la capa "Arma", disparo desde la retícula con comprobación pecho → boca → impacto, SFX de SoX.
    - Enemigo provisional (maniquí UAL CC0, 10 zonas) que aparece en runtime sobre `MailaMarka`, con NavMesh generado de los colliders.
    - Escena `Eszenak/Proba/04_BorrokaProba.unity`.
  - **Misiones:** sin cambios. El combate solo existe en la escena de pruebas.
  - **Comprobado (batch):**
    - EditMode 74/74; `BatchBorrokaProba` 42/42.
    - HypJo 54/21/21/21; HUD 66/89/69; interacción 25×3; robot 211/395/311 m.
    - Release y QA sin Development, target restaurado.
    - 0 cambios en escenas, lightmaps, `Assets/Settings`, `ProjectSettings` y `Packages`.
  - **Pendiente de Ion:**
    - Probar `04_BorrokaProba` con ratón, R y V.
    - Decidir qué hacer con las capturas que reescriben las regresiones (respaldadas en `~/ECLIPSE_babeskopia/a3_lehen_blokea_20261114_183802/regresio_kapturak/`).
- 14/11 — **A2 "Protagonista HypJo" cerrada (commit `09d2c73a`, validada por Ion jugando).** Informe: `docs/qa/tresnak/A2_JokalariaHypJo_2026-11-14.md`.
  - **Qué es:** HypJo v2 es la **capa visual** del `EsploratzaileKontrola` de siempre. La carga `Resources/Jokalaria/PF_Jokalaria_HypJo.prefab`, y si no se puede, se usa la cápsula.
  - **Qué no cambia:** ninguna `.unity` de las misiones; mapa, inventario, HUD, V y controles siguen igual.
  - **Cámara al hombro:** (0,45; 0; −2,2) m. El modelo se orienta hacia el movimiento.
  - **Animator:** blend tree con la velocidad natural de los clips UAL y Foot IK. El modelo se baja lo que mide el `skinWidth`.
  - **Comprobado (batch):**
    - EditMode 55/55; escena neutra `03_JokalariProba` 54/54; M1, M2 y M3 21/21 cada una.
    - HUD 66/89/69; cámara 13 056 vistas sin atravesar paredes; robot 211/395/311 m.
    - Vuelta a la cápsula 9/9.
    - Release y QA sin Development, con el target devuelto a Windows.
    - 0 cambios en escenas, lightmaps, `Assets/Settings`, `ProjectSettings` y `Packages`.
  - **Validación de Ion:** probado jugando y aceptado.
  - **Limpieza del 14/11 (respaldo en `~/ECLIPSE_babeskopia/a3_garbiketa_20261114_182054/`):**
    - Restauradas desde Git las 20 capturas `HUD_*` y `M*_uholdea` que habían sobrescrito las regresiones.
    - Retiradas las 18 capturas extra y 12 informes intermedios.
    - Se versionan los 19 informes finales de A2.

- 07/11 — **Estrategia v3.2 incorporada:** copia en `docs/estrategia/`; `AGENTS.md` la declara única vigente, con entrega 25/11 y rama de trabajo actualizadas (se retiran las citas a secciones de v2.1 que ya no existen, y `EMPLogika`); `/Build_Windows/` añadido a `ECLIPSE/.gitignore`. Comprobado: `HEAD = origin = 716365f9`; `7992940e` contiene A1 y `716365f9` solo `EditorBuildSettings` (M1, M2, M3).
- 07/11 — **A1 "Jokalaria Release" (informe: `docs/qa/tresnak/A1_JokalariaRelease_2026-11-07.md`).** El explorador y el HUD ya no dependen de `UNITY_EDITOR || DEVELOPMENT_BUILD`. `AutoProbaQA.cs` solo se compila con `ECLIPSE_AUTOPROBA`, símbolo que únicamente da la build QA de `BatchReleaseProba`: la Release no lo contiene.
  - **Comprobado (batch, no validación de Ion):** EditMode 45/45; robot 211/395/311 m; HUD 66/89/69 sin fallos; reflexión con control negativo. Build QA `[Simulado]`: M1 → M3 completo, `cc=True`, `debug=False`, código 0; control negativo con error y código 1. Build Release `[Sin interacción]`: arranca M1 con jugador, `debug=False`, sin autoprobador; 60 tipos, solo difiere `AutoProbaQA`; player `nondevelopment`.
  - **Validación manual de Ion (07/11):** ejecutó la Release Linux y completó las tres misiones; todo correcto. La prueba en Windows nativo sigue siendo de A7.
  - **Cierre técnico:** `activeBuildTarget` devuelto a `StandaloneWindows64` y comprobado por la API; capturas de `docs/qa/kapturak` restauradas al respaldo (18 restauradas, 18 eliminadas).
  - **Escenas, lightmaps, `Assets/Settings`, `ProjectSettings` y `Packages`:** 0 archivos cambiados frente a `~/ECLIPSE_babeskopia/a1_antes_033845`.
- 06/11 — **Agacharse, salto y colisiones de tuberías en M2** (decisión de Ion: mantener `PF_Hodia_Grisa__005` donde está y pasar agachado, en vez de subirla).
  - **Movimiento (común a las tres misiones, `EsploratzaileProba.cs`):** Ctrl izquierdo mientras se mantiene: altura 1,10 m, 1,5 m/s, sin correr ni saltar; no se levanta si hay algo encima. Espacio: salto de 1,00 m, solo desde el suelo; el impulso se corta si choca la cabeza.
  - **Colliders añadidos en `Mision02_Energia` (`KolisioAzkenak` en `MailaDatuak`, para que sobrevivan a una regeneración):**
    - `Geometria/Sorgailuak/Kolisioak/Kolisioa__130`: `BoxCollider` 0,5 × 1,4 × 0,5 m en (52,875; 5,1; 46,875), sobre `PF_Hodia_Grisa__002` (vertical, atraviesa la pasarela norte; quedan 1,6 m libres al lado).
    - `Geometria/Sorgailuak/Kolisioak/Kolisioa__131`: `BoxCollider` 0,35 × 0,35 × 18,75 m en (58,125; 6,2; 39,375), sobre `PF_Hodia_Grisa__005` (pasarelas sur y norte; 1,425 m libres debajo).
    - Sin collider, a propósito: `__004` (2,13 m sobre la pasarela, se pasa de pie) y `PF_Hodia_Laranja__000` (1,75 m: roza la cabeza 5 cm; con collider obligaría a agacharse por 5 cm).
  - **Escena:** se aplicó con `BatchM2HodiKolisioak`, que solo guarda si la vista previa da exactamente 2 cambios. Diff de `Mision02_Energia.unity`: 108 líneas añadidas, 0 eliminadas. Segunda vista previa: 0 cambios. Copia previa en `~/ECLIPSE_babeskopia/m2_kolisioak_*`. Lightmaps, LightingData, oclusión, Reflection Probes, materiales y prefabs: hash idéntico. M1 y M3: hash idéntico.
  - **Grafo y mapa:** la inundación usa la altura agachado y marca los nodos donde no se cabe de pie (M2 79, M1 18, M3 2), con coste doble para que solo se elijan si hacen falta. Se ven en ámbar en el mapa. El HUD avisa `[Ctrl] Makurtu azpitik pasatzeko` a menos de 3 m y añade `[Ctrl] Makurtu` y `[Zuriunea] Jauzi` a los controles.
  - **Comprobado (batch, no validación de Ion):** EditMode 45/45. HUD y colisiones en Play: M1 66/66, M2 89/89, M3 69/69. Con colliders reales en M2: de pie choca con `__005` en ambas pasarelas (se detiene en x 57,60 y 58,65), agachado pasa; bajo la tubería, soltar Ctrl no levanta ni permite saltar; `__002` detiene también saltando y se rodea de pie; `__004` y la naranja se pasan de pie. Robot por las líneas del mapa en M2: 393 m, 4 terminales, salida y carga de M3; 58 tramos, 0 cruzan pared. Robot original: M1 211 m, M2 395 m, M3 311 m. Interacción: M2 y M3 correctas; M1 solo falla en las 3 vistas conocidas de `PF_DatuNukleoa`. Informe final de M2: `docs/qa/tresnak/EszenaEraikitzailea_2026-11-06_130302.md`.
- 06/11 — **HUD, marcadores, mapa e inventario base (fases A–E), sin tocar escenas.** Todo se crea en Play desde `LevelManager.Start`; si el HUD falla, sigue el OnGUI anterior (esa vía de respaldo existe, pero no se ha probado).
  - **A, HUD:** `Scriptak/Hud/HudKudeatzailea.cs` y `HudFabrika.cs`, uGUI con `Text` y letra `LegacyRuntime`, porque TMP pide importar Essential Resources (mejora pendiente). Misión, objetivo, fase y barra, ruta, datu-nukleoak, salida, aviso de E, avisos y controles. Reutiliza `MisioLogika` y `LevelManager`; no duplica objetivos.
  - **B, marcadores:** `HudMarkatzaileak.cs` y `HelburuHautaketa.cs` (puros y con tests). Solo terminales de la fase actual, salida al terminar, 2 datu-nukleoak a menos de 25 m y barreras cerradas a menos de 15 m. Fuera de pantalla van al borde con flecha.
  - **C, mapa:** `MapaPanela.cs`, `Nabigazioa/NabigazioSarea.cs` (grafo dirigido y A*, puro) y `NabigazioEraikitzailea.cs`. **El grafo no se deduce de los nombres:** es la misma inundación con cápsula que validó el robot, en Play, y lo que no se alcanza no existe. Los nombres `Gela_C_Pasilloa_A_B` solo se contrastan: diagnóstico 0 avisos en las tres. Sin ruta, no se dibuja línea y se avisa. Se ven paredes internas y obstáculos; dos plantas en M2 y M3 (flechas para cambiar).
  - **D, inventario:** `Inbentarioa/{Inbentarioa,GameSession,GameManager}.cs` y `Hud/InbentarioPanela.cs`. Tab, 4 accesos rápidos (1–4), mochila de 12, datu-nukleoak en la misión y en total. Empieza vacío: hoy no existe ningún objeto recogible ni arma. `ElementuDatuak.EmpPistolaId` reserva el id sin entregarlo. `GameManager` (`DontDestroyOnLoad`) conserva la sesión entre misiones.
  - **Corregido:** `MisioTerminala.JokalariaBarruan` quedaba activo si el `CharacterController` se desactivaba dentro del trigger, y permitía completar un terminal lejano con E. Ahora comprueba también que las cajas se solapen.
  - **Herramienta nueva:** `EszenaEraikitzailea.HudProba.cs` (`BatchHudProba -eclipseMaila N`, `BatchJokalariKonpilazioa`).
  - **Comprobado (batch, no validación de Ion):**
    - EditMode 42/42 (9 anteriores + 33 nuevos).
    - HUD en Play con teclado virtual: M1 57/57, M2 65/65, M3 60/60. Incluye M/Tab/Esc, E bloqueada con el mapa abierto, aviso de E, datu-nukleo real, bloqueo de la salida y giro de 360° con 0 marcadores fuera de pantalla.
    - Robot que recorre **las líneas que dibuja el mapa** pulsando E: M1 207 m, M2 392 m, M3 305 m; 130 tramos, 0 cruzan una pared siguiendo el suelo; carga la misión siguiente, el HUD se crea de nuevo y los datu-nukleoak persisten.
    - El grafo tarda 390–560 ms al cargar (batch) y sus nodos coinciden con la inundación en M2 (10934; M3 9625 frente a 9624 de la prueba anterior).
    - Scripts de jugador compilados sin `DEVELOPMENT_BUILD` (StandaloneLinux64, sin build).
    - Regresión: robot original M1 211 m, M2 394 m, M3 311 m; interacción M2 y M3 correctas; M1 solo falla en las 3 vistas conocidas de `PF_DatuNukleoa`. Estas dos regresiones se ejecutaron antes de los últimos retoques, que solo tocaron la simplificación de rutas y textos del HUD.
    - Hashes de las 5 escenas intactos; 0 cambios en `ProjectSettings`, `Packages`, `ThirdParty`, `.unity` y `.lighting`.
    - Informes: `docs/qa/tresnak/EszenaEraikitzailea_2026-11-06_{114233,114411,114536}.md`. Capturas: `docs/qa/kapturak/HUD_*`.
- 06/11 — **Comprobaciones pendientes de la fase 3 (batch; informes en `docs/qa/tresnak/`, herramienta `EszenaEraikitzailea.Egiaztapena.cs`):**
  - **Occlusion culling:** prueba controlada, misma vista con y sin oclusión, comparada píxel a píxel, solo desde puntos transitables y con cámara en 1.ª y 3.ª persona. Antes: 624 de 1184 vistas en M3 perdían geometría (hasta 8746 px). Causa: piezas finas marcadas como oclusores. Corregido (solo paredes y cascos ocluyen; suelo, pared y techo de sala se dibujan siempre) y recalculado. Ahora: 6 de 4112 vistas, 112 px como máximo. Desde dentro de un sólido sigue ocultando; el jugador no puede estar ahí.
  - **Tiempos:** los 17 ms de `Bobinak` y `AzkenBorroka` no se reproducen: medianas 4,7 y 5,2 ms en 25 pasadas. Hay picos de 40–80 ms repartidos al azar por cualquier vista, no ligados a la geometría; causa sin determinar (la prueba reserva memoria en cada pasada). Peor mediana con oclusión: 9,0 ms. Es tiempo en batch a 1280×720 con lectura de píxeles: **no equivale a FPS**. La oclusión ayuda en vistas cargadas (M1 `Esnatzea` 10,5→6,8; M3 `Laberintoa` 8,2→4,6) y apenas en otras.
  - **Interacción (Play en batch, teclado virtual de Input System):** tecla E real: no actúa lejos ni en terminal de otra fase; sí en el activo, y cambia el indicador. Trigger de terminales y datu-nukleoak correctos. Con `Mugitu`, `Begiratu` y `KameraModuaEzarri` invocados directamente: W 3,00 m/s, Shift+W 6,00, S/A/D correctos, pitch ±85°, no atraviesa paredes. Cámara en 3.ª persona: 13.056 vistas, 0 atraviesan pared.
  - **Herramientas:** 13/13 en las tres misiones: Aurrebista no ensucia la escena ni crea objetos y detecta cambios sin corregirlos; Aplikatu corrige y respeta objetos ajenos; 0 cambios en la segunda ejecución; un Undo revierte y Redo restaura (`Undo.PerformUndo` por código).
  - **Corregido en herramientas:** `LevelManager.Konfiguratu` (null frente a cadena vacía daba un cambio fantasma en M3); `ArgiztapenPreseta` ya no devuelve pasillos y vidrios al lightmap; Aurrebista cuenta también las luces.
  - **Corregido en escenas:** 13 pantallas estaban dentro de las paredes (M2 9, M3 4), y las pantallas salían quemadas. Se movieron solo esas piezas con Aplikatu y se bajó la emisión (el bake no se tocó: las pantallas no contribuyeron al bake actual como se ven ahora). Hashes de `01` y `02` intactos.
- 06/11 — **Checkpoint D: iluminación.** Salas horneadas (`UnityComputeGPU`, 16 texel/m, `ECLIPSE_Mailak.lighting`): M1 3 lightmaps/574 s, M2 3/676 s, M3 2/502 s. Pasillos fuera del lightmap: Light Probes y luces Realtime sin sombras (M1 26, M2 28, M3 33 en total, con pulsos y terminales). Reflection Probes por sala y pasillo. Occlusion culling calculado (726–870 KB). Datos: 94–115 MB por misión.
- 06/11 — **Pruebas sobre el estado final (batch, no validación de Ion):** inundación 0 fallos en las tres; robot en Play: M1 211 m/2 terminales, carga M2; M2 394 m/4, carga M3; M3 311 m/4, fin de misión. Hesias abiertos solo al completar la fase. Los 9 tests EditMode pasaron antes del checkpoint D y `MisioLogika` no ha cambiado desde entonces. Hashes de `01_Instalazioa` y `02_PrototipoDiseinua` intactos.
- 06/11 — **Checkpoints A, B y C: tres escenas de misión** con `EszenaEraikitzailea.Mailak.cs` + `.MailaDatuak.cs` + `.MailaProba.cs` (menú `ECLIPSE/Mailak/…`; batch `BatchMailaEraiki`, `BatchMailaProbatu`, `BatchMailaRobota` con `-eclipseMaila 1|2|3`). Laborategia: 17 salas, 23 pasillos, 4,38 M tri. Energia: 17 salas, 23 pasillos, pasarela a 4,6 m, 4,70 M tri. Erreaktorea: 14 salas, 17 pasillos, reactor central y plataforma a 3 m, 3,71 M tri. El prototipo de 11 salas costaba 8,45 M: cada `Profile1` usa dos `Floor1` en vez de sus cuatro baldosas de 88.000 triángulos, salas grandes con suelo propio y sin `Box3`.
- 06/11 — **Sistema de misión mínimo** en `Scriptak/Misioak/` (`MisioLogika` pura con 9 tests EditMode, `LevelManager`, `MisioTerminala`, `BlokeoAtea`, `MisioIrteera`, `MisioBilduma`, `MailaMarka`) y `GameEvents`. El `LevelManager` crea el explorador en `Spawn_Jokalaria`. El HUD es temporal (OnGUI).
- 06/11 — **Comprobado automáticamente (no es validación de Ion):** inundación con cápsula (todo lo pisable desde el spawn: 0 huecos, 0 fugas, todas las salas, terminales y marcas alcanzables, salida inalcanzable hasta completar fases); robot en **Play real** con el `CharacterController` del explorador: M1 211 m/2 terminales, M2 394 m/4 terminales (escalera y pasarela), M3 311 m/4 terminales; hesia abierto e irteera; M1 carga M2 y M2 carga M3. `01_Instalazioa` y `02_PrototipoDiseinua` con hash intacto. Copias en `~/ECLIPSE_babeskopia/fase3_*`.
- 06/11 — **Prototipo `02_PrototipoDiseinua` construido** con `EszenaEraikitzailea.Prototipoa.cs` (menú `ECLIPSE/Prototipoa/`, entradas `BatchPrototipoa` y `BatchPrototipoProba`): rejilla de 3,75 m, 11 salas (cruces 1×1 en L, T y +), 14 pasillos, 3 bucles, callejón con puerta y caja, señales que indican el destino, color por zona y tramos oscuros. **Comprobado en batch:** cápsula de 1,80 m en todos los pasillos (6561 pasos, 0 choques, 0 sin suelo), 0 fugas de rayos, 18 props con colisión, reaplicar solo cambia lo modificado, hash de `01_Instalazioa` intacto (`8d9019c398fc0c7a`). Capturas `docs/qa/kapturak/P_*.png`. **Pendiente:** Ion en Play (explorador real, FPS, proporciones); Ctrl+Z no probado en el Editor.
- 06/11 — **Rendimiento del prototipo:** 8,45 M de triángulos y 1878 renderers en total, 36 luces sin sombras; 4–13 ms por vista a 1280×720 (batch, con lectura de píxeles; no equivale a FPS en Play). `Profile1` ≈108 000 triángulos por sección y `Floor1` ≈10 000 por lauza suman el 93 %. Hasta 5,8 M en el campo de visión: no hay occlusion culling. Hay que resolverlo antes de ampliar.
- 06/11 — Explorador temporal `Assets/_Eclipse/Scriptak/Proba/EsploratzaileProba.cs` (primer código de `Eclipse.Runtime`): se crea solo en Play en `01_Instalazioa`, fuera de builds finales. **Comprobado:** compila con Roslyn contra Unity e Input System. **Pendiente:** compilar en el Editor y probarlo en Play.
- 06/11 — **Bake real en la escena:** `UnityComputeGPU`, 32 texel/m, 4 lightmaps, 9 cubemaps, 8 Reflection Probes, 841 Light Probes; UV2 en 25 modelos con autorización de Ion. Piezas propias (núcleo, señales, tileable, trim sheet), luces por sector y skybox. **Comprobado:** cápsula 0 choques, salas cerradas, idempotencia de `EszenaPropioa`, `ArgiztapenPreseta` y `EszenaEraikitzailea`. **Pendiente:** validación visual y en Play.
- 06/11 — Un batch quedó colgado en `Camera.Render()` antes de hornear (con `-gfx-ring-buffer-size 1024` y 79 mapas de sombra). Finalizado con SIGKILL; datos intactos frente a la copia. Corregido: sin esa opción, capturas sin sombras de las Point del kit y límite de tiempo por proceso.
- 06/11 — Materiales del profesor: **no disponibles en este equipo** (`docs/temario_matrizea.md`, sección 1).
- 05/11 — **`01_Instalazioa` construida con los prefabs reales en batchmode** (S1 con techo y props; S2 y S3 en blockout). **Comprobado en Unity:** 53 prefabs medidos; segunda ejecución con 0 cambios; cápsula de 1,8 m de extremo a extremo de cada sector sin talkas (606, 507 y 383 pasos), suelo en todo el recorrido, 0 fugas en 32 direcciones por sala; 674 prefabs conectados; 0 materiales erróneos. **Pendiente:** validación de Ion en Play.
- 05/11 — Rediseño de `EszenaEraikitzailea` con las medidas reales: pasillos con `Profile1`/`ProfileDoor`/`ProfileEnd`, uniones con `WallIntersection`, salas con `Wall12` a dos alturas (5 m), techo con `TopWall4`, colliders generados en `Kolisioak/`. Nueva `EbidentziaKapturak` (solo lectura: capturas y verificación física).
- 05/11 — `EszenaEraikitzailea`: marca `ECL_ESZENAERAIKITZAILEA_HASI` al arrancar cada orden, menú único `Dena eraiki`, entrada `BatchDenaEraiki`; `DoorFrame` con forma inesperada ya no bloquea. `Informea`: los informes del mismo segundo ya no se sobrescriben. **Comprobado:** compila con el Roslyn de Unity y pasa una simulación del código real contra un doble de la API de Unity (7 kits sintéticos, 2509 comprobaciones, 0 fallos; el doble está en el scratchpad, no en el repo). **Pendiente:** ejecutar en Unity; la simulación no da medidas reales del kit.
- 05/11 — Diagnóstico de Neurketa: Unity no estaba colgado y la DLL de las 21:01 contiene el menú, pero no hay rastro de ejecución en `Logs/Editor.log` ni informe. La causa de que la orden no llegara sigue sin conocerse; ahora la marca `_HASI` lo distingue.
- 05/11 — Escrita `EszenaEraikitzailea` (menú `ECLIPSE/Eszena/`): Neurketa, Egitura, Sektorea1 eraiki y Blockout S2-S3. **Comprobado:** compila con el Roslyn de Unity fuera del editor. **Hipótesis:** el papel de cada prefab y qué cara de las paredes mira hacia dentro (solo se han usado nombres de archivo). **Pendiente:** ejecutarla en Unity; hasta entonces no está hecha.
- 05/11 — Escena `01_Instalazioa` creada por Ion (Main Camera + Directional Light). `ArgiztapenPreseta` y `ProbeJartzailea` compilan en Unity (0 `error CS` en `Logs/Editor.log`, commit `5cc9fc6e`), aún sin probar.
- 05/11 — Escritas `ArgiztapenPreseta` y `ProbeJartzailea` con el ensamblado `Eclipse.Editor` (`Assets/_Eclipse/Editor/`). **Comprobado:** compilan con el Roslyn de Unity fuera del editor. **Pendiente:** compilar dentro de Unity y probarlas; hasta entonces no están hechas.
- 05/11 — Copia de los 37 `.meta` de modelos del kit en `~/ECLIPSE_babeskopia/ThirdParty_meta_2026-11-05.tgz`, antes de tocar UV2.
- 05/11 — `AGENTS.md`: el lockfile que hay que comprobar es `Temp/UnityLockfile`.
- 05/11 — Proyecto Unity 6000.6.0f1 URP creado en `ECLIPSE/`; reglas (`AGENTS.md`, `CLAUDE.md`, `.claude/settings.json`, `.gitignore`, `.gitattributes`) instaladas.

## Pendiente (6/11)

- [x] Prueba del kit y elección
- [ ] Probar las herramientas en Unity:
  - `Logs/Editor.log` sin `error CS`; menú `ECLIPSE/` visible
  - Con `Sektorea1` y una `Gela_Proba`: Aurrebista (la escena no queda sucia) → Aplikatu → Ctrl+Z (deshace todo) → Aplikatu → Aplikatu otra vez ("0 aldaketa")
  - Cambiar el tamaño del BoxCollider y reejecutar `ProbeJartzailea`: se actualiza sin duplicar
  - UV2: Utzi (nada cambia), luego Aktibatu UV2
  - Bake pequeño: el probe refleja geometría y no hay artefactos de UV
- [ ] Probar `EszenaEraikitzailea`:
  - Neurketa: confirmar con el informe qué es cada pieza, y si tienen collider
  - Egitura → Sektorea1 eraiki → Blockout S2-S3, cada uno con Aurrebista y Aplikatu; Ctrl+Z deshace todo; la segunda ejecución da "0 aldaketa"
  - Paredes con la cara correcta hacia dentro; sin huecos; la cápsula pasa por las puertas
- [ ] Sector 1 con calidad de entrega; sectores 2 y 3 con distribución, coberturas y marcadores
- [x] Lightmap (Compute Light Baker en la NVIDIA), Reflection Probes con Box Projection, Light Probes (con defecto de manchas abierto)
- [x] Luces Baked, Mixed y Realtime; emisivos
- [ ] Post-procesado
- [x] Capturas de evidencia (con y sin bake, con y sin probe)
- [ ] Memoria
- [ ] Commit y etiqueta `entrega-1`

## Decisiones

| Fecha | Decisión | Quién |
| --- | --- | --- |
| 05/11 | ECLIPSE es una carpeta del repo de la asignatura, rama `feature/eclipse`; el kit va en `Assets/ThirdParty/` y no se publica | Ion |
| 14/11 | A2: HypJo v2 es la capa visual del controlador existente, cargada desde `Resources` (sin tocar escenas). Assets originales en `ThirdParty/` (no se publican). Cámara al hombro (0,45; 0; −2,2). Sin clips laterales: solo gira el modelo | Ion |
| 14/11 | Visión: progresión M1 (científicos y soldados, atmósfera) → M2 (soldados, primer monstruo, primer combate) → M3 (invasión, variantes, gore, huida). NPC no hostiles por defecto. Desmembramiento: primero la arquitectura de zonas; las piezas visuales, después del combate básico | Ion |
| 14/11 | A3: NPC y enemigos por aparición en runtime y herramientas de Editor, reutilizando los marcadores `MailaMarka`; las escenas definitivas no se reconstruyen | Ion |
| 05/11 | Hasta el 20/11 se trabaja con Claude Code CLI en `ECLIPSE/`; AI Assistant como cuaderno de decisiones | Ion |
| 05/11 | Kits: `Sci Fi Modular Pack` (MagixBox) y `Sci-Fi Old rusty props PBR` (KMProd) | Ion |
| 05/11 | Planos: S1 Sarrera–Korridorea–Laborategia; S2 Fusibleak–Korridorea–Sorgailua; S3 Korridorea–Erreaktorea; en línea sobre X. Las salas de S2 y S3 van sin techo ni props | Ion |
| 05/11 | `ModuluEskala = 1,25` para los módulos de MagixBox: a 1:1 la puerta mide 1,85 m (cápsula 1,8 m) y el pasillo 2,56 m; a 1,25 la hoja mide 2,08 m y el pasillo 3,2 m | Claude, a confirmar por Ion |
| 06/11 | Explorador de pruebas sin guardarlo en la escena: se crea por código en Play y se retira con la carpeta `Scriptak/Proba/` cuando exista el jugador | Ion |
| 06/11 | Excepción autorizada: UV2 en los `.meta` de modelos del kit sin UV2. Copias en `~/ECLIPSE_babeskopia/` (`ThirdParty_meta_2026-11-05.tgz` antes, `ThirdParty_meta_UV2_2026-11-06.tgz` después). Git no los guarda | Ion |
| 05/11 | Hoja `Door` de `ProfileDoor` desactivada en cada instancia hasta que exista `PF_Atea`. Fuera por ahora: luces de sala y props de pared | Claude, a confirmar por Ion |
| 05/11 | Alcance de `ArgiztapenPreseta` para el 6/11: solo flags y UV2 (acción aparte con confirmación). Modos de luz, `ECLIPSE_Argiztapena` y perfiles quedan fuera, y UV2 no va en una `UV2Konfiguratzailea` separada | Ion |
| 05/11 | "Dinámico" = el objeto o un ancestro del sector tiene `Rigidbody`, `Animator` o `Animation`, o se llama `Din_*`, `Door` o `Doors` | Ion (plan) |
| 05/11 | Además de `ContributeGI` se marca `ReflectionProbeStatic`, para que los probes horneados capturen la geometría | Ion (plan) |
| 05/11 | `ThirdParty/` no está en Git, así que los `.meta` del kit no se revierten con Git (estrategia 12.1 y 17.13 no aplican): la protección es la copia en `~/ECLIPSE_babeskopia/`. Si se restaura el kit desde el paquete original se pierden los UV2 y hay que reaplicarlos y rehornear | Ion (plan) |

## Dudas abiertas

- ¿Qué pide exactamente el enunciado del 6/11 además de lo que está en la estrategia?
- ¿El profesor cuenta 3 sectores con transición como 3 niveles? (decisión de escenas, el 7/11)

## Decisiones del prototipo (06/11)

- Los pasillos se ajustan con secciones enteras de `Profile1`; solo se admite ±10 % en longitud (máximo actual +8,7 %), y la herramienta da error por encima. Con la rejilla, un pasillo sin puertas o con dos necesita ≥3 celdas; con una puerta, ≥6.
- Las señales indican adónde lleva la puerta, no la sala actual.
- Luces Realtime sin sombras y sin bake hasta validar geometría; por eso los props aún parecen flotar un poco.

## Decisiones de la fase 3 (06/11)

- Ion: tres escenas independientes con misión propia; esta decisión sustituye a la escena única de la estrategia (10.4). Identidad visual de los sectores según el encargo de Ion (Laborategia frío, Energia ámbar, Erreaktorea rojo y cian).
- Suelo: `Floor1` solo en cruces y salas de inicio; el resto, lauza propia de 2 triángulos. Rutas y coberturas validadas por inundación y robot.
- Solo se usan props con UV2 (`ModuluKostua`), para poder hornear sin tocar `ThirdParty`.
- Escenas nuevas: se restauran con herramientas de Editor; hay una regla que protege `.unity` de escrituras por shell.
- Ajuste de iluminación propio (`ECLIPSE_Mailak.lighting`, 16 texel/m): el de `01` no se toca.

## Pendiente que requiere a Ion

- Build Profiles: lista de escenas publicada en `716365f9`. Queda el perfil Windows (ver "Antes de A3").

## Defectos conocidos y pendientes (sin bakes nuevos)

- **Parches rectangulares en lightmaps:** causa raíz sin identificar. A 16 texel/m, solo salas: limpio; con pasillos: parches. Descartado a 16 texel/m: número de luces, número de instancias y mallas compartidas sala/pasillo; UV2 dentro de rango. Las muestras (×16 directas, ×8 indirectas) solo se probaron a 4 texel/m, donde hay parches siempre, así que **no quedan descartadas**. Probablemente es el mismo defecto de `01_Instalazioa`. Solución aplicada: pasillos fuera del lightmap.
- **Lightmaps de las misiones:** auditoría limpia (0 piezas o luces sin hornear). Quedan, sin corregir porque exigen bake: manchas ovaladas pequeñas en algunas paredes (están en el lightmap; no vienen de los Reflection Probes) y M3 horneado con el suelo anterior, de rebote algo distinto.
- **Light Probes casi negras:** 69, casi todas en `Mantentzea` (M1 40, M2 4, M3 23). Son zonas oscuras a propósito; un robot futuro se vería muy oscuro ahí. Revisar al añadir enemigos.
- **Oclusión residual:** 6 vistas con 1–112 px de diferencia. En uso real no debería notarse; atención si aparece algo al girar en `Borroka` de M1.
- **Explorador temporal:** en M1, 3 de 4704 vistas en 3.ª persona dejan la cámara dentro de `PF_DatuNukleoa` (colisión de malla cóncava). En torno al 20 % de las vistas, la cámara se acerca a menos de 1 m de la cabeza por falta de sitio (mínimo 0,17 m). A tener en cuenta en el diseño de la cámara definitiva.
- **HUD, limitaciones:** maquetado y comprobado solo en 16:9 (1920×1080 y 1280×720). El inventario se maneja con teclado: no hay `EventSystem` ni clic. No pausa el juego (la estrategia lo pide; sin enemigos aún no afecta). Con varios objetivos juntos, los marcadores pueden solaparse: los lejanos solo muestran icono. Las rutas toman el camino más corto y pueden pasar cerca de las paredes, aunque sin tocarlas.
- **Visual:** las pantallas son rectángulos lisos sin contenido; M1 se ve muy contrastado y poco azul. Sin el explorador real no se han valorado en movimiento.
- **Herramientas, limitaciones:** Aurrebista no cuenta los objetos de misión (se sincronizan en Aplikatu). `BatchMailaPrestatu`, `BatchMailaBake` y `BatchOklusioDoitu` son solo batch, guardan la escena y no siguen el patrón Aurrebista/Aplikatu de `AGENTS.md`.

## Para Ion en Play (no se puede automatizar en batch)

- **Agacharse y saltar:** sensación de altura, velocidad y cámara al agacharse (1.ª y 3.ª persona) y con el ratón y las teclas reales. En batch se invoca `Mugitu` directamente y el robot fuerza el agachado.
- **Ctrl en el Editor:** comprobar si Ctrl+W, Ctrl+S, etc. activan atajos del Editor durante Play. En una build no debería afectar.
- **HUD:** con el mapa o el inventario abiertos, WASD y ratón no deben mover ni girar (en batch el cursor no se bloquea y no se puede probar). Al cerrar con Esc, el cursor debe volver a quedar capturado; en el Editor, Unity libera el cursor con Esc y puede hacer falta un clic.
- **HUD:** legibilidad real, marcadores al moverse, FPS con el HUD activo y si la pausa de ~0,5 s al cargar cada misión se nota.
- Bloqueo de cursor: **V, Esc y clic** dependen de él; y WASD/ratón en el flujo normal (lo automático invoca los métodos directamente).
- **FPS reales** (Game view → Stats) en M1 `Esnatzea`, M2 `Pasilloa` y M3 `Erreaktorea`.
- Sensación de la cámara en 3.ª persona, el ambiente y las proporciones.
- Ctrl+Z real y los menús `ECLIPSE/Mailak/…`.

## Pendiente para la versión ejecutable del profesor

- **Lista de escenas:** resuelta en `716365f9`.
- **Perfil Windows:** tiene `m_Development: 1`; la build entregable debe generarse sin Development.
- **Jugador:** resuelto en A1; el explorador va en Release. Falta la partida manual de Ion.
- **A7:** comprobar en la build final que `AutoProbaQA` no está en `Eclipse.Runtime.dll` (`grep -c -a AutoProbaQA` debe dar 0).
- **Final de M3:** solo muestra un aviso; no hay pantalla final ni forma de salir del juego (tampoco menú ni pausa).
- **Probar la build:** nada de esto se ha ejecutado fuera del Editor.

## Antes de A3 (decisiones de Ion, estrategia v3.2)

- **Resuelto en A2 (14/11):** protagonista HypJo v2 + rig Mixamo + clips UAL (CC0); licencias en `LICENSES/ThirdParty.md`.
- **Cuatro archivos gráficos** (`DefaultVolumeProfile`, `PC_RPAsset`, `UniversalRenderPipelineGlobalSettings`, `GraphicsSettings`): auditados el 14/11.
  - **Qué son:** campos de serialización de Unity 6000.6/URP 17.6 y el prefiltrado de variantes, que URP recalcula en cada build.
  - **Propuesta:** versionarlos tal cual, en un commit aparte. Son los valores con los que se han validado las Release del 07/11 y del 14/11.
- **Perfil Windows** (`Build Profiles/Windows.asset`, sin seguimiento): mantiene `m_Development: 1`. Se corrige en A7, antes de la build entregable; hasta entonces no se versiona.
- **`V` al apuntar:** propuesta: no forzar nada. El clic derecho apunta en la cámara activa; en tercera persona, la cámara al hombro se acerca. Lo decide Ion tras probar A3.
- **Licencia de `Creep`:** sin validar.
  - **Además,** por la cláusula de IA del EULA, Claude no puede revisarlo visualmente.
  - **A3** usa un enemigo provisional CC0: el maniquí de Quaternius UAL.
  - **La criatura definitiva** se elige después.

## Decisiones para Ion

- **Tubería naranja `PF_Hodia_Laranja__000`:** sin collider; roza la cabeza 5 cm en la pasarela este. Con collider se pasaría agachado. Queda sin tocar salvo que Ion lo pida.
- **Salida sin indicador visual:** la sala `Irteera` no tiene nada que marque la salida (solo el trigger y el texto del HUD). ¿Puerta, señal o baliza? No se ha añadido por no ser un defecto, sino diseño.
- **Oclusión o no:** queda activa. Si en Play se ve algo raro, `BatchOklusioKendu` la retira sin tocar la iluminación.

## A3 saio luzea (14/11/2026) — egoera (Claude; Ion-en Play proba falta)

Txosten osoa: `docs/qa/tresnak/A3_SaioLuzea_Txostena_2026-11-14.md`. Commit-proposamena: `docs/qa/tresnak/A3_CommitProposamena_2026-11-14.md`.

**Eginda (batch-en probatuta; Unity-n Ion-ek jokatu gabe):**
- A: babeskopiak egiaztatuta, kaptura bertsionatuak leheneratuta, QA kapturak `Recordings/qa/<exekuzioa>/`-n (ez dute ezer gainidazten).
- B: borroka-prototipoa (`04_BorrokaProba`, 47/47) eta misio-demoa Editorean bakarrik (`ECLIPSE/Borroka/Demoa`, M1 0 / M2 2 / M3 6 etsai). EMP: v3.2 (munizioa/birkarga), ez da aldatu.
- C: sektore-atrezzoa runtime-n, Editorean aktibatuta (`ECLIPSE/Atrezzo/Demoa`); robotaren ibilbidea ez du oztopatzen (211/395/311 m atrezzoarekin).
- D: arma eta ontzi aktiboen ikerketa (`A3_D_ArmaEtaOntziAktiboak_2026-11-14.md`); ezer ez deskargatuta.
- E: NPC rolak eta desmenbratze modularra, `06_NpcProba` (36/36). Misioetan ez.
- F: amaierako zinematika `07_AmaieraZinematika` (Timeline 28 s, 18/18). Erreaktorea ez da ukitu.
- Erregresio osoa: 23 proba OK (Jokalaria 0–3, HUD 66/91/69, Interakzioa 25×3, Robota 211/395/311, Borroka 47, demo M1–M3, NPC, zinematika, konpilazioa, EditMode 89/89, Release + target leheneratuta). 373 fitxategi babestu hash berdinarekin.

**Erabakiak Ion-entzat:** amaierako testua («JARRAITUKO DU…» AGENTS-en arabera vs «CONTINUARÁ…»); NPC-en fuego amigo-a; aktiboen deskargak (D); M3 garaipena → 07 lotzea (EditorBuildSettings, baimena behar); tarteko txostenak babeskopiara eramatea.

**Pendiente:** Ion-en Play proba (04, 06, 07, demoak); borroka misioetan integratzea Ion-ek onartu ondoren; ontziaren eta armen eredu behin betikoak.

## A4 (15/11/2026) — contenido de misión en runtime y plan (Claude; sin commit)

Ion autorizó (14/11, noche) modificar moderadamente las misiones y pidió primero auditoría, lista de assets y plan: `docs/plan/A4_Auditoria_Assets_Plan_2026-11-15.md`. **Ninguna escena de misión se ha tocado.**

**Hecho y probado en batch:**
- `MisioEdukia` (`Resources/Misioak/ME_Mision0X.asset`) + `MisioEdukiKargatzailea` (runtime, Editor y build) + `MisioEdukiTresna` (`ECLIPSE/Misioak/Edukia`, idempotente, posiciones de NPC calculadas desde la escena y validadas con NavMesh).
- Narrativa activa sin menús: M1 atrezzo + 3 científicos + 2 soldados (sin arma); M2 atrezzo + EMP + 2 monstruos + 2 soldados; M3 atrezzo + EMP + 6 monstruos y, al salir, `07_AmaieraZinematika` (solo en Editor hasta añadirla a Build Settings: permiso pendiente).
- Personajes y enemigos siguen siendo **provisionales** (maniquíes); el sistema cambia de prefab por nombre.
- Pruebas: `BatchMisioEdukiProba` M1 14/14, M2 13/13, M3 13/13. Regresión completa con el contenido activo: Jokalaria (sin contenido, prueba del modelo) 54/21/21/21, HUD 66/91/69, Interakzio 25×3, Robota 211/395/311 (con `-eclipseEtsairikGabe`), Borroka 47, NPC 36, Zinematika 18, EditMode 89/89, Release OK, 373 protegidos sin cambios. `BorrokaDemoProba` adaptado: en M2 los soldados pueden abatir al primer monstruo antes de que llegue al jugador (narrativa).
- Hallazgo: las misiones se generan desde `EszenaEraikitzailea.MailaDatuak.cs`; el rediseño arquitectónico es editar datos + reconstruir + rebake (~10 min GPU por misión), no mover objetos a mano.

**Decisiones de Ion (ver plan, sección 7):** descargas (nada descargado), piloto arquitectónico en M1, científicos (Mixamo + bata propia o Synty), mantener maniquíes mientras tanto, `07` en Build Settings, texto final («JARRAITUKO DU…»/«CONTINUARÁ…»).

**Pendiente/observado:** ~~`Biologia` (M1) no es alcanzable por el NavMesh~~ **corregido el 17/11: sí es alcanzable** (ver A5); el científico no se colocó allí por las distancias a puntos de interés. Soldados de M2 matan al monstruo en ~4 s (12 de daño × 2): ajustar daño o vida para que el jugador llegue a combatir.

## A5 (17/11/2026) — auditoría real y plan maestro (Claude; sin commit; **misiones sin tocar**)

Documento: `docs/plan/A5_Auditoria_PlanMaestro_2026-11-17.md`. Espera la aprobación de Ion.

**Comprobado hoy:**
- Git: 16 modificados y 634 sin seguimiento; copia verificable en `~/ECLIPSE_babeskopia/a4_auditoria_20261117/` (tar de 653 archivos + parche + SHA-256). 373 protegidos sin cambios.
- Entorno (`comprobar_entorno.sh --unirig`): 0 herramientas ausentes; UniRig con CUDA y checkpoints.
- Assets nuevos no Asset Store, auditados y renderizados en `a2_blender` (`assets_candidatos/a4_candidatos/`, `renders/a4/`, `scripts/a4_candidato.py`): 3 armas CC BY 4.0 (pistola aceptada como EMP; dos fusiles a escala ×4, adaptables), Blood Decals de Weasel Whistle (aceptados), MegaKit y Essentials de Quaternius CC0 (aceptados con adaptación), Modular Sci Fi Guns (descartado).
- `BatchNavMeshAuditoria` (nueva, solo lectura): `Biologia` accesible; **`Irteera` (M1–M3) y `J6` (M1–M2) inalcanzables para agentes** (NavMesh horneado con la puerta de bloqueo cerrada).
- Medido en los mapas: 28–32 % de la superficie transitable es pasillo; 23/23/17 pasillos de ~16–19 m; en M1 la sala mayor es el laberinto (288 m²) y `LabNagusia` solo 111 m².
- Build: solo M1–M3 en la lista; Release validada en Linux64, **Windows nunca generada**; `PC_Renderer` sin Decal Renderer Feature.

**No hecho por regla vigente:** paquetes de la Asset Store (Creep, zombis, PolygonR, Blood VFX) sin abrir; Ion debe elegir A/B/C (plan, sección 0).

**Propuesta:** salas emblemáticas con salas adosadas (nueva conexión `Irekidura` en el generador), menos pasillos y cruces, laberinto solo en M3; piloto en M1.

## A5 producción (17–20/11/2026) — prototipo M1 y pistola EMP v2 (Claude; sin commit; **misiones sin tocar**)

Rama `feature/eclipse-a5-redesign` (base `0a2db5ee`). Detalle: `docs/plan/A5_Prototipo_M1_2026-11-17.md`.

**Hecho y comprobado (batch):**
- **Generador (aditivo):**
  - `Irekidura` (abertura directa entre salas contiguas);
  - tabiques de cristal (`HVb`/`HHb`, con altura);
  - niebla opcional por nivel (las misiones no la usan);
  - prototipos en `Eszenak/Proba/` (`-eclipseMaila 1p`) con su propio `ECLIPSE_Prototipoak.lighting`.
- **Prototipo `08_M1_Prototipoa` v2:**
  - 10 salas, 4 pasillos, 0 cruces; ruta de misión 149 m (M1: 216 m);
  - atrio de 30 × 22,5 × 7,5 m con entreplanta, vigas y pilares;
  - contención de vidrio de 5 m con tanque de espécimen; luces de acento y niebla;
  - `BatchMailaProbatu`: 0 fallos;
  - bake: 3 lightmaps en 428 s.
- **Maqueta de volúmenes:** `BatchMaketaEsportatu` + `a2_blender/scripts/a5_maketa.py`, solo geometría propia, revisable sin abrir assets de la Asset Store. Comparativa: `docs/plan/irudiak/A5_M1_maketa_konparazioa.png`.
- **Pistola EMP v2** (Sketchfab "Sci-Fi Pistol", Milin Andrei, CC BY 4.0; atribución en `LICENSES/ThirdParty.md`):
  - adaptada en Blender a la paleta de HypJo e importada como `Datuak/Borroka/EmpPistola_v2/PF_EmpPistola_v2.prefab`;
  - **no sustituye todavía** a `PF_EmpPistola`;
  - `BatchPistolaV2Proba`: 14/14, rayo exacto desde el cañón;
  - comparativas: `docs/plan/irudiak/A5_pistola_EMP_konparazioa.png` (Blender) y `A5_pistola_EMP_Unity_konparazioa.png` (Unity).
- **Cambios de código:**
  - `JokalariArma.PistolaEreduaJarri` (público; `Konfiguratu` lo usa: mismo comportamiento);
  - `BorrokaTresna.PistolaEfektuak` (helper extraído).
- **Regresión:** BorrokaTresna 0 cambios, BorrokaProba 47/47, MisioEdukiProba M2 13/13, EditMode 89/89, 373 protegidos sin cambios.

**Para Ion:**
- **`ECLIPSE_Mailak.lighting` modificado por mí** el 17/11 (`m_BakeBackend` 2 → 3) al preparar el prototipo. No afecta a los lightmaps actuales; afectaría a futuros bakes de misiones. Decide si lo restauras con Git. Ya no se repite.
- **Revisión visual:** capturas iluminadas del prototipo en `Recordings/qa/20261120_004434_26526/M1P_*.png`. Contienen el kit de la Asset Store: no las he visto; las revisas tú, o abre la escena `08_M1_Prototipoa` en Unity.
- **Decisiones pendientes:**
  - aprobar el prototipo para trasladarlo a M1;
  - sustituir la pistola por la v2;
  - activar el postprocesado URP en la cámara del jugador (tonemapping, bloom, viñeta): afecta a las tres misiones, así que necesita aprobación.

### A5 evolución incremental de M1 (20/11/2026, Claude; sin commit; `Mision01_Laborategia` sin tocar)

Ion pidió mejorar el M1 actual en vez de rehacerlo.
- **Escena de prueba:** `Eszenak/Proba/09_M1_Bilakaera` (`-eclipseMaila 1b`).
- **Datos:** `Mision01Bilakaera()`, escrita como diferencias sobre `Mision01()`.

**Cambios respecto a M1:**
- se eliminan J1–J3 y sus 9 tubos;
- el laboratorio principal pasa a ser un atrio de 22,5 × 30 × 7,5 m, con entreplanta en L, escalera, contención de vidrio con tanque, vigas, pilares y luces de acento;
- paso directo del atrio a los servidores;
- el mantenimiento deja de ser una serpiente: queda como sala abierta con dos tabiques.

**Resultado:**
- pasillos 23 → 18 y cruces 6 → 3;
- pruebas del generador: 0 fallos;
- segunda construcción: 0 cambios;
- bake: 3 lightmaps en 794 s;
- 373 archivos protegidos y `ECLIPSE_Mailak.lighting` sin cambios.

**Evidencias:**
- comparativa: `docs/plan/irudiak/A5_M1_bilakaera_konparazioa.png`;
- capturas iluminadas para Ion: `Recordings/qa/20261120_012223_43565/M1B_*.png`. Contienen el kit; no las he visto.

**Estrategia y pasos siguientes:** `docs/plan/A5_Prototipo_M1_2026-11-17.md`, sección «Evolución incremental».

## A6 (20/11/2026) — monstruos, soldados, EMP v2 e integración en misiones (Claude; sin commit)

Encargo de Ion: monstruos funcionales → soldados → EMP v2 → misiones reales, de forma incremental y reversible. Copia previa: `~/ECLIPSE_babeskopia/a6_munstroak_20261120/` (tar + parche + SHA-256).

**Monstruo v1 `Resources/Borroka/PF_Munstroa`** (`MunstroTresna`, menú `ECLIPSE/Borroka/Munstroa`, idempotente):
- Variante de `PF_Etsaia_Desmenbragarria`: hereda zonas de daño, sangre, aturdimiento EMP y desmembramiento.
- **Aspecto:** maniquí CC0 convertido en criatura con recursos propios:
  - brazos y manos más largos, garras, púas, ojos y pústulas emisivos;
  - piel con textura y normal map procedurales (copia de la malla con UV nuevas);
  - postura encorvada (`MunstroJarrera`) y sacudida al recibir impactos.
- **Comportamiento:**
  - rugido al detectar, búsqueda al trote (2,8 m/s), persecución a sprint (5 m/s: más rápido que andando y más lento que corriendo) y zarpazo de 22;
  - 150 de vida;
  - entre aturdimientos pasa al menos 1,3 s, así que bajo fuego continuo sigue avanzando.
- **Voz:** `MunstroSoinuak` con 7 sonidos SoX propios (rugido, ataque, dolor y muerte).
- **Prueba en Play** (`BatchBorrokaProba -eclipseMunstroa`): **43/43**. Evidencia: `docs/plan/irudiak/A6_munstroa_v1.png`.
- **Limitación:** sigue siendo la silueta del maniquí. La criatura definitiva (Creep, Asset Store) depende de la decisión A/B/C de Ion.

**Soldados** (`NpcKontrola`, mismo sistema ampliado):
- Daño a monstruos limitado al 35 % de su vida (`BizitzaLogika.KalteaMugarekin`, con test): **el golpe final siempre es del jugador**. Arregla el problema de M2: ahora los soldados causan 98 de daño, pero el monstruo llega vivo hasta el jugador (53/150).
- Movimiento en combate: avanzan hacia la amenaza que han visto si la pierden de vista y retroceden si está a menos de 5 m.
- Efectos: chispas de impacto en paredes y fogonazo en el cañón.
- Prueba `06_NpcProba`: 38/38.

**EMP v2 en el juego:**
- `JokalariArma.PistolaBidea = Borroka/PF_EmpPistola_v2`; el prefab se movió a `Resources/Borroka/` manteniendo el GUID.
- `PF_EmpPistola` queda como respaldo y se carga si falta la v2.
- Pruebas: combate 47/47 con la v2 (agarre, alineación 0,0°, daño, munición/HUD) y `PistolaV2Proba` 15/15.

**Misiones** (solo datos de `MisioEdukiTresna`; escenas sin tocar):
- **M1:** combate introductorio con 2 monstruos en la arena `Borroka`; el jugador recibe la EMP; la patrulla del soldado 2 pasa a `LabNagusia`/`Zerbitzariak`.
- **M2:** 2 monstruos + 2 soldados.
- **M3:** 6 monstruos.
- Pruebas: `MisioEdukiProba` M1 14/14, M2 13/13, M3 13/13; `BorrokaDemoProba` M1/M2/M3 10/10 (el monstruo llega vivo hasta el jugador y su golpe lo mata).

**Ampliación A6 (misma sesión):**
- **Variantes** (`MunstroTresna`, prefabs variantes de `PF_Munstroa`):
  - `PF_Munstroa_Azkarra`: 90 de vida y 6,3 m/s, más rápido que el jugador corriendo.
  - `PF_Munstroa_Bortitza`: 320 de vida, escala ×1,22 y golpes de 34; apenas se aturde.
  - `EtsaiSortzailea` acepta varios prefabs separados por `;` y los reparte por turnos.
  - **M3** usa los tres tipos (2 de cada).
  - Prueba del monstruo: **54/54**.
- **Munición:** el monstruo deja una **célula EMP** al morir (`MunstroHarrapakina` → `MunizioZelula`, +8). `MisioEdukiKargatzailea` pone otra en cada terminal de misión, en la ruta obligatoria.
- **Recorrido con combate** (`BatchMailaRobota -eclipseBorrokatu`): el robot apunta a la cabeza y dispara. **Completa M1, M2 y M3 sin morir**:

  | Misión | Monstruos abatidos | Tiros | Células | Munición final |
  |---|---|---|---|---|
  | M1 | 2 | 9 | 3 | 7/64 |
  | M2 | 1 | 7 | 2 | 1/56 |
  | M3 | 6 de 6 | 27 | 5 | 5/64 |

  Sin esas células, M3 terminaba con 2/0 de munición.
- **Fusil de los soldados:** "Sci-Fi AK Rifle gameready" (Egor Likhachev, CC BY 4.0).
  - Adaptado en Blender con `a6_fusila.py`: escala, origen, marcas y acabado militar.
  - Integrado en `NpcTresna`: modelo real, boca de fuego en la marca `Muturra` y mano izquierda en el guardamanos mediante IK (`NpcEskuIK`; pasada de IK en `AC_Npc`).
  - Atribución en `LICENSES/ThirdParty.md`.
- **Regresión completa (dos rondas):**
  - EditMode 93/93; combate 47; monstruo 54; NPC 38;
  - `MisioEdukiProba` 14/13/13; `BorrokaDemoProba` 10/10/10;
  - HUD 66/91/69 (con `-eclipseEtsairikGabe`: sin esa opción, el robot de la prueba de HUD queda bloqueado por los monstruos);
  - robot 211/395/311 m; interacción 25×3; jugador 54; cinemática 18; pistola v2 15;
  - 373 archivos protegidos sin cambios. No hay tests PlayMode definidos (0).

**Pendiente:**
- **Partida manual de Ion** en las tres misiones: sensaciones, dificultad, sonido sintético y aspecto del monstruo y de los soldados.
- **Criatura definitiva:** decisión A/B/C sobre la Asset Store (Creep, Ghoul).
- **Segunda arma del jugador:** sin hacer. El fusil ya está adaptado y podría reutilizarse.
- **Animación de fusil para los soldados:** usan la pose de pistola, así que la culata no apoya en el hombro.
- **Sin hacer:** que los monstruos ataquen a los soldados.
- `09_M1_Bilakaera`: candidata, sin integrar.
- Siguen abiertos el postprocesado URP y restaurar `ECLIPSE_Mailak.lighting`.

## A7 (20/11/2026) — fase final: integración real (Claude; sin commit)

Decisión de Ion: **integración a ciegas (B)** de los paquetes de la Asset Store. Copia previa: `~/ECLIPSE_babeskopia/a7_amaiera_20261120/` (estado git, parche, SHA-256; copias de M1, M2 y M3 antes de reconstruirlas).

**Hecho y comprobado (batch):**
- **Creep** como monstruo de M1, M2 y M3 (`MunstroTresna.Creep`):
  - rig genérico con sus propios clips; 3 variantes con sus 3 texturas (normal, rápida y bruta);
  - 10 zonas de daño sobre sus huesos; sangre URP en impactos y al morir;
  - prueba `BatchBorrokaProba -eclipseCreep`: 32/32;
  - **sin desmembramiento**: su rig no tiene cadena humanoide.
- **Soldados reales** (Sci Fi Space Soldier, `NpcTresna.Soldadua`):
  - animaciones de fusil, el fusil del paquete sobre `Weapon_R` y disparo desde `ShootFX`;
  - 160 de vida y caída con animación al morir.
- **Interacción monstruos–soldados:**
  - los monstruos alertados atacan a los soldados (al que les dispara, o al que ven si no ven al jugador);
  - los soldados ignoran a los monstruos dormidos;
  - sin fuego amigo;
  - prueba de NPC: 40/40.
- **M1 = evolución 09:**
  - `Mision01()` es ahora la bilakaera (atrio, paso directo a servidores, mantenimiento abierto); el original queda como `Mision01Jatorrizkoa()`;
  - el generador borra los volúmenes de sala huérfanos;
  - rebake, NavMesh, atrezo y contenido regenerados.
- **M2:** la sala de generadores se amplía hasta la sala de control, que se abre a ella con un paso doble y cristaleras; un generador más; rebake.
- **Atmósfera:** niebla por nivel en M1, M2 y M3.
- **Postprocesado** solo en la cámara del jugador:
  - perfil `Resources/Argiztapena/VP_Eclipse` (ACES, bloom, viñeta, ajuste de color, grano);
  - `PostProzesuTresna` lo genera; `-eclipsePostProzesuGabe` lo desactiva para comparar;
  - URP global sin tocar;
  - comparativa A/B revisada (escena neutra).
- **Flujo del juego** (`JokoMenua`, `JokoFluxuaTresna`):
  - escena `00_Hasiera` con HASI / IRTEN y controles;
  - pausa con Esc; pantalla de victoria al acabar `07`;
  - `BatchFluxuaProba`: 9/9.

**Pendiente de aprobación de Ion (ProjectSettings):** lista de escenas de compilación `[00_Hasiera, M1, M2, M3, 07]`. Se aplica con `BatchJokoFluxua -eclipseAplikatu -eclipseBuildZerrenda`, en un commit aparte. La compilación Windows usa ya esa lista de forma explícita.

**Para Ion:**
- **Revisión visual** de Creep, soldados y sangre:
  - capturas `Recordings/qa/<ejecución>/A7_Creep_ION/` y `sekuentziak/ION_creep_erasoa`;
  - escena `06_NpcProba`;
  - las tres misiones en Play.
- **Partida manual completa:** 00 → M1 → M2 → M3 → 07.

### A7 cierre (20/11/2026, orden maestra de finalización) — sin commit

**Implementado y probado (batch):**
- **Menú principal `00_Hasiera` (ECLIPSE — PROTOCOL ZERO):**
  - fondo cinematográfico con recursos propios (tanque de espécimen, niebla, luces cian, ámbar y roja, HypJo, cámara en movimiento lento) y postprocesado;
  - JARRAITU (desactivado si no hay partida; muestra misión y fecha), PARTIDA BERRIA (pide confirmación si hay partida), AUKERAK, KONTROLAK, IRTEN;
  - navegación con ratón, teclado y mando.
- **Pausa** (Esc / Start): JARRAITU, PARTIDA GORDE, AUKERAK, KONTROLAK, MISIOA BERRABIARAZI, MENU NAGUSIRA.
  - Congela el tiempo y el audio.
  - Bloquea arma, cámara, terminales y HUD mientras dura.
  - Esc cierra antes el mapa o el inventario si están abiertos.
- **Guardado** (`JokoGordeketa` + `JokoGordetzailea`):
  - JSON en `persistentDataPath`, con suma de control y escritura atómica; un archivo corrupto se aparta como `.hondatua`;
  - punto de control al empezar cada misión, al cumplir cada objetivo y al terminarla (se guarda la misión siguiente);
  - al continuar se reaplican los objetivos y se restauran vida y EMP;
  - 4 tests EditMode.
- **Opciones** (`JokoAukerak`, PlayerPrefs): volumen general, música, efectos, sensibilidad, pantalla completa o ventana, resolución y calidad.
- **Mando** (Input System, el mismo sistema que ya usaba el juego):
  - controles: sticks, LB/L3, A, B, LT, RT, X, Y, Start y View;
  - **no probado con un mando físico.**
- **HUD de combate** (`BorrokaHud`, misma API):
  - cifras grandes y barra de vida segmentada con estela de daño;
  - aviso KRITIKOA con latido rojo de los bordes;
  - muescas del cargador, reserva ámbar y aviso de recarga;
  - retícula fina, mensajes breves y pantalla «HIL ZARA»;
  - sin rectángulos negros opacos.
- **Combate:** retroceso de cámara que se recupera solo; disparo EMP v2 más contundente (SoX).
- **Ambiente:** sonido por escena (menú, M1, M2, M3), escalado con el volumen de música.

**Pruebas:**
- EditMode 97/97; `BatchFluxuaProba` (menú, opciones, partida nueva, guardar y continuar, cambio de misión, final y vuelta al menú): todo ONDO;
- combate 47; Creep 32; NPC 40; HUD 66/91/69; robot luchando M1 y M3;
- primera compilación Windows correcta (1920 MB, 0 errores; `AutoProbaQA` 0).

**Pendiente de Ion:**
- **Lista de escenas** (`ProjectSettings`), bloqueada por el clasificador. Menú `ECLIPSE/Jokoa/Build-eko eszenak ezarri (00_Hasiera lehena)`, en un commit aparte. Mi compilación pasa la lista de forma explícita.
- **El perfil Windows tiene `m_Development: 1`:** desactivarlo antes de compilar desde el perfil.
- **Pruebas en Windows real**, mando físico y revisión visual de Creep y soldados.

**Compilación candidata (20/11/2026):**
- Paquete: `~/ECLIPSE_babeskopia/entrega_20261120/ECLIPSE_ProtocolZero_Windows64_20261120.zip`:
  - 804 MB, 212 archivos, `testzip` correcto; SHA-256 en el `.sha256`;
  - contiene `.exe`, `ECLIPSE_Data` con 5 escenas, DLL, `MonoBleedingEdge` e `IRAKURRI_ECLIPSE.txt`; sin la carpeta `BackUpThisFolder`.
- Compilación de origen: `~/ECLIPSE_babeskopia/build_windows_20261120_v3/` (Release, 0 errores; `AutoProbaQA` 0). Las v1 y v2 son intermedias.
- **Prueba de humo bajo Wine** (modo batch y dispositivo gráfico nulo): arranca, carga `00_Hasiera` y crea el menú (`ECL_MENUA_HASIERA 5 botoi`), sin excepciones. **Sin probar en Windows real**: render D3D, entrada y rendimiento siguen pendientes.

**Cambios en archivos protegidos (a propósito, con copia en `a7_amaiera_20261120/`):**
- escenas y lightmaps de M1 y M2;
- escena de M3 (niebla);
- `UniversalRenderPipelineGlobalSettings.asset`: URP añadió 1 línea `rid` al compilar (no editado a mano).

`ProjectSettings` y `Packages` no han cambiado.

## A8 — Cierre tras la partida grabada (20/11/2026; entrega real HOY a las 14:15) — sin commit

**Orden de Ion:** corregir los defectos del vídeo y añadir las mecánicas pedidas. **No generar build Windows ni ZIP hasta su aprobación.** La build A7 (`~/ECLIPSE_babeskopia/build_windows_20261120_v3/` y su ZIP) queda intacta como respaldo.

**Hecho (código; comprobado en batch salvo que se indique):**
- **HUD** (`HudKudeatzailea`, `BorrokaHud`, `HudFabrika`):
  - fuera la lista de controles permanente (solapaba la vida): ahora solo está en KONTROLAK, en el menú y en la pausa;
  - objetivo pequeño arriba a la izquierda, con velo ligero y sin nombre de misión;
  - presentación temporal de misión (número, nombre y descripción; entra suave y desaparece a los ~6 s; después aparece el objetivo);
  - puntos arriba a la derecha («+N» y «KONBOA xN»);
  - mensajes abajo a la derecha;
  - avisos E y notas con velo ligero.
- **Daño:** el destello rojo ya solo afecta a los bordes (viñeta), es más corto y se limpia al reaparecer.
- **Victoria:**
  - se apagan los lienzos de la cinemática, así que no hay textos duplicados ni superpuestos;
  - aparece un panel de estadísticas: puntos, enemigos, combo máximo, misiones, objetivos, tiempo y muertes.
- **Pantalla completa:** `PlayerSettings` ya era FullScreenWindow a resolución nativa. Además, `JokoAukerak` aplica la resolución nativa en pantalla completa y un 80 % en ventana; en el Editor no toca nada. **Pendiente de probar en el `.exe`.**
- **Puntuación** (`PuntuazioLogika` con 4 tests y `JokoEstatistikak`):
  - **monstruos:** 100 / 150 (rápido) / 250 (bruto) × combo (x5 como máximo, dentro de 4 s);
  - **objetivos:** 250 cada uno, una sola vez;
  - **misión:** 1000 más un bonus de tiempo;
  - se guarda en la partida y se restaura al continuar.
- **Soldados aliados que se vuelven hostiles** (`NpcKontrola` como `IKalteHartzailea` y zona de daño):
  - un disparo de HypJo hiere al soldado y vuelve hostil a su escuadrón (soldados que empezaron a ≤ 20 m entre sí, en cadena);
  - los hostiles buscan, apuntan y disparan a HypJo (7 de daño; acierto entre el 75 % y el 35 % según la distancia) y se les puede matar;
  - la hostilidad acaba cuando HypJo muere; al reaparecer vuelven a ser aliados;
  - apuntar no provoca nada, y los monstruos y los otros NPC no vuelven hostil a nadie.
- **Científicos vulnerables:**
  - 60 de vida;
  - al recibir un disparo, sangre y retroceso, y huyen;
  - al morir, animación Death01 (UAL CC0, `AC_Npc`), IA y colisiones apagadas y charco de sangre;
  - no vuelven hostiles a los soldados ni bloquean objetivos.
- **Científico blanco:** `M_Npc_Zientzialaria` pasa de 0,85 a gris azulado 0,5/0,56/0,6 (con `NpcTresna`). **Revisión visual de Ion.**
- **Visibilidad sin tocar la iluminación global ni hacer rebake:**
  - foco de casco en HypJo (con sombras; tecla F o la cruceta hacia arriba);
  - luz de relleno suave en la cámara.
  - **Revisión visual de Ion.**
- **Vidas:** botiquín (+30) que dejan algunos monstruos (35 %; los brutos, siempre).
- **Cinemática final** (`ZinematikaTresna`, escena regenerada por la herramienta):
  - noche fría con eclipse (disco oscuro y corona luminosa);
  - roca basáltica y arena gris en lugar del desierto rojo;
  - nave de metal oscuro, luna fría y postprocesado del juego.
- **Robot de pruebas:** no dispara si hay un NPC en la línea de tiro (como haría un jugador cuidadoso).

**Para Ion (antes del build final):**
- **Ventana del juego:** `productName` es «ECLIPSE_KitProba» (aparece como título de la ventana y en la ruta de guardado). Si queréis cambiarlo, se hace en Player Settings y va en un commit aparte (está en `ProjectSettings`).
- **Build desde el perfil:** si compiláis desde el perfil Windows, aplicad la lista de escenas con `ECLIPSE/Jokoa/Build-eko eszenak ezarri (00_Hasiera lehena)` y quitad Development. Mi script ya pasa la lista y compila en Release.
- **Probar en el Editor:** en la barra de la Game View elegid «Play Maximized», o pulsad Shift+Espacio.

## A9 — Inventario, fusil, núcleos y últimos defectos (20/11/2026) — sin commit, **sin build nueva**

**Hecho y comprobado** (batch y capturas revisadas; Asset Store sin abrir: integración a ciegas):

- **Inventario (Tab)** reducido a una pantalla de EKIPAMENDUA ETA DATUAK de 900×620 (antes 1120×800 con 4 + 12 casillas vacías):
  - dos armas reales con icono del propio modelo (`ArmaIkonoTresna`): EMP (1) y fusil (2; bloqueado hasta cogerlo, con el sitio donde está);
  - objetos reales: vida y botiquines (+30, se usan al instante), energía EMP y balas de fusil;
  - datos: núcleos por misión y su utilidad (+150 cada uno, +500 por colección completa).
  - El modelo `Inbentarioa` ahora guarda las armas reales en las casillas 1 y 2; la barra 1–4 del HUD ha desaparecido.
- **Fusil** (Sci-Fi AK, CC BY; `FusilaTresna` → `Resources/Borroka/PF_Fusila_Jokalaria`):
  - automático, 30/60 (máx. 180), 13 de daño, retroceso y dispersión, recarga automática al vaciarse;
  - sonidos propios con SoX; efectos con `PistolaEfektuak` en tono cálido;
  - mismo camino de daño que la EMP (`KalteaJaso`): hiere a soldados (los vuelve hostiles), científicos y monstruos.
  - **Sujeción a dos manos con IK propio** (`JokalariFusilIK`, IK pass en la capa Arma con `JokalariBisualTresna`): las muñecas quedan a 0,0 cm del objetivo al estar preparado y al apuntar.
  - Se lleva a la espalda con la EMP en la mano.
  - Se coge al empezar M2 (y en M3 si aún no se tiene); los monstruos dejan cajas de balas.
  - Cambio de arma: 1/2/Q/rueda, y en el mando RB o la cruceta →.
  - Se conserva en el guardado y entre misiones.
- **Núcleos:** +150 puntos, +500 por colección completa y sonido propio, con un único mensaje (sin nota duplicada).
  - Se guardan y se restauran (desactivados y contados, sin volver a puntuar).
  - Aparecen en la victoria: Datu-nukleoak y Bilduma osatuak.
- **Munición:** la EMP recarga sola si está a 0/0 (1 carga cada 6 s, hasta 2) y cada misión empieza con al menos 16.
  - HUD: el estado (BIRKARGATZEN / LARRIALDIKO KARGA…) ya no se solapa con el número.
  - Lista de armas encima del panel; mensajes subidos para no tocarla.
- **Continuar tras ganar:** al terminar M3 la partida queda «Amaituta».
  - JARRAITU queda desactivado y se ve desactivado (texto gris), con «Partida osatuta · N puntu».
  - PARTIDA BERRIA ya no pide confirmación.
- **Pulido de interfaz:** la retícula se oculta con inventario, mapa o pausa; los textos de los marcadores quedan dentro de la pantalla; la tabla de controles tiene panel oscuro y la fila de arma.
- **AUKERAK → DISTIRA:** esposición de −0,6 a +1,2 EV mediante un volumen aparte; `VP_Eclipse` y URP sin tocar.
  - Medido en escena neutra: +0,9 EV → luminancia 0,330 → 0,457.
  - **Para M2 y M3 se deja en manos del jugador** (yo no veo esas misiones).
- **Científico:** dos tonos en los dos slots de UAL (cuerpo gris claro y articulaciones azul oscuro) más tableta de datos en la mano. Retratos revisados.
- **Nave de la cinemática:** diseño propio en Blender (`a2_blender/scripts/a9_ontzia.py`, 10 632 triángulos) que sustituye el kitbash.
  - Puerta y rampa en +X (comprobado por la herramienta) y la misma coreografía; escena 07 regenerada por `ZinematikaTresna`.

**Pruebas:**
- EditMode 108/108 (7 nuevas).
- Fusil 29/0, NPC 56/0 (incluido el fusil contra un soldado: 150 → 137 y hostil).
- HUD M1/M2/M3 70/97/75.
- Flujo completo 27/0 (fusil 17/40 con JARRAITU, núcleo restaurado, M3 → «Amaituta», JARRAITU desactivado).
- Robots M1/M2/M3 199/348/312 m.
- Interacción, combate en misión y contenido ×3; combate 47, Creep 32, pistola 15, jugador 54 y cinemática 18; todo sin fallos.

**Capturas para aprobar:** `~/ECLIPSE_babeskopia/a9_20261120/kapturak_behinbetikoak/index.html` (44).

**Pendiente / para Ion:**
- Revisión visual en las misiones (Asset Store): fusil y foco con el kit, DISTIRA en M2 y M3, soldados, sangre y Creep.
- Mando físico sin probar.
- Las partidas guardadas antes de A9 se descartan (cambian los campos del guardado): hay que empezar PARTIDA BERRIA.
- El build Windows y el ZIP siguen pendientes de vuestra aprobación. La build A7 está intacta.

**Commit propuesto (Ion):** `feat(eclipse): A9 inbentario trinkoa, fusila (IK, tiro automatikoa, gordeketa), datu-nukleoen sariak, partida osatua, distira-aukera, zientzialaria eta ontzi berria`

## A9: publicación Windows (20/11/2026, autorizada por Ion). Sin commit

- **Artefacto:** `~/ECLIPSE_babeskopia/entrega_a9_20261120/ECLIPSE_ProtocolZero_Final_SFX.exe`.
  - Tamaño: 510 345 366 bytes.
  - SHA-256: `ce1a11d7bf7f60a1ab94da6ee361fe3288da84a70b6088d857500ab1500f76b3`.
  - Es un WinRAR SFX con el módulo `Default.SFX` y el script `Setup=ECLIPSE_ProtocolZero.exe`, `TempMode`, `Silent` y `Overwrite`.
  - La build sin comprimir (216 archivos, 1,89 GiB) se conserva junto a él.
- **Escenas:** `00_Hasiera`, Mision01, Mision02, Mision03 y `Proba/07_AmaieraZinematika`, aplicadas con `JokoFluxuaTresna -eclipseBuildZerrenda`. Las demás quedan excluidas (se conservan en el proyecto).
- **ProjectSettings, por API (commit aparte):**
  - `productName` pasa a «ECLIPSE - Protocol Zero»;
  - `EditorBuildSettings` queda con las 5 escenas.
  - El ejecutable es `ECLIPSE_ProtocolZero.exe`: `BatchWindowsBuild -eclipseExe`.
- **Herramientas:**
  - `JokoFluxuaTresna` gana `-eclipseExe`, `-eclipseQA` (`ECLIPSE_AUTOPROBA`, no se distribuye), la comprobación de `levelN` y DoNotShip, y `BatchProduktuIzena`.
  - `AutoProbaQA` (solo QA) recorre menú → M1 → M2 → M3 → cinemática → victoria → menú completado.
- **Verificación:**
  - `file`: PE32+ x86-64;
  - `unrar t`: All OK;
  - `unrar lb`: 216 archivos, idénticos a la build;
  - Wine: la Release llega al menú, la QA hace el recorrido completo en 27 s (código 0) y el SFX se extrae y se lanza solo.
  - Pruebas Unity: EditMode 108/108, flujo 27/0, fusil 29/0, HUD M2 97/0 y NPC 56/0.
  - Informe: `entrega_a9_20261120/PROBA_TXOSTENA.md`.
- **Pendiente para Ion:**
  - probar en Windows 10/11 real (pantalla completa nativa, mando físico y SmartScreen);
  - subir el SFX y poner el enlace en `ECLIPSE_Entrega_Moodle.txt`.
  - Opcional: borrar la extracción de la prueba en el prefijo de Wine (`Temp/RarSFX0`, 1,9 GB).

**Commits propuestos (Ion):**
1. `chore(eclipse): A9 argitalpena: productName «ECLIPSE - Protocol Zero» eta build-eko 5 eszenak` (solo `ProjectSettings/`).
2. `build(eclipse): A9 Windows build-tresna (-eclipseExe, -eclipseQA, egiaztapena) eta AutoProbaQA ibilbide osoa`.

## A10.0: auditoría de solo lectura de escenarios e iluminación (26/11/2026). Sin commit; **espera la aprobación de Ion**

Nueva entrega: **02/12/2026**. Informe completo: `~/ECLIPSE_babeskopia/a10_20261126/AUDITORIA_A10.md`, con datos y logs en `auditoria/`.

- **Solo lectura comprobada:** hashes antes y después de `Assets`, `ProjectSettings` y `Packages`. Los 2952 archivos previos están idénticos. Solo son nuevos `Editor/Tresnak/EszenaEraikitzailea.A10Auditoria.cs` y su `.meta`. Escenas sin guardar y A9 intacto.
- **Herramienta nueva `BatchA10Auditoria`** (`-eclipseMaila N -eclipseIrteera <dir> [-eclipseA10IonKapturak]`), solo de Editor:
  - huecos de cielo con y sin oclusión desde todos los niveles transitables;
  - clasificación de cada rayo vacío;
  - cámara con la regla real del juego;
  - Light Probes, luces en tiempo real, Reflection Probes y lightmaps por sala.
- **Comprobado:**
  - **Cielo en M2:** la causa son los **datos de oclusión del 06/11**, que no se recalcularon tras A7.
    - Sin oclusión: 0 de 5706 vistas con cielo. Con oclusión: 394, hasta el 96 %.
    - Zonas: Sorgailuak (suelo, escalera y pasarela, en el antiguo muro z = 48,75), Kontrola y los pasillos cercanos.
  - **M1:** el mismo problema; 789 de 5634 vistas (14 %): Mantentzea, LabNagusia y Harrera.
  - **M3:** bien, 0 vistas.
  - **Cámara en pasillos (tres misiones):** a unos 30° la cámara entra en el techo visual del tubo, porque el colisionador está por encima. Ocurre en el 45–51 % de las cámaras de pasillo con esa inclinación.
  - **Iluminación:**
    - los personajes solo reciben luz de probes, y en las salas altas no hay probes por encima de 1,7 m;
    - los probes de los pasillos están en 0,007–0,016 y la mayoría de las lámparas de pasillo están apagadas por diseño;
    - las salas rojas, AzkenBorroka (M3) y Mantentzea son muy oscuras;
    - los emisivos del kit son RealtimeEmissive y no contribuyen al horneado.
- **Propuesta:**
  - A10.1: respaldo y referencia;
  - A10.2: recalcular o retirar la oclusión y ajustar los colisionadores de techo de los pasillos, sin rehornear;
  - A10.3: probes en los niveles superiores, luz de pasillo, equilibrio de luces y postprocesado, con una prueba previa y un único horneado;
  - A10.4: validación.
- **Para Ion:** las 7 decisiones de la sección 15 del informe, y revisar las capturas `auditoria/unity2/ION_M{1,2}_ez_ireki_agenteak/` (no las he abierto).

**Commit propuesto (Ion):** `chore(eclipse): A10.0 irakurtzeko soilik den auditoria-tresna (BatchA10Auditoria) eta egoera`

### A10.1 y A10.2 (26/11/2026): hechos y verificados. Sin commit

Detalle: `~/ECLIPSE_babeskopia/a10_20261126/A10_1_A10_2_EMAITZAK.md`.

- **A10.1:**
  - respaldo completo verificado por SHA-256 (`A10_1_babeskopia/ECLIPSE_A9_osoa.tar`, 4189 archivos, `EGIAZTAPENA_OK`);
  - restauración por bloque en `blokeak/`, que solo lanza Ion;
  - batería de referencia de A9 y rendimiento por misión.
- **A10.2 A: oclusión de M1 y M2 recalculada.** Vistas con cielo: 789 → 0 y 394 → 0. Referencias obsoletas: 780 → 0 y 57 → 0. M3 sin tocar.
  - Solo cambian los `OcclusionCullingData.asset`.
  - Residuo en M2: 2 vistas con ≤ 1 % de píxeles.
- **A10.2 B: colisionadores solo para la cámara** en las piezas de pasillo a 2 m o más (252 / 366 / 284).
  - `excludeLayers` en todas las capas: no afectan a la jugabilidad.
  - Cámaras que atravesaban el techo en pasillos de M2: 395 → 0.
  - Los dinteles se probaron y se retiraron, porque bloqueaban consultas de jugabilidad.
- **Regresión** (comprobado):
  - robots 199 / 348 / 312 m;
  - interacción ×3;
  - cámara en Play ×3, con criterio ≥ 99,5 %;
  - EditMode 108/108.
  - **HUD M3 intermitente**, como ya pasaba en A9: el registro nuevo muestra un monstruo Creep en la ruta del robot de la prueba. No es de A10.

### A10.3 (26/11/2026): banco de iluminación terminado. **Parada antes del horneado definitivo**; sin commit

Detalle: `~/ECLIPSE_babeskopia/a10_20261126/A10_3_EMAITZAK.md`. Capturas para Ion: `kapturak_ion/M2_A9_A10_proposamena/index.html` (no las he abierto).

- **Escenas, lightmaps y ajustes oficiales sin cambios:** los hashes no cambian. Todo se ha probado en la copia `Eszenak/Proba/A10_Argiztapena/Mision02_Energia.unity`.
- **Causas medidas:**
  - **Luces horneadas atrapadas** dentro de tabiques o cajas: M2 ×4 (Mantentzea ×3, Biltegia), M1 ×1, M3 0. La rejilla de luces del generador no tiene en cuenta los tabiques interiores.
  - **Pasillos sin lámparas** (todas apagadas): 7 / 9 / 6 pasillos, con una mediana de 0,007–0,009.
  - **Salas rojas sin luz horneada:** su luz es un pulso en tiempo real.
  - **Sin sondas** sobre pasarelas y plataformas: en M2 la más cercana estaba a 4,2 m.
- **Técnicas validadas en el banco:**
  - **liberar las luces atrapadas:** se divide la luz en dos o se mueve, sin cambiar color ni intensidad;
  - **lámpara de emergencia** en tiempo real, 1 de cada 4 a 0,45: en pasillos oscuros, 0,007 → 0,029 y casi negros 31 → 10 de 46;
  - **relleno neutro de 4200 K** al 30 % junto a cada luz roja: el rojo domina (G/R ≤ 0,32) y la superficie casi negra baja en Mantentzea del 72 % al 32 % y en Irteera del 34 % al 4 %;
  - **luces de generador** con el color de la bobina;
  - **sondas en niveles altos:** 4,2 → 1,5 m.
  - **Rendimiento:** igual que A9, dentro del ruido de medida: 3,75 ms de mediana con oclusión, frente a 3,68–4,11 ms en cuatro mediciones de A9.
- **Descartado por falta de efecto o por coste** (comprobado):
  - lámparas *Mixed*: ≤ 0,003 de luz y +12 % de tiempo de fotograma;
  - 3 rebotes: +1 %;
  - bloom: 0 %;
  - rejilla de rellenos independiente de la sala.
- **Pruebas:** EditMode 108/108; herramientas idempotentes; hashes oficiales intactos.
- **Escena neutra propia** (posprocesado, casco y luz de personaje): la luz de personaje en una capa de render propia triplica la luz de HypJo sin iluminar el entorno (comprobado píxel a píxel). Es la única técnica que resuelve el protagonista casi negro.
- **Defecto previo encontrado:** sondas atípicas ya en A9 (33 / 19 / 24; la peor ×46, lejos de cualquier luz).
  - Con multiplicador de sondas 16 y a 16 texel/m bajan los extremos: J1 y J2 de 0,68 y 0,77 a 0,24 y 0,29, y la peor de ×16,5 a ×10,8.
  - No baja el número de atípicas lejos de luces: 29 frente a 18 en A9.
  - **Pendiente:** una prueba de ruido en el banco antes del horneado definitivo (512 muestras indirectas, o paneles emisivos sin GI).
- **Decisiones de Ion** (sección 7 del informe):
  1. aprobar la fase definitiva (sección 8);
  2. multiplicador de sondas 16 en `ECLIPSE_Mailak.lighting`;
  3. posprocesado;
  4. casco;
  5. luz de personaje;
  6. sala del minuto 01:22;
  7. conservar o borrar las copias de prueba.

**Commit propuesto (Ion):** `feat(eclipse): A10.1–A10.3 oklusioa berriz kalkulatuta (M1, M2), kameraren kolisioak pasilloetan eta argiztapen-bankua`

- **Contenido:**
  - A10.2 en escenas oficiales: `Mision01/02/03.unity` (colisionadores de cámara) y `Mision01/02_*/OcclusionCullingData.asset`;
  - herramientas `Editor/Tresnak/EszenaEraikitzailea.A10*.cs`, `ProbeJartzailea.cs` y `MailaArgiak.cs`;
  - informes `docs/qa/tresnak/*2026-11-26*` y `UV2_Mision02_Energia.md`;
  - este `estado.md`.
- **Opcional:** el banco `Eszenak/Proba/A10_Argiztapena/` pesa unos 68 MB entre lightmaps y probes. Puede quedarse fuera del commit, porque las herramientas lo regeneran.

### Control en directo del Editor: Unity CLI 1.1.0 y Pipeline 1.0.1 (26/11/2026). Sin cambios en el proyecto; sin commit

Detalle: `~/ECLIPSE_babeskopia/pipeline_20261126/PIPELINE_PROBA_TXOSTENA.md`.

- **Comprobado en el Editor abierto** (PID 351776, sin batch):
  - conexión, escena, jerarquía y consola;
  - `script eval` y `script run` con archivos fuera del repositorio;
  - Play Mode, con prueba de que los fotogramas avanzan (`job wait` sobre `frameCount`);
  - menú principal, por botones, log y captura;
  - partida de prueba en M1 sin guardar (`JokoGordetzailea` desactivado en Play; el hash de la partida no cambia);
  - rendimiento en directo con `diagnostics get_performance` (draw calls 3338, SetPass 126).
- **Limitaciones:**
  - `runtime simulate_key` no mueve a HypJo en el Editor: la tecla llega al búfer del Editor y no al del juego.
  - `editor focus` no consigue el foco en GNOME.
  - Mover a HypJo exige un dispositivo virtual y los ajustes del Input System cambiados en memoria (+5 m en 1,7 s, comprobado).
- **Riesgos:** «PARTIDA BERRIA» borra la partida guardada, y las pruebas en batch escriben en la misma partida; la actual, de las 18:43, es probablemente de ellas.
- **Fase 2 (27/11), hecha:** herramienta aprobada e implementada; ver la sección siguiente.

### Pipeline fase 2: herramienta QA de entradas virtuales (27/11/2026). Sin commit; **parada antes del horneado definitivo de A10**

Detalle: `~/ECLIPSE_babeskopia/pipeline_20261126/PIPELINE_PROBA_TXOSTENA.md`, secciones 3.1–3.7.

- **Herramienta** (`Assets/_Eclipse/Editor/Tresnak/QA/`, ensamblado de Editor, **fuera de la build**):
  - `Qa.cs`, API para Pipeline.
  - `QaSaioa.cs`, aislamiento, verificación y recuperación (menús `ECLIPSE/QA/Egoera` y `ECLIPSE/QA/Berreskuratu`).
  - `QaSarrera.cs`, teclado, ratón y mando virtuales, con `QaKontrolak` (solo controles reales, con su archivo y línea).
  - `QaGidaria.cs`, conductor por fotograma, objeto oculto solo en Play.
  - `QaLanak.cs`, tareas de mantener, girar, recorrer y disparar.
  - `QaEgoera.cs`, estado, eventos, luz de HypJo y cruce de cámara.
- **Aislamiento de partidas:** `JokoGordeketa.Bidea()` lee una clave de `SessionState` solo en el Editor (`#if UNITY_EDITOR`). Con una sesión QA, las partidas van a `Temp/ECLIPSE_QA/`.
  - Comprobado en la compilación Release de los scripts del jugador: no hay rastro de la clave ni de `SessionState`.
  - Pruebas nuevas en `JokoGordeketaTests` (2): **EditMode 110/110**.
- **Prueba en directo en M1, todo con entradas virtuales:**
  - menú → PARTIDA BERRIA con Intro → M1, con el guardado en la carpeta QA;
  - andar 4,48 m, girar 90,0°, cámara vertical;
  - correr a 6 m/s, saltar 1,02 m, agacharse a 1,1 m;
  - terminal a 89 m más E: objetivo `kodea` cumplido;
  - EMP: error de apuntado 0,4°, munición 8 → 7, impacto válido en Creep_01 (vida 170 → 145);
  - recargar, inventario, pausa y linterna;
  - mando: sticks, South, RT, West, cruceta y Start;
  - 0 errores de consola.
  - Al salir de Play: 3 dispositivos quitados, ajustes restaurados, **partida intacta**, claves del juego sin cambios (`ECL_QA_OK`).
- **Incidencias resueltas durante la prueba:**
  - Unity no deja añadir un MonoBehaviour de la carpeta `Editor`: se usa el patrón anidado de `RobotKontrola`;
  - el informe no incluía el detalle de la verificación;
  - las claves `PT_*` del paquete de pruebas de rendimiento se marcaban como del juego.
- **Pendiente / decisiones de Ion:**
  1. ~~Aislar los robots en batch~~: hecho el 27/11 con la opción B (sección siguiente).
  2. Las decisiones de A10.3 siguen pendientes (sección 7 de `A10_3_EMAITZAK.md`).

**Commit propuesto (Ion):** `feat(eclipse): QA tresna (sarrera birtualak, Pipeline) eta proba-gordeketen isolamendua (Editorean bakarrik)`
- Archivos: `Assets/_Eclipse/Editor/Tresnak/QA/` (6 `.cs` y sus `.meta`), `Scriptak/Jokoa/JokoGordeketa.cs`, `Tests/EditMode/JokoGordeketaTests.cs`, `docs/qa/tresnak/QaSaioa_2026-11-27.md` y este `estado.md`.

### Bloque 07: aislamiento automático de los procesos batch, opción B (27/11/2026). Sin commit

Respaldo: `~/ECLIPSE_babeskopia/a10_20261126/blokeak/07_batch_isolamendua/` (copias, SHA-256, manifiestos, `AURREBISTA.diff`, logs).

- **Hecho y comprobado:**
  - `QaSaioa`: cualquier proceso batch abre su propia sesión QA en `[InitializeOnLoad]`, antes de `-executeMethod` y `-runTests`.
    - La sesión hace la copia y el SHA-256 de la partida y las preferencias, y una sola sesión cubre todo el proceso.
    - Se verifica al salir (`quitting`) y desde fuera (`unity_batch.sh` + `qa_egiaztatu.py`).
    - Se excluyen los `AssetImportWorker`.
  - `JokoGordeketa` (solo Editor): en batch, sin aislamiento, el guardado se bloquea con una excepción. La ruta real no se devuelve nunca.
  - `JokoAukerak` (solo Editor): en sesión QA o en batch, las opciones van a memoria, cada sesión con los valores por defecto. Tus `PlayerPrefs` no se leen ni se escriben.
  - Pruebas: 2 nuevas en `JokoAukerakQaTests` y 3 en `JokoGordeketaTests`. Las pruebas que tocan la clave QA la restauran en lugar de borrarla.
- **Resultados:**
  - Editor abierto: EditMode 113 correctas y 2 *Inconclusive* (solo batch); partida y preferencias idénticas.
  - Batch real con Unity cerrado:
    - robot `FluxuaProba`: 27/27, con unas 10 escrituras y borrados de partida, todos en la carpeta QA;
    - EditMode: 115/115;
    - partida real `961c97c7…` intacta; en las preferencias solo cambian las claves de sesión de Unity.
  - Release: la compilación de los scripts del jugador no contiene la clave QA, `SessionState`, `QaBiltegiaAktibo` ni `KarpetaAukeratu`.
  - Postauditoría: solo 4 archivos modificados y 2 nuevos (prueba y `.meta`); escenas sin cambios.
- **Fallo encontrado en la postauditoría y corregido:** los procesos de importación de Unity (`AssetImportWorker`, batch) abrían sesiones QA: `qa_saioak/20261127_015501_batch_batch_3678*`, que solo contienen copias. Ahora se excluyen. Esas dos carpetas se pueden borrar si quieres.
- **Skill `herramientas-3d` consolidada** como guía de coordinación y metodología:
  - ciclo de 10 pasos y skills oficiales en lugar de duplicarlas;
  - referencias nuevas: QA interactivo, licencias y exportación;
  - `unity_batch.sh` con `-runTests` y verificación QA externa;
  - `qa_egiaztatu.py`.

**Commit propuesto (Ion; aparte del de la fase 2):** `feat(eclipse): batch prozesuen QA isolamendu automatikoa (gordeketa blokeatuta hasieratu gabe, aukerak memorian)`
- Archivos: `Editor/Tresnak/QA/QaSaioa.cs`, `Scriptak/Jokoa/JokoGordeketa.cs`, `Scriptak/Jokoa/JokoAukerak.cs`, `Tests/EditMode/JokoGordeketaTests.cs`, `Tests/EditMode/JokoAukerakQaTests.cs` (+`.meta`), `docs/estado.md` y `docs/qa/tresnak/QaSaioa_2026-11-27.md`.

### QA interactivo A10 con Pipeline (27/11/2026, Editor abierto). Sin commit; sin horneado

Informe: `~/ECLIPSE_babeskopia/a10_20261126/pipeline_a10/A10_PIPELINE_PROBAK.md`.

- **A9 frente al banco A10, en directo y en las mismas posiciones:**
  - A10 corrige las zonas oscuras: Mantentzea ×5,6, Irteera ×5,3, J1 ×2,7.
  - Pero amplifica las sondas atípicas: centro de Kontrola 0,47 (mediana de la sala 0,19) y pasarela norte de Sorgailuak **1,16**, frente a 0,07 en A9.
  - Cámara: 0 cruces en los barridos de 360° de los 8 puntos.
  - Consola: 0 errores.
  - Refuerza la decisión 2 de A10.3: prueba de ruido de sondas antes del horneado definitivo.
- **Defectos encontrados (propuestas pendientes de Ion):**
  - D1: faltan 2,4 m de barandilla en la pasarela de Sorgailuak, esquina noreste (M2, x 65,10–67,50, z 48,75, a 4,6 m); se puede caer.
  - D2: las luces de los tubos del kit están a 1,16 m, a la altura del pecho, en el camino: 15/18/15 encendidas en M1/M2/M3. Posible destello sobre HypJo; necesita revisión visual.
  - D3: cámara a 0,7 m en la pasarela este.
  - D4: el NavMesh no cubre la pasarela (observación).
- **Bloque 08, herramienta QA corregida:**
  - Los ajustes del Input System se cambian en el mismo objeto. La versión de la fase 2 los destruía y dejaba 2 errores en cada Play posterior; 5 ciclos verificados.
  - `Joan` comprueba la altura.
  - El estimador de luz directa tiene límite.

**Commit propuesto (Ion):** `fix(eclipse): QA tresna — Input System-en ezarpenak lekuan (ez ordezkatu), Joan altuera, argi-estimazioa mugatuta`
- Archivos: `Editor/Tresnak/QA/QaSarrera.cs`, `QaLanak.cs`, `QaEgoera.cs` y `docs/estado.md`.

### A10.4 (27/11/2026, sesión autónoma): correcciones aprobadas, QA e iluminación. Sin commit, sin build y sin horneado de misiones

Informe: `~/ECLIPSE_babeskopia/a10_20261126/A10_4_EMAITZAK.md`. Ruta de revisión: `docs/qa/A10_4_ikuskapen_ibilbidea.md` (menú `ECLIPSE/QA/Ikuskapen-puntuak (A10.4)`). Galerías: `~/ECLIPSE_babeskopia/a10_20261126/a10_4/kapturak_ion/index.html`.

- **Aplicado en escenas oficiales** (batch con Unity cerrado; respaldo en `blokeak/09_a10_4_barandak`; solo cambian los 3 `.unity`):
  - Barandillas que faltaban:
    - M2, esquina NE de Sorgailuak: se caía por la ventana a Kontrola; era además un atajo de 44 m frente a 87 m que usaba el robot;
    - M1, mirador de LabNagusia: hueco de 1,05 m.
  - Pasamanos en las escaleras de M1, M2 y M3: el bordillo de 0,35 m se subía al moverse de lado.
  - Herramienta `EszenaEraikitzailea.A10Barandak.cs`; datos en `MailaDatuak.cs` y `MailaPrototipoak.cs`.
  - Verificado con la auditoría de caídas (0/0/0) y en Play con teclado virtual en las tres oficiales.
- **Código aplicado y verificado:**
  - Cámara en dos pasos (`EsploratzaileProba.cs`, `KameraKokapena`), nunca peor que la anterior. Pasarela este: 0,7 → 2,2 m. Experimento con la cámara de A9: las muertes ocasionales del robot de M3 en el combate final no dependen de la cámara.
  - Linterna que ya no atraviesa las paredes (`JokalariArgia.cs`, `FokuAurrerapena`): de 5 de 6 paredes a 0 de 8.
  - Pruebas `KameraKokapenaTests` (4) y `FokuAurrerapenaTests` (3).
- **QA:**
  - `QaSaioa.BetiIsolatu`: aísla todos los Play de una sesión del Editor;
  - ventana `QaIkuskapena`: 16 puntos de revisión con aislamiento.
- **Experimental (solo copias `Eszenak/Proba/A10_4/`), decide Ion con la galería:**
  - D2: luces de los tubos a 2,10 m ×1,4. Quita destellos de ×300 sobre HypJo, pero el suelo baja un 35 % y el techo sube ×3,4.
  - D2b: luz de la base del núcleo de M3 metida dentro de la base (casco 52 → 13).
- **Sondas (decisión 2 de A10.3):** banco `Proba/A10_4_Zarata512`, con 512 muestras indirectas.
  - Atípicas 37 → 5; Kontrola 0,47 → 0,22; pasarela norte 1,15 → 0,37. Las dos «anomalías» eran ruido.
  - Recomendado para el horneado definitivo: unos 2 minutos por misión.
- **D4:** los enemigos no suben a la pasarela porque el NavMesh (agente de 1,8 m) se corta bajo el tubo de 1,425 m. Los Creep de M2 están en otras salas. **Decide Ion.**
- **Regresión:**
  - robots M1 y M2 correctos (M2 395 m);
  - robot M3: muere en el combate final ~1 de cada 3 veces, con la cámara nueva y también con la de A9 (variabilidad del combate; la prueba no sabe continuar tras reaparecer);
  - interacción ×3, HUD ×3 (70/0, 97/0, 75/0), cámara en Play ×3, auditorías ×3 y flujo correctos;
  - HUD M3, 1 fallo de 62 en el punto intermitente conocido de A9;
  - EditMode 123/123 en batch (122 en el Editor tras quitar código sin uso).
- **Incidencia:** la partida real se reescribió el 27/11 a las 02:25 por Play sin QA de la sesión anterior (solo cambian fecha y suma de control). Hay copia; no se ha restaurado.

**Commits propuestos (Ion):**
1. `fix(eclipse): A10.4 erorketa-babesak — falta ziren barandak (M1, M2) eta eskaileretako eskubandak (A10Barandak)`
   - Archivos: `Eszenak/Mision01/02/03.unity`, `Editor/Tresnak/EszenaEraikitzailea.A10Barandak.cs` (+`.meta`), `EszenaEraikitzailea.MailaDatuak.cs`, `EszenaEraikitzailea.MailaPrototipoak.cs` y `docs/qa/tresnak/*2026-11-27*`.
2. `fix(eclipse): kamera bi urratsetan eta kasko-argia hormen aurrean (A10.4)`
   - Archivos: `Scriptak/Proba/EsploratzaileProba.cs`, `Scriptak/Efektuak/JokalariArgia.cs`, `Editor/Tresnak/EszenaEraikitzailea.A10Auditoria.cs`, `Tests/EditMode/KameraKokapenaTests.cs` y `FokuAurrerapenaTests.cs` (+`.meta`).
3. `feat(eclipse): QA — Play guztiak isolatuta (BetiIsolatu) eta ikuskapen-puntuen leihoa`
   - Archivos: `Editor/Tresnak/QA/QaSaioa.cs`, `Qa.cs`, `QaIkuskapena.cs` (+`.meta`), `docs/qa/A10_4_ikuskapen_ibilbidea.md` y este `estado.md`.
4. Cuando decidas D2 y D2b: `Editor/Tresnak/EszenaEraikitzailea.A10HodiArgiak.cs` y la aplicación en batch.
5. **No incluir** las copias `Eszenak/Proba/A10_4*` (≈150 MB) salvo que quieras conservarlas en el repositorio.

## A11 (27–28/11/2026): narrativa, katana, audio y protagonista (Claude; sin commit; **misiones oficiales sin tocar**)

**Registro detallado:** `~/ECLIPSE_babeskopia/a11_20261127/A11_AURRERAPENA.md`. Todo se ha comprobado en Play en bancos aislados con QA; la partida real `c988dd88` sigue intacta.

**Hecho:**
- **Katana:**
  - modelo, vaina y sonidos propios;
  - `KatanaLogika` con 13 tests;
  - combo bajada–subida–bajada y pesado con carga, sincronizados con el corte real del clip UAL1 `Sword_Attack`, que se ha muestreado;
  - compensación del giro del cuerpo;
  - el impacto se registra cuando la hoja pasa por el objetivo y la punta no atraviesa el suelo;
  - sacudida de cámara y pausa de impacto.
- **Capa y capucha:** retiradas por decisión de Ion. Los recursos se conservan en `Prefabak/A11/Baztertuak/`, en Blender y en `JokalariKapa`, que no se usa.
- **Proporciones:** soldado a 1,80 m con `NpcTresna` (×0,865); HypJo visual ×1,05.
- **Narrativa:**
  - diálogos con opciones y decisiones guardadas aparte (`eclipse_narratiba.json`);
  - documentos y archivo (J);
  - aula 2AG3 en el banco `Eszenak/Proba/A11/A11_Ikasgela.unity`;
  - profesor ficticio Dr. Ander Iruzkieta, con respuestas A/B/C; la C desencadena una transformación hostil (`IrakasleEtsaia`).
- **Introducción:**
  - banco `Eszenak/Proba/A11/A11_Sarrera.unity`, unos 50 s, saltable; carga M1;
  - explica quién es HypJo, qué es ECLIPSE, qué es Protocol Zero, la misión y el peligro;
  - el menú la usa solo si la escena está en la lista de build (decisión de Ion).
- **Capa narrativa en M1–M3** (sin tocar las escenas; se desactiva en batch y en AutoProba):
  - carteles con significado (J1 → ATARIA, LAB1 → 2AG3, puerta ciega → 1AG3…) y nombres en el mapa;
  - fases narrativas;
  - aula 2AG3 en Lab1 con el profesor;
  - 7 personajes con diálogo y decisiones;
  - 14 documentos;
  - código condicionado en M1;
  - objetivos `irakaslea`, `arana` y `egia`.
  - Historia: `docs/narratiba/ProtocolZero.md`.
- **Audio:**
  - v1: 34 WAV propios (SoX y espeak-ng en euskera).
  - **v2 (28/11):** 120 WAV propios sintetizados con numpy (`Resources/Audioa/A11v2`):
    - pasos sincronizados con el contacto del pie, por superficie y por tipo (HypJo, científico, soldado, monstruo);
    - katana, EMP y fusil con variaciones;
    - ambiente 3D y reverberación por sala en las misiones;
    - música por estados (menú, exploración con silencios, tensión, combate, reactor, huida) con *ducking*.
  - A/B en Aukerak («SOINU-BERTSIOA») y en `~/ECLIPSE_babeskopia/a11_20261127/audio/AB_entzuteko/`.
  - No hay Audio Mixer: categorías en código. Las grabaciones reales (Kenney, CC0) están pendientes de que Ion las descargue.

**Pendiente:**
- historia completa M1→M3 e integración en las misiones (primero en copias);
- señalización (J1/J2 → nombres);
- audio con grabaciones reales;
- introducción en el flujo real.

**Decisiones de Ion:**
- Añadir la introducción a la lista de escenas de build (`ProjectSettings`), que requiere su autorización.
- Revisión visual de la escala (agachado bajo el tubo `__005` de M2).
- Revisión visual de la katana y del aula.
- Descargas CC0: UAL2, para tener ataques de espada distintos.

> **Actualización 28/11 (A11.10):** varios puntos anteriores ya están resueltos:
> - grabaciones reales (audio v3);
> - introducción en el flujo real (autorizado; en la lista de compilación);
> - UAL2 integrado;
> - tubo de M2 comprobado, con 0,18 m de margen.
>
> El estado vigente está en la sección siguiente.

### A11.10 (28/11/2026): recursos reales, audio v3, katana UAL2, intro, patinaje, PNJ y profesor. Sin commit; sin build

**Hecho y comprobado en Play** (QA aislado; partida `c988dd88` y escenas M1/M2/M3 con el mismo hash; EditMode: 154 pasan, 0 fallan, 2 inconclusos; consola con 0 errores):

- **Acceso externo:**
  - **Chrome:** funciona. El fallo inicial se debía a que el navegador no estaba abierto.
  - **Descargas:** 25 paquetes CC0 y UAL2 desde Kenney, OpenGameArt e itch.io, auditados.
  - **Dónde están:** `~/ECLIPSE_babeskopia/a11_20261127/candidatos/`, con original intacto, SHA-256, `ITURRIA.md` e índice `AURKIBIDEA.md`.
  - **Freesound:** se puede buscar, pero descargar exige cuenta (Ion).
- **Audio v3** (`Resources/Audioa/A11v3`, 145 clips):
  - **Contenido:** grabaciones reales con procesado ligero (pasos, PNJ, katana, EMP, fusil AR-15, impactos, ambientes, interfaz y música).
  - **Sonoridad:** igualada a v2; fusil y golpe metálico de katana, 2–4 dB por debajo para no saturar.
  - **Eventos nuevos:** terminal aceptado/denegado, objetivo completado, barrera de energía y voz del monstruo.
  - **Opciones:** «SOINU-BERTSIOA (A/B/C)» V1/V2/V3, guardada en `JokoAukerak` y respetando el aislamiento QA. **v3 por defecto.**
  - **Escucha:** `~/ECLIPSE_babeskopia/a11_20261127/audio/AB_entzuteko_v3/`.
  - **Licencias:** `LICENSES/ThirdParty.md` §3 octies.
- **Katana con UAL2** (`Datuak/Animazioa/UAL2/`):
  - **Ligeros:** B horizontal, A diagonal ascendente (cuerpo −40°) y Dash horizontal bajo.
  - **Pesado:** el `Sword_Attack` de UAL1, sin cambios.
  - **Impactos:** la hoja llega a 0,02–0,20 m de la zona golpeada.
  - **Opciones:** A/B «KATANA-ERASOAK».
  - **Tests:** `A11KatanaUal2Tests`, 3.
- **Introducción en la lista de compilación** (autorizado; respaldo de `ProjectSettings` en `blokeak/09_sarrera_build_aurretik/`):
  - PARTIDA BERRIA → intro → M1 en la esclusa, con los controles de vuelta.
  - Esc la salta en unos 4 s.
  - JARRAITU no la repite.
  - Corregido: el cargador del menú en el Editor (ruta fija) y el cursor durante la intro.
- **Patinaje:**
  - **Umbrales del blend tree:** Trote 4,59 y Sprint 9,53, calculados con un modelo de normalización de ciclos.
  - **Al andar:** de +0,40 a +0,06 m/s.
  - **Al correr y agachado:** dentro del ruido.
- **Casco ×1,05:**
  - Bajo el tubo de Sorgailuak (M2), HypJo agachado deja 0,18 m de margen.
  - Se mantiene la escala.
- **PNJ:**
  - **Trabajo:** terminal ↔ mirar.
  - **Diálogo:** estado `Hitz`.
  - **Científicos quietos:** gestos de reposo variados (UAL2).
  - **Soldados:** sin gestos (fusil en la mano).
- **Profesor:**
  - **Transformación de 3,4 s:** dolor → negar → zarpazos de zombi, con luz roja pulsante, parpadeo de las luces cercanas, voz de humano a monstruo y temblor de cámara; después aparece el enemigo.
  - **Comprobado** en el banco `A11_Ikasgela`, con capturas.

**Pendiente:**
- **Revisión de Ion:**
  - escuchar A/B/C y elegir el audio por defecto;
  - revisar en Play la katana, los gestos de los PNJ y la transformación;
  - decidir si se sube UAL2 (24,8 MB) a Git.
- **Partida completa:** M1→M3 con la narrativa activa, guardar/cargar, reaparición y persistencia de decisiones (la sesión anterior cubrió una parte).
- **Aula 2AG3, documentos y su interfaz:** pendientes de esta orden (§12 y §14).
- **Voces en euskera:** hay opciones de TTS investigadas (`aholab/AhoTTS`, `hitz-zentroa/aHoTTS`, `itzune/basque-piper-tts`), pero no se ha instalado nada. Las voces siguen siendo espeak-ng con efecto de radio.
- **Herramientas:** tras reconstruir un controlador, el prefab cargado en memoria ve `null` hasta reimportarlo (en disco es correcto). Convendría que las herramientas reimportaran.

**Decisiones de Ion:**
- Audio por defecto: v3, v2 o v1.
- Katana por defecto: UAL2 (ahora) o UAL1.
- Zancada al andar: a 3 m/s es larga (~1,7 m); acortarla exigiría bajar la velocidad de andar.
- Subir o no UAL2 (24,8 MB) a Git.

### A11.11 (28/11/2026): aula 2AG3, documentos, carteles, profesor y marcha. Sin commit; sin build; sin horneado

**Hecho y comprobado en Play** (QA aislado; partida real `c988dd88` intacta; escenas M1/M2/M3 con el mismo hash del inicio; EditMode 157 pasan, 0 fallan, 2 inconclusos solo de batch):

- **Aula 2AG3** (banco `A11_Ikasgela` y versión compacta en M1 por la capa narrativa, sin tocar la escena):
  - 19 modelos **Poly Haven CC0** (descargados con Chrome, decimados en Blender) y 11 modelos propios de Blender (mesa de laboratorio, pizarra, servidor, cartel…), con `A11AtrezzoTresna` (`ECLIPSE/A11/Atrezzoa`).
  - Puestos completos, mesa del profesor, servidores, mesa de sensores, estantería, tablón, fluorescentes, conductos, cuadro eléctrico. Textos TMP: Java en los monitores, diagramas, errores, commits, avisos, fórmulas en la pizarra y referencias a 2AG3/1AG3.
  - Recorrido de 13 puntos, combate y transformación del profesor comprobados. Silla con colisión solo en el asiento.
- **Carteles físicos** (`SeinaleKartela`, `PF_A11_SeinaleKartela`): placa con código, nombre largo, ID interno antiguo y color de departamento; sustituyen en runtime a las texturas pixeladas (M1 30, M2 40, M3 31).
  - **Corregido tras el bloqueo:** 2 carteles de M2 atravesaban columnas o paredes (el antiguo era plano). `NarratibaMisioKargatzailea.KartelaEgokitu` los desplaza (±0,6 m) o reduce (hasta 0,45) comprobando que siga habiendo pared detrás: M2 Bobinak −0,40 m; J4 TURBINAK +0,60 m y escala 0,80. Comprobado en las 3 misiones: 0 carteles con solapes.
- **Identidad de salas (M1):** grupo de servidores (sala de servidores) y puesto de seguridad (control), con 0 solapes medidos en Play. En M2 (Kontrola, Mantentzea) no hay hueco libre (0 candidatos): no se ha forzado.
- **Documentos (13, no 14):** nuevo `ArtxiboPanela` (TMP, marco industrial, fichas con ID, autor, fecha, departamento, asunto y nivel, marcas de nuevo/leído, pistas, desplazamiento). Teclado, mando y eventos de UI probados; ratón real pendiente de Ion. Resumen en el inventario (DOKUMENTUAK x/13). El estado «leído» es solo de memoria (el formato de guardado no cambia; test `A11ArtxiboTests`).
- **Profesor:** `IrakasleJarrera` (escribe → te mira a 4,2 m → vuelve), estados `Begira` y `Hitz_Haserre`; nueva pregunta «Java ala Python?». Ramas amistosa (M1, objetivo completado) y hostil (banco) comprobadas.
- **Narrativa:** Protocol Zero en dos fases (aislamiento activo; apagado bloqueado por el experimento), coherencia de documentos 004 y de emergencia, mensaje de huida de M3.
- **Marcha A/B** (Aukerak → IBILERA): B = copia `Resources/Jokalaria/AC_Jokalaria_IbileraB` (`A11IbileraTresna`, idempotente) con pasos de 1,17 m a 154/min a la misma velocidad; el correr no cambia. A (actual) por defecto. La B no se regenera con `JokalariBisualTresna`: si cambia `AC_Jokalaria`, volver a ejecutar `ECLIPSE/Jokalaria/Ibilera B`.
- **Katana:** desenvainar, combo de 3 (30/30/42), pesado, envainar al cambiar de arma y vuelta con RB.
- **Regresión completa:** menú → intro → M1 (profesor amistoso, archivo) → M2 (banderas conservadas) → muerte y reaparición → M3 → cinemática final, sin duplicados ni errores. El `NullReference` de la sesión anterior era de la herramienta QA (Play ya se había detenido); ahora lo avisa.
- **Bloqueo del 28/11 (19:59):** OOM global del kernel. El Editor llegó a ~18 GB (RAM + swap) y la swap de 8 GB se agotó tras muchas sesiones de Play. No fue la NVIDIA. Ahora se vigila con `scripts/mem.sh` (aviso a 12 GB). Log guardado en `informes/a11_11/Editor_oom_20261128.log`.

**Pendiente:**
- **Ion en Play:** ruta `docs/qa/A11_11_berrikuspena.md` (aula, carteles, archivo con ratón real, profesor, marcha A/B).
- **Voces en euskera:** investigado; no se ha instalado nada. Recomendado Piper + voces HiTZ/Aholab Maider y Antton (CC BY 4.0). Necesito permiso para (1) descargar ~127 MB de modelos y (2) instalar Piper en un venv aislado (`~/ECLIPSE_babeskopia/a11_20261127/tts_venv`). Muestras actuales de espeak-ng en `audio/ahots_laginak_espeak/`. Informe: `informes/a11_11/ahotsak_ikerketa.md`.
- **Audio v3:** sin cambios en esta fase (no se detectaron categorías deficientes nuevas).
- **UAL2 en Git:** no subir hasta verificar la licencia de redistribución.

**Decisiones de Ion:** marcha A o B; densidad del aula; aprobar o no la descarga de voces.

### A11.12 (28/11/2026): voces en euskera y cierre de integración. Sin commit; sin build; sin horneado

**Hecho y comprobado en Play** (QA aislado; partida real `c988dd88` intacta; EditMode 159 pasan, 0 fallan, 2 inconclusos de batch; consola con 0 errores):

- **Voces (autorizado por Ion):**
  - Piper 1.8.0 en `~/ECLIPSE_babeskopia/a11_20261127/tts_venv` (uv, aislado; el Python de Fedora no se ha tocado).
  - Voces **Maider y Antton** (HiTZ/Aholab): modelo Apache-2.0, voz **CC BY 4.0** (atribución en `LICENSES/ThirdParty.md` §3 decies). Descargadas desde Chrome; hashes iguales a los oficiales. Procedencia: `candidatos/tts/ITURRIA.md`.
  - **Muestras para vuestra revisión:** `audio/piper/laginak_v2/`, con 11 papeles: espeak actual, Piper sin procesar, Piper procesado y, para la radio, un procesado más suave. **No he podido escucharlas.**
  - **Perfiles por personaje** (velocidad, variación, pausas, tono ±300 cents como máximo y entorno SoX):
    - radio moderada para Agintaritza;
    - megafonía para el sistema;
    - laboratorio para Olano, Zabala y Lasa;
    - aula para el profesor Iruzkieta;
    - sala industrial para Arana y Etxeberria;
    - pasillo para Goikoetxea.
  - Con solo dos voces base, la diferencia entre personajes del mismo género es limitada. No he forzado el procesado para disimularlo.
  - **Integradas como candidatas** (`Resources/Audioa/A11Piper`, 24 MB):
    - 11 locuciones: intro, llegada, radios de Agintaritza, Protocol Zero, alarma y mensaje final nuevo;
    - las **43 líneas de diálogo**.
  - **Opción:** «AHOTSAK (A/B)», **B (Piper) por defecto**; A = espeak y murmullo como antes. Los originales de A11 no se han tocado.
  - **Comprobado:**
    - cada nodo reproduce su línea, el audio cambia al avanzar y se corta al cerrar la conversación;
    - la radio de Agintaritza (M1, a los 16 s) espera a que termine la conversación y suena después;
    - la intro completa (48,5 s) con las 4 voces y sus subtítulos, sin cortes;
    - el profesor en su rama amistosa y en la hostil (voz → cierre → transformación, sin voz colgada).
  - **Corregido en Play:** la voz de una misión seguía sonando en la escena siguiente (el canal de voz persiste entre escenas). Ahora se corta en cada carga de escena completa.
  - **Coherencia de las locuciones:** la especificación de Protocol Zero dice «datuak bidali» (no «ezabatu»); la alarma dice «nukleoa ezin da itzali»; la intro dice «004», igual que su subtítulo.
- **Cierre tras M3:** no había ningún fallo de temporización. La cinemática (28 s) ya terminaba en la pantalla de victoria, que espera a que el jugador pulse HASIERARA.
  - **Añadido:**
    - radio final de Agintaritza con subtítulo, sin respuesta de HypJo;
    - texto de victoria coherente con la historia;
    - **epílogo según las decisiones** (profesor, M2, verdad).
  - **Comprobado:** HASIERARA → `00_Hasiera` con el cursor libre.
- **Regresión:** menú → PARTIDA BERRIA → intro → M1 → M2. Después, Arana con voz (la decisión se guarda), muerte y reaparición, PARTIDA GORDE, MENU NAGUSIRA (BAI) y JARRAITU (vuelve a M2 con la decisión). Por último M3 → cinemática → epílogo con Arana → menú. Katana: combo de 3 y envainar.
- **Errores de la herramienta QA (no del juego):**
  - la intro se saltó una vez por una pulsación ajena; la segunda vez se reprodujo completa;
  - una reaparición se quedó congelada porque la prueba mató al jugador con una conversación abierta, que detiene el tiempo del juego. En juego eso no puede ocurrir.
- **Memoria:** Unity entre 3,6 y 5,6 GB durante toda la fase y la swap estable (2,4 GB). Con `scripts/mem.sh`.

**Pendiente:**
- **Ion:** escuchar las muestras y el juego (AHOTSAK B), elegir la versión por defecto y ajustar personajes si hace falta (los perfiles están en `scripts/a1112_piper_ahotsak.py`; regenerar tarda segundos).
- **Aviso heredado** (no es de A11.12): `JokalariBisuala.LateUpdate` lee `Animator.bodyRotation` fuera de la pasada IK y genera cientos de avisos en la consola durante el combate con katana. Es inofensivo. Corregirlo exige tocar la compensación del cuerpo validada en A11.10, así que no lo he cambiado.
- La marcha A/B sigue en A por defecto, a la espera de vuestra revisión.

**Decisiones de Ion:** voces A o B por defecto; radio moderada o suave; cualquier ajuste de personaje.

## A12 — Combate, personajes, enemigos, efectos, aliados y jefe final (28–29/11/2026, terminado, sin commit)

**Hecho y comprobado en Play** (QA aislado; M1–M3 sin cambios: `76065a92…`, `33e7a956…`, `fe200771…`):

- **Escenas de prueba en magenta (03, 04, 05, 06).**
  - Causa: faltaban `Datuak/Jokalaria/Proba/M_Proba_*`. El commit `7dd6c271` borró `T_Proba_Laukiak` y los materiales tampoco estaban en disco, así que las referencias quedaban en `null`. No era un problema de URP ni de Vulkan.
  - Corregido con la herramienta `ProbaMaterialTresna` (`ECLIPSE/QA/Proba-materialak`), idempotente; solo guarda las 4 escenas de prueba.
  - M1–M3 y el resto de escenas, comprobados: limpios.
  - **Ion:** hacer commit de `Datuak/Jokalaria/Proba/`.
- **«HIL ZARA» con 100 de vida.** Se juntaban tres cosas: los enemigos mataban al jugador en el punto de aparición, el mensaje se desvanecía despacio y no había animación de muerte. Ahora:
  - el mensaje se oculta al instante;
  - hay 2 s de protección al reaparecer;
  - existe el estado `Hilda` (UAL1 `Death01`), con las capas superiores apagadas;
  - no se puede mover estando muerto.
- **Cámara:** tercera persona en `Start` (partida nueva, continuar, intro, cambio de misión) y al reaparecer; V sigue alternando.
- **A12.1, katana: bloqueo, parada y contraataque** (`KatanaDefentsaLogika`, 10 tests):
  - **Bloqueo:** botón derecho o LT, arco frontal de 140°, pasa el 25 % del daño.
  - **Guardia:** estabilidad 100 (coste = daño × 2,2). Al agotarse se rompe: 1,2 s sin bloquear y hay que volver a pulsar.
  - **Parada:** pulsar ≤ 0,20 s antes del impacto (medido: de 0,05 a 0,20 s → parada; desde 0,25 s → bloqueo). El enemigo queda aturdido 1,1 s y hay 0,8 s para contraatacar (75 de daño).
  - **Animaciones y sonido:** UAL2 `Sword_Block`, `Idle_Shield_Break` y `Sword_Heavy_Combo`. 9 sonidos CC0 reales (metálico u orgánico, parada, guardia rota y contraataque).
  - **Efectos y HUD:** chispas, destello cian, barra de guardia en el HUD.
  - **Con armas de fuego**, el botón derecho y LT siguen apuntando.
- **EditMode:** 169 superados, 0 fallos, 2 inconclusos (solo batch).

- **A12.2, científicos humanos** (Microsoft Rocketbox, **MIT**):
  - **9 avatares elegidos por coherencia.** Olano, Zabala, Lasa, Iruzkieta y Arana (Arana con chaleco grafito), más 4 genéricos: técnicos de biolaboratorio y técnicos de la instalación, con uniforme antracita y la etiqueta «ECLIPSE · TEKNIKARIA».
  - **Integración:** herramienta `RocketboxTresna` y cambio en runtime con `NpcItxura`, conservando el Animator, la lógica y los diálogos.
  - **Comprobado en M1:** los personajes nombrados llevan su modelo y el profesor dialoga y se transforma.
  - **Texturas por importancia:** 52 MB en total.

- **A12.3–A12.6, familias y distribución** (detalle en `A12_AURRERAPENA.md`, bloque 4):
  - Infectado (antiguo científico, Rocketbox infectado), infectado rápido (antigua técnica) y soldado corrompido (modelo de los aliados corrompido a ciegas). El Creep se mantiene.
  - El profesor se transforma en su propia versión infectada.
  - Golpes con sangre o chispas según el blindaje; máximo 8 cadáveres.
  - **M1:** 2 infectados. **M2:** variedad (infectado, rápido, corrompido). **M3:** Creeps, rápido y corrompido.
  - Defensa con katana probada contra cada familia.
- **A12.8, aliados:** escolta de 2 soldados en M2 y en M3.
  - Siguen al jugador, combaten con daño limitado (el golpe final es del jugador), tienen 260 de vida y dicen 13 frases Piper con subtítulos.
  - En M3 se plantan en la entrada de la zona final.
  - Comprobado recorriendo M3 a pie: si uno muere, la misión sigue.
- **A12.9, jefe «ESPERIMENTUA 004»** (`Esperimentua004`, `NagusiLogika` con 6 tests, `NagusiBorroka`). Es el cuerpo deformado de un técnico (Rocketbox, MIT) de unos 3–3,8 m, con un núcleo-corazón que late al ritmo robado a los alumnos de 2AG3 y susurros de sus voces.
  - **Ataques telegrafiados:**
    - zarpazo (se bloquea o se para);
    - golpe pesado (los implantes se ponen en rojo 1,1 s; no se bloquea);
    - carga desde la fase 2 (no se bloquea; si choca con una pared, cae);
    - salto desde la fase 3 (anillo rojo 1,6 s; no se bloquea).
  - **Puntos débiles:** dos nodos en la espalda y el núcleo, que solo es débil cuando el jefe cae al suelo.
  - **Las tres armas cuentan:**
    - la katana para y castiga;
    - la EMP sobrecarga y lo derriba en unos 3 tiros;
    - el fusil hace ~50 DPS, pero su munición no basta para ganar solo.
  - **Fases** por vida (66 % y 33 %), con 2 infectados extra en la fase 2. 2200 de vida. Barra propia en el HUD.
  - **En M3:** aparece cuando el jugador entra en la zona final y los guardias caen (o a los 45 s). La puerta de salida sigue cerrada mientras viva. Al morir el jugador reaparece en la entrada y el jefe recupera un 20 %.
  - **Al vencerlo:** se pone la bandera `esperimentua004_garaituta` (se guarda con la partida), se abre la puerta, se llega a la huida y siguen la cinemática y el epílogo de siempre.
- **A12.10, correcciones de la regresión:**
  - `MunstroJarrera` no encontraba los huesos cuando se añadía en runtime: la postura de A12.4 no se aplicaba a familias ni al jefe. Ahora sí, con la cabeza compensada y comprobado en capturas.
  - El jefe se quedaba rugiendo si el jugador moría durante el rugido.
- **Comprobaciones finales:** consola con 0 errores; hashes de M1–M3 iguales (`76065a92…`, `33e7a956…`, `fe200771…`); partida real intacta (`0a14ed4f…`).

**Pendiente de Ion** (ruta en `docs/qa/A12_berrikuspena.md`):
- Revisión visual y sonora del jefe y del soldado corrompido (Asset Store: no lo he capturado).
- Escuchar los sonidos de A12 (los elegí por medición, no por escucha).
- Probar el botón derecho real del ratón (el ratón virtual no llega con el Editor sin foco; LT está comprobado).
- Jugar el combate final con mando o con teclado y ratón: el equilibrio está medido con un bot y puede necesitar ajuste fino.
- Commit (tuyo): código, recursos, `Datuak/Jokalaria/Proba/`. Las fuentes TMP las modificó Unity.

**Decisiones:**
- El jefe se hace con recursos propios (Rocketbox, UAL y primitivas), no con Mixamo: Mixamo no tenía sesión. El Mutant de Mixamo queda como mejora opcional.
- Sin builds, exportaciones ni horneados; la puerta y el jefe se crean en runtime (escenas de misión sin tocar).
