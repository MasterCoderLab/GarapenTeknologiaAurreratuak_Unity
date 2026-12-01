# ECLIPSE — Recursos de terceros, licencias y atribuciones

**Uso:** ECLIPSE es un proyecto académico, solo para uso local y para presentarlo al profesor (DAM, Tolosaldea LHII). No se comercializa ni se redistribuyen los archivos originales de terceros: están en `Assets/ThirdParty/`, que Git ignora.
**Comprobado el:** 14/11/2026. Solo se registra lo verificado en esta fecha.

## 1. Protagonista: "Sci-Fi Cyborg Character" (HypJo)

| Campo | Valor |
|---|---|
| Obra | "Sci-Fi Cyborg Character" |
| Autor | HypJo — https://sketchfab.com/HypJo |
| Origen | https://sketchfab.com/3d-models/sci-fi-cyborg-character-91f2c3da0a0648b7b371b4d9ff584e9f |
| Licencia | **CC BY 4.0** — https://creativecommons.org/licenses/by/4.0/ ("Author must be credited. Commercial use is allowed.") |
| Comprobación | `license.txt` incluido en la descarga de Sketchfab (copia: `Assets/ThirdParty/HypJo_Cyborg/LICENSE_HypJo_CC-BY-4.0.txt`) |
| Procedencia | El archivo fuente se llama `Meshy_AI_Remeshed_Cyborg_10k_…`: es un modelo **generado con IA (Meshy)** subido por la cuenta HypJo. Riesgo documentado en `Assets/ThirdParty/HypJo_Cyborg/LICENCIA_Y_PROCEDENCIA.md`; aceptable para uso académico |

**Modificaciones nuestras (ECLIPSE v2):**
- escala normalizada a 1,82 m;
- texturas y colores retocados (armadura grafito, neón cian, visor ahumado, bajotraje de tela);
- braga de cuello nueva;
- rig de Mixamo;
- materiales URP.

**Atribución obligatoria** (créditos del juego y memoria):

> This work is based on "Sci-Fi Cyborg Character" (https://sketchfab.com/3d-models/sci-fi-cyborg-character-91f2c3da0a0648b7b371b4d9ff584e9f) by HypJo (https://sketchfab.com/HypJo), licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Modified for ECLIPSE: materials, colours, scale, neck gaiter and Mixamo rig.

## 2. Rig del protagonista: Adobe Mixamo

- **Qué es:** autorrig del modelo anterior hecho por Ion en Mixamo (13/11/2026), esqueleto "Standard (65)". El FBX resultante tiene **33 huesos**.
- **Archivo:** `Assets/ThirdParty/HypJo_Cyborg/Cyborg_ECLIPSE_v2_RigMixamo65_Tpose.fbx`, SHA-256 `db522e5710b17f8c876dda173eb98208e69acf90d2858ed741e4a7ccbb8d45ea`.
- **Términos:** los del servicio Mixamo de Adobe (cuenta de Ion). No se redistribuye el FBX en el repositorio.

## 3. Animaciones: Universal Animation Library [Standard] (Quaternius)

| Campo | Valor |
|---|---|
| Autor | Quaternius — https://quaternius.com |
| Licencia | **CC0 1.0 Universal** (dominio público) — https://creativecommons.org/publicdomain/zero/1.0/ |
| Comprobación | `License.txt` y `README.txt` del paquete (copia: `Assets/ThirdParty/Quaternius_UAL/`) |
| Archivo | `Assets/ThirdParty/Quaternius_UAL/UAL1_Standard.fbx` (sin root motion), SHA-256 `21b32d912da3cb93426d974fb945e86f5b2e86970acd2ce89905e0fbf9f1dcc2` |
| Clips usados (A2) | `Idle_Loop`, `Walk_Loop`, `Jog_Fwd_Loop`, `Sprint_Loop`, `Crouch_Idle_Loop`, `Crouch_Fwd_Loop`, `Jump_Loop` |

CC0 no obliga a atribuir. Se cita igualmente: "Animations: Universal Animation Library by Quaternius (CC0)".

**A3 (14/11/2026):**
- El **maniquí incluido en `UAL1_Standard.fbx`** (mismo paquete, CC0) es el **enemigo provisional** de las pruebas de combate (`Assets/Resources/Borroka/PF_Etsaia_Proba.prefab`).
  - Usa material propio y clips `Idle_Loop`, `Walk_Loop`, `Jog_Fwd_Loop`, `Punch_Cross`, `Hit_Chest` y `Death01`.
  - Se sustituirá por una criatura definitiva.
- El protagonista usa además `Pistol_Idle_Loop`, `Pistol_Aim_Down`, `Pistol_Aim_Neutral`, `Pistol_Aim_Up`, `Pistol_Shoot`, `Pistol_Reload` y `Hit_Chest`.

**A11.10 (28/11/2026): Universal Animation Library 2 [Standard] (Quaternius, CC0 1.0)**
- **Fuente:** https://quaternius.itch.io/universal-animation-library-2. Versión gratuita, descargada con «No thanks, just take me to the downloads», sin pago. Versión 2.2.
- **Archivo:** `Assets/_Eclipse/Datuak/Animazioa/UAL2/UAL2_Standard.fbx`, sin root motion; SHA-256 `d26d0e9f4a202d473194c056045143095a605a53ba1d823ef24055be4b86851d`.
  - Lleva al lado su `License.txt` y el original está en `~/ECLIPSE_babeskopia/a11_20261127/candidatos/animazioa/`.
  - Está en `_Eclipse` (y no en `ThirdParty`) porque es CC0 y se puede publicar. Pesa **24,8 MB**: Ion decide si se sube a Git o se ignora.
- **Importación** (`JokalariBisualTresna`): Humanoid, igual que UAL1. En los clips `Sword_*` la rotación raíz no va horneada en la pose, para que el cuerpo mire siempre al objetivo.
- **Clips usados (katana):** `Sword_Regular_B` (ligero 1), `Sword_Regular_A` (ligero 2) y `Sword_Dash` (ligero 3).

## 3 bis. Recursos propios de ECLIPSE (A3)

- **Pistola EMP** (`Assets/_Eclipse/Datuak/Borroka/SM_EmpPistola.asset`): malla generada por `BorrokaTresna` a partir de primitivas de Unity. Diseño propio, sin referencias a armas de otros juegos.
- **Efectos de sonido** (`Assets/_Eclipse/Audioa/Borroka/SFX_*.wav`): sintetizados con SoX (ondas y ruido) y normalizados con FFmpeg + SoX. Son propios y no tienen licencia de terceros.
- **Efectos visuales** (rayo, chispas, sangre): partículas y `LineRenderer` de Unity con la textura de partícula incluida en el editor.

## 3 ter. Pistola EMP v2 (A5; desde A6 es la pistola del juego, la anterior queda como respaldo)

| Campo | Valor |
|---|---|
| Obra | "Sci-Fi Pistol" |
| Autor | Milin Andrei — https://sketchfab.com/milinam2002 |
| Origen | https://sketchfab.com/3d-models/sci-fi-pistol-fab28aeb14894752b49149ef00926aff |
| Licencia | **CC BY 4.0** — https://creativecommons.org/licenses/by/4.0/ ("Author must be credited. Commercial use is allowed.") |
| Comprobación | `license.txt` del glTF descargado (copia: `Assets/_Eclipse/Datuak/Borroka/EmpPistola_v2/LICENSE_SciFiPistol_MilinAndrei_CC-BY-4.0.txt`). Archivo original archivado por Ion en `Baliabideak/AssetsExternos/ECLIPSE/Armas/sci-fi_pistol.zip` |
| Archivos en el proyecto | `Assets/_Eclipse/Datuak/Borroka/EmpPistola_v2/` (FBX, texturas, materiales y `PF_EmpPistola_v2.prefab`) |

**Modificaciones nuestras (17–20/11/2026, laboratorio `~/ECLIPSE_babeskopia/a2_blender`):**
- piezas de exposición eliminadas (cargador suelto, cartuchos);
- cargador montado como pieza aparte (para la recarga);
- origen en el agarre y cañón en +Z;
- texturas recoloreadas a la paleta de HypJo: grafito, acero oscuro y emisivo cian;
- texturas URP `MetallicSmoothness` y `Occlusion` a partir del ORM de glTF.

Scripts: `a5_pistola_testurak.py`, `a5_pistola_emp.py`.

**Atribución obligatoria:**

> This work is based on "Sci-Fi Pistol" (https://sketchfab.com/3d-models/sci-fi-pistol-fab28aeb14894752b49149ef00926aff) by Milin Andrei (https://sketchfab.com/milinam2002), licensed under CC BY 4.0 (http://creativecommons.org/licenses/by/4.0/). Modified for ECLIPSE: parts removed, colours and materials, scale and pivot.

## 3 quater. Monstruo v1 `PF_Munstroa` (A6, 20/11/2026)

- **Base:** maniquí de Quaternius "Universal Animation Library" (**CC0**; ver sección del UAL). Se usa una **copia derivada de su malla** (`Assets/_Eclipse/Datuak/Munstroa/SM_Munstro_Gorputza.asset`) con UV nuevas, generada por `MunstroTresna`. El FBX original no se modifica.
- **Propio (ECLIPSE):** garras y púas (malla procedural `SM_Munstro_Atzaparra`), ojos y pústulas, texturas procedurales de piel `T_Munstro_Larrua*.png`, materiales `M_Munstro_*`, `AC_Munstroa` y los sonidos `Assets/_Eclipse/Audioa/Borroka/SFX_Munstro_*.wav`, sintetizados con SoX (sin muestras de terceros).
- Animaciones: clips de UAL (CC0).

## 3 quinquies. Fusil de los soldados (A6, 20/11/2026)

| Campo | Valor |
|---|---|
| Obra | "Sci-Fi AK Rifle gameready (Free)" |
| Autor | Egor Likhachev — https://sketchfab.com/lihachevegor |
| Origen | https://sketchfab.com/3d-models/sci-fi-ak-rifle-gameready-free-2d0d3410970d49c6865d00be15048f72 |
| Licencia | **CC BY 4.0** — https://creativecommons.org/licenses/by/4.0/ |
| Comprobación | `license.txt` del glTF (copia: `Assets/_Eclipse/Datuak/Npc/Fusila/LICENSE_SciFiAK_EgorLikhachev_CC-BY-4.0.txt`); original archivado en `Baliabideak/AssetsExternos/ECLIPSE/Armas/`, copia de trabajo en `a2_blender/assets_candidatos/a4_candidatos/armas/` (SHA-256 en `temporales/a6_fusila_jatorria_SHA256.txt`) |
| Archivos en el proyecto | `Assets/_Eclipse/Datuak/Npc/Fusila/` (FBX, texturas, material) |
| A9: segunda arma de HypJo | El mismo FBX y material, en `Assets/Resources/Borroka/PF_Fusila_Jokalaria.prefab` (`FusilaTresna`) y en el icono `Assets/Resources/Hud/T_Ikonoa_Fusila.png` (render propio del modelo, `ArmaIkonoTresna`). Misma licencia y atribución. |

**Modificaciones nuestras** (script `a2_blender/scripts/a6_fusila.py`):
- escala ×0,25 (el original estaba a ×4);
- origen en la empuñadura y cañón en +Z;
- marcas para la boca de fuego y la mano izquierda;
- textura base oscurecida y desaturada (acabado militar);
- `MetallicSmoothness` para URP a partir del ORM.

**Atribución obligatoria:**

> This work is based on "Sci-Fi AK Rifle gameready (Free)" (https://sketchfab.com/3d-models/sci-fi-ak-rifle-gameready-free-2d0d3410970d49c6865d00be15048f72) by Egor Likhachev (https://sketchfab.com/lihachevegor), licensed under CC BY 4.0 (http://creativecommons.org/licenses/by/4.0/). Modified for ECLIPSE: scale, pivot, colours and materials.

## 3 sexies. Paquetes de la Unity Asset Store integrados en A7 (20/11/2026)

**Licencia:** Unity Asset Store EULA, «Standard Unity Asset Store EULA». Se permite usarlos dentro del juego compilado, pero **no redistribuir los archivos fuente**.
- Están en `Assets/ThirdParty/`, que está en `.gitignore`, así que **no se publican en el repositorio**.
- Los originales están archivados por Ion en `Baliabideak/AssetsExternos/UnityAssetStore/` (SHA-256 en `~/ECLIPSE_babeskopia/a7_amaiera_20261120/SHA256.txt`).

**Integración a ciegas** (decisión B de Ion, por la cláusula de IA del EULA): Claude solo usa metadatos técnicos (rutas, huesos, clips, referencias de textura). La revisión visual la hace Ion.

| Paquete | Carpeta | Uso en ECLIPSE |
|---|---|---|
| Creep Horror Creature | `Assets/ThirdParty/Creep Horror Creature/` | Monstruo principal y sus variantes (`PF_Munstroa_Creep*`), en M1, M2 y M3 |
| Sci Fi Space Soldier (PolygonR) | `Assets/ThirdParty/SciFi_Space_Soldier/` | Soldados (`PF_Npc_Soldadua`): modelo, animaciones de fusil y fusil |
| Free Blood VFX - URP (Vefects) | `Assets/ThirdParty/Vefects/` | Salpicaduras de sangre en impactos y charcos al morir (`OdolEfektuak`) |

**Adaptaciones** (con herramientas de Unity; los archivos originales se mantienen, solo cambian ajustes de importación):
- Creep: clips de reposo y marcha en bucle, nodo raíz «Creep», normal maps DirectX → OpenGL.
- Creep y soldado: materiales URP propios en `Assets/_Eclipse/Datuak/` que apuntan a las texturas del paquete.

**Clon limpio:** sin estos paquetes, los prefabs `PF_Munstroa_Creep*` y el soldado quedan sin modelo. `MisioEdukiTresna` vuelve entonces a los monstruos propios (CC0), y `NpcTresna` vuelve al soldado maniquí.

## 3 septies. Recursos propios de A11 (27–28/11/2026): sin terceros

| Recurso | Origen | Licencia |
|---|---|---|
| Katana y vaina (`Datuak/Borroka/Katana/`) | Generados por código en Blender (`a11_katana.py`) | Propia (ECLIPSE) |
| Aula 2AG3, profesor, terminal de pared (`Prefabak/A11/`) | Piezas propias; el profesor usa el maniquí UAL (CC0, sección 3) | Propia + CC0 |
| Audio A11 v1 (`Resources/Audioa/A11/`) | SoX y espeak-ng (voz `eu`), `a11_audioa.sh` y `a11_ahotsak_narratiba.sh` | Propia (ECLIPSE) |
| Audio A11 v2 (`Resources/Audioa/A11v2/`, 120 WAV) | Síntesis con numpy (modal, ruido filtrado, convolución), `a11_audioa_v2.py`; no usa muestras externas | Propia (ECLIPSE) |
| Capa y capucha (retiradas, `Prefabak/A11/Baztertuak/`) | Generadas en Blender (`a11_kapa.py`) | Propia (ECLIPSE) |

Los scripts generadores están en el área de trabajo de Ion (`~/ECLIPSE_babeskopia/a11_20261127/scripts/`), con los SHA256 de cada salida.

## 3 octies. Audio A11 v3 (28/11/2026): grabaciones reales CC0

`Assets/Resources/Audioa/A11v3/` (145 clips) se genera con `a11_audioa_v3.py`. El procesado es ligero: recorte, fundidos, filtros, cambio de velocidad, capas e igualación de sonoridad con v2.

- **Licencia de las fuentes:** todas son **CC0 1.0** (dominio público). No exigen atribución, pero se acreditan aquí.
- **Originales:** intactos, con su URL, SHA-256 y ficha `ITURRIA.md`, en `~/ECLIPSE_babeskopia/a11_20261127/candidatos/` (índice: `AURKIBIDEA.md`).
- **Capas propias:** algunos clips v3 llevan además síntesis propia de v2 (EMP y ambientes).

| Fuente (autor) | URL | Uso en v3 |
|---|---|---|
| Impact Sounds (Kenney) | https://kenney.nl/assets/impact-sounds | Capas de superficie en los pasos, impactos, carne y metal |
| Sci-fi Sounds (Kenney) | https://kenney.nl/assets/sci-fi-sounds | EMP, recarga, ambientes de máquinas, barrera de energía |
| RPG Audio (Kenney) | https://kenney.nl/assets/rpg-audio | Pasos de científico, tajo, clics y mecanismos, cambio de arma |
| Interface Sounds (Kenney) | https://kenney.nl/assets/interface-sounds | Interfaz, terminal, objetivo completado |
| Metal footsteps on concrete (Thimras) | https://opengameart.org/content/metal-footsteps-on-concrete | Base de los pasos de HypJo |
| Footsteps Leather, Cloth, Armor (HaelDB; doble licencia, se usa CC0) | https://opengameart.org/content/footsteps-leather-cloth-armor | Capas de armadura y tela |
| Fantasy Weapons and Apparel SFX Library (Vehicle / Jan Schupke) | https://opengameart.org/content/fantasy-weapons-and-apparel-sfx-library | Desenvainar y envainar, choques de metal, botas de soldado, aterrizajes |
| Swishes Sound Pack (artisticdude) | https://opengameart.org/content/swishes-sound-pack | Silbidos de la katana |
| The Free Firearm Sound Library (Ben Jaszczak et al.) | https://opengameart.org/content/the-free-firearm-sound-library | Disparo del fusil (AR-15) y cuerpo del EMP (Walther PPQ) |
| 80 CC0 creature SFX (rubberduck) | https://opengameart.org/content/80-cc0-creature-sfx | Voz del monstruo (tono bajado) |
| Sci-fi ambience SFX (Fun Gi Development) | https://opengameart.org/content/sci-fi-ambience-sfx | Ambientes de laboratorio, servidores, control y pasillo |
| Dark Ambient Drone, Fight or Flee (Tsorthan Grove) | https://opengameart.org/content/dark-ambient-drone, https://opengameart.org/content/fight-or-flee | Música del reactor y de combate; capa del ambiente del reactor |
| Factory, Searching (yd) | https://opengameart.org/content/factory-ambiance, https://opengameart.org/content/searching | Música de exploración y de huida |
| Bleak Terminal (Ruskerdax) | https://opengameart.org/content/bleak-terminal | Música de tensión |
| Dark Intro (Nikke) | https://opengameart.org/content/dark-intro | Música del menú |

**Descargados y auditados, sin usar todavía:**
- StarNinjas, sword y sword clash (CC0): descartados porque el original está saturado.
- Pistas candidatas: Post Apocalyptic Wastelands (SubspaceAudio), Cold Silence (Eponasoft), Deep Humidity y Scifi City (TinyWorlds), Menacing Otherworld (Ruskerdax), Dark Ambiences (Ogrebane). Todas CC0.

## 3 nonies. Atrezzo y tipografías de A11.11 (28/11/2026)

**Modelos Poly Haven** (`Assets/_Eclipse/Datuak/A11/Atrezzoa/PolyHaven/`, 19 modelos; FBX decimados en Blender a partir del glTF 1k original). Licencia **CC0 1.0** (https://polyhaven.com/license): atribución no obligatoria; se acredita igualmente. Originales, SHA-256 y MD5 de la API en `~/ECLIPSE_babeskopia/a11_20261127/candidatos/3d/polyhaven_a11/` (`ITURRIA.md`).

| Modelo | Autoría |
|---|---|
| `metal_office_desk`, `mounted_fluorescent_lights`, `office_notepads` | Ulan Cabanilla |
| `SchoolChair_01` | Ethan Place |
| `steel_frame_shelves_01`, `modular_airduct_rectangular_01` | James Ray Cock |
| `metal_toolbox`, `stationery_supplies` | Mateusz Sadek |
| `modular_electric_cables` | Kuutti Siitonen |
| `modular_industrial_pipes_01` | Jorge Camacho |
| `power_box_01` | Rico Cilliers, Yann Kervran |
| `security_camera_01` | Alexander Otterbeck, Yann Kervran |
| `circuit_board` | Benny Weimer |
| `retro_multimeter` | elli moeller |
| `vintage_spacecraft_instrument` | Michał Wiśniewski |
| `clipboard` | ProgrammerOnCoffee |
| `binder_notebook` | DaDrood |
| `pliers` | PierreB3D |
| `flathead_screwdriver` | Dylan Detwiller |

Descargados y no usados: `fire_alarm` (Slinc) y `korean_fire_extinguisher_01` (UM JOORIN), ambos CC0.

**Modelos propios** (`Datuak/A11/Atrezzoa/Propioak/IM_*.fbx`, 11): generados por código en Blender (`a11_ikasgela_modeloak.py`). Licencia propia (ECLIPSE).

**Tipografías** (`Assets/_Eclipse/Datuak/Letrak/`, con su licencia al lado; assets TMP en `Assets/Resources/Letrak/`):

| Fuente | Autoría | Licencia |
|---|---|---|
| Montserrat SemiBold/Bold | The Montserrat Project Authors | SIL Open Font License 1.1 (`Montserrat-OFL.txt`) |
| Source Code Pro Regular/Semibold | Adobe | SIL Open Font License 1.1 (`SourceCodePro-LICENSE.md`) |
| DejaVu Sans (respaldo de glifos) | DejaVu fonts team, basada en Bitstream Vera | Licencia Bitstream Vera / dominio público (`DejaVuSans-LICENSE.txt`) |

**TextMesh Pro Essentials** (`Assets/TextMesh Pro/`): recursos de Unity importados desde el paquete `com.unity.ugui` (Unity Companion License); incluye LiberationSans (SIL OFL 1.1).

## 3 decies. Voces en euskera de A11.12 (28/11/2026)

`Assets/Resources/Audioa/A11Piper/` (11 locuciones narrativas + 43 líneas de diálogo, WAV 24 kHz) generadas con **Piper** a partir de las voces **Maider** y **Antton**:

| Recurso | Autoría | Licencia |
|---|---|---|
| Voces Maider y Antton (`HiTZ/TTS-eu_maider`, `HiTZ/TTS-eu_antton`; versión Piper `itzune/maider-tts`, `itzune/antton-tts`) | HiTZ Basque Center for Language Technology – Aholab (UPV/EHU), proyecto ILENIA | Voz: **CC BY 4.0** (atribución obligatoria); modelo: Apache-2.0 |
| Motor Piper (`piper-tts` 1.8.0) y onnxruntime | Open Home Foundation / Microsoft | GPL-3.0 / MIT. Solo herramienta local de generación: **no se distribuye** con el juego |

Atribución: «Ahotsak: Maider eta Antton, HiTZ Zentroa – Aholab (UPV/EHU), CC BY 4.0». Procedencia, commits y hashes en `~/ECLIPSE_babeskopia/a11_20261127/candidatos/tts/ITURRIA.md`. No se ha clonado ninguna voz: cada personaje usa una de las dos voces con su velocidad, tono y entorno.

## 3 undecies. Personajes humanos y sonidos de A12 (29/11/2026)

**Microsoft Rocketbox Avatar Library** (científicos, técnicos, profesor e ingeniera):
- **Origen:** https://github.com/microsoft/Microsoft-Rocketbox. Licencia **MIT**: Copyright (c) Microsoft Corporation. Se puede usar, modificar y redistribuir conservando el aviso de copyright y de permiso del `LICENSE.md` original.
- **Avatares usados:**
  - `Medical_Female_01/02/03`, `Medical_Male_01/02/03/04/05`, `Construction_Female_01`; desde A12.11 también `Business_Female_02` y `Construction_Male_01`;
  - en `Assets/_Eclipse/Datuak/Pertsonaiak/Rocketbox/` (FBX original y texturas convertidas o reducidas);
  - prefabs en `Assets/Resources/Pertsonaiak/`.
- **Modificaciones propias:**
  - texturas a JPG/PNG redimensionadas;
  - uniformes recoloreados (`Medical_Female_03`, `Medical_Male_02`, `Construction_Female_01`);
  - etiqueta «PARAMEDIC» sustituida por «ECLIPSE · TEKNIKARIA» (A12.2) y, en A12.11, por «ECLIPSE · MANTENTZEA».
  - **A12.11:**
    - vestuario por puesto, recoloreado desde los TGA originales: abrigo del profesor (`Medical_Male_03`), ropa técnica grafito de ingeniería (`Construction_Female_01`, `Business_Female_02`), uniforme industrial de mantenimiento (`Medical_Female_03`, `Medical_Male_02`, `Construction_Male_01`);
    - visera de malla de `Construction_Male_01` convertida en visera transparente ahumada;
    - verde del normal map `m154_head_normal` invertido al importar;
    - mallas derivadas `*_Malla_ECL_A12_11.asset` (orden de submallas, normales del pelo y doble cara de gafas y visera);
    - estetoscopio del profesor oculto.
- **Artículo de referencia:** Gonzalez-Franco et al., *The Rocketbox library and the utility of freely available rigged avatars*, Frontiers in Virtual Reality (2020), DOI 10.3389/frvir.2020.561558.
- Personajes ficticios genéricos; no reproducen a personas reales.

**Sonidos de defensa de la katana** (`Assets/Resources/Audioa/A12/Katana/`):
- Procesados con `a12_audioa_defentsa.py` a partir de grabaciones CC0 ya registradas en §3 octies:
  - *Vehicle weapons & apparel* (sword-knife-clash);
  - StarNinjas *Sword clash*;
  - Kenney *Impact Sounds*;
  - artisticdude *Swishes*.

**Sonidos de enemigos, aliados y jefe** (`Assets/Resources/Audioa/A12/{Infektatua,Azkarra,Ustela,Soldaduak,Nagusia}/`):
- **Criaturas** (infectado, infectado rápido, soldado corrompido y jefe «Esperimentua 004»): procesados (tono, filtros, capas, longitud y sonoridad) a partir de *80 CC0 creature SFX* (rubberduck, OpenGameArt, **CC0**, ya en §3) y, en el jefe, Kenney *Impact Sounds* (**CC0**). Scripts: `a12_audioa_infektatuak.py`, `a12_audioa_ustela.py` y `a12_audioa_nagusia.py`. El latido del jefe es sintetizado (propio).
- **Voces de los soldados aliados** (13 frases) y **susurros del jefe** (4 frases invertidas y deformadas): Piper con la voz **Antton** / **Maider** (HiTZ Zentroa – Aholab, **CC BY 4.0**; atribución en §3 decies). Scripts: `a12_piper_soldaduak.py` y `a12_piper_xuxurlak.py`.
- Copias de trabajo y scripts: `~/ECLIPSE_babeskopia/a12_20261128/{audio,scripts}/`.

**Jefe «Esperimentua 004»** (A12.9): cuerpo Rocketbox `Medical_Male_02` (**MIT**, arriba) con texturas propias generadas (`a12_rb_esperimentua.py`: piel, venas y mapa de emisión), proporciones e implantes creados en runtime con primitivas propias; animaciones UAL1/UAL2 (Quaternius, **CC0**).

## 3 duodecies. Infectados avanzados y luces de personaje de A12.12 (29/11/2026): sin terceros nuevos

- **Infectados avanzados** (`Medical_Male_02`, `Medical_Male_04` y `Medical_Female_03`, variante `Aurreratua`): modificaciones propias de los avatares Rocketbox (**MIT**, §3 undecies; se conserva el aviso):
  - texturas generadas desde las originales (`a12_12_rb_aurreratua.py`): piel necrótica, ropa desgarrada con carne expuesta, sangre, biomasa, emisión, brillo y relieve;
  - mallas deformadas `*_Aurreratua_Malla_ECL_A12_12.asset` (bultos y adelgazamientos asimétricos);
  - datos de diseño en `Testurak_Aurreratua/deformazioa.json`.
- **Piezas biomecánicas y orgánicas** (`Assets/_Eclipse/Datuak/Pertsonaiak/Infektatuak/`): **propias**, modeladas por script en Blender 5.2 (`a12_12_piezak.py`: tumor, espolones óseos, implante de columna, puertos de cuello y pecho, garras). La textura de carne `T_Inp_Haragia_*` es procedural y propia (`a12_12_haragi_testura.py`).
- **Luces de personaje** (luz de conversación, rellenos y contornos por personaje, lámpara de los aliados): código propio; no añaden recursos.
- Scripts y copias de trabajo: `~/ECLIPSE_babeskopia/a12_20261128/a12_12/scripts/`.
- **Mixamo (Mutant), pendiente:** no se ha descargado nada. Cuando se integre, sus archivos irán fuera de Git: según la FAQ de Adobe, no se pueden redistribuir en bruto ni usar para entrenar modelos de IA.

## 3 terdecies. Mando DualSense y esclusas de A13 (29/11/2026): sin terceros nuevos

- **Iconos de control** (`Assets/Resources/Kontrolak/*.png`, 25: ✕ ○ □ △, L1–R3, sticks, cruceta, Options, Create, panel táctil, ratón y tecla): **propios**, dibujados por script con Pillow (`a13_glifoak.py`) con formas geométricas y DejaVu Sans Bold para las letras (licencia Bitstream Vera, ya en §3 nonies: permite incrustarla en imágenes). Son símbolos genéricos dibujados de nuevo, no los gráficos oficiales de Sony; los nombres «PS5» y «DualSense» solo identifican el mando compatible.
- **Esclusas industriales** (`Assets/Resources/Misioak/PF_Esklusa.prefab`, `Assets/_Eclipse/Datuak/Esklusa/`): **propias**. Mallas generadas por código (`EsklusaTresna`), texturas procedurales (`a13_esklusa_testurak.py`, numpy + Pillow) y materiales URP propios.
- **Sonidos de las esclusas** (`Assets/Resources/Audioa/A13/Esklusa/*.wav`: denegación, permiso, cerrojos, hidráulica, golpe, presión, ventilador, ciclo completado y alarma): **propios**, sintetizados con numpy (`a13_esklusa_soinuak.py`), sin muestras de terceros.
- Scripts y copias de trabajo: `~/ECLIPSE_babeskopia/a13_20261129/scripts/`.

## 3 quaterdecies. Ejercicios, XANI, colisiones y linterna de A14 (30/11/2026): sin terceros nuevos

- **XANI** (personaje ficticio, parodia; no imita a ninguna persona real ni su voz): avatar **Rocketbox `Medical_Male_02` (MIT, §3 undecies)** con texturas propias derivadas de la original (`Assets/_Eclipse/Datuak/Pertsonaiak/Xani/Testurak/`: bata blanquecina, rótulo «XANI · DATU ATZIPENA», manchas; versión infectada), hechas con numpy + Pillow (`a14_xani_testurak.py`). Prefabs `Assets/Resources/Pertsonaiak/PF_RB_Xani(_Infektatua)`. Se conserva el aviso MIT de Rocketbox.
- **Cuchillo, hacha y terminal de XANI** (`Assets/_Eclipse/Datuak/Xani/`, `Assets/Resources/Narratiba/Xani/`): mallas, materiales y prefabs **propios**, generados por código (`XaniTresna`).
- **Voces nuevas** (11 de Iruzkieta y 20 de XANI, más `Audioa/A14/Xani/Xani_Marmarra.wav`): **Piper** con las voces Maider y Antton (**CC BY 4.0**, misma atribución que §3 decies).
- **Cookie de la linterna** (`Assets/Resources/Argiak/T_KaskoArgia_Cookie.png`): **propia**, procedural y determinista (`KaskoArgiTresna`).
- **Colisiones complementarias** (`Assets/Resources/Talkak/TK_*.asset`): datos **propios** (cajas y cápsulas) calculados por `TalkaTresna` a partir de la geometría de las escenas; no copian ni redistribuyen mallas del kit. Los prefabs propios de A11 `PF_PH_Hodia_Luzea/Balbula` (mallas PolyHaven **CC0**, §3 nonies) solo ganan una `CapsuleCollider`.
- Scripts y copias de trabajo: `~/ECLIPSE_babeskopia/a14_20261130/scripts/`.

## 3 quindecies. Java, bases de datos y XML de A14.5 (30/11/2026): sin terceros nuevos

- **LANA** (profesora ficticia de Datu-baseak, parodia; no imita a ninguna persona real ni su voz): avatar **Rocketbox `Medical_Female_03` (MIT, §3 undecies)** con texturas propias derivadas de la original (`Assets/_Eclipse/Datuak/Pertsonaiak/Lana/Testurak/`: chaqueta petróleo, icono de base de datos, etiqueta «LANA · DATU-BASEAK», manchas; versión infectada con el patrón de daño de A12), hechas con numpy + Pillow (`a145_lana_testurak.py`). Prefabs `Assets/Resources/Pertsonaiak/PF_RB_Lana(_Infektatua)`. Se conserva el aviso MIT de Rocketbox.
- **XANI (§3 quaterdecies):** texturas regeneradas (v2) solo para girar 180° la etiqueta de la espalda, que salía boca abajo; mismo origen y misma licencia.
- **Terminales de los exámenes** (`Assets/_Eclipse/Datuak/Azterketak/PF_Azterketa_{Java,DB}.prefab`): reutilizan las mallas y materiales **propios** del terminal de XANI (`LanaTresna`).
- **Código, esquema y datos de los ejercicios** (Java, SQL, tablas de resultados): **propios** y ficticios (`NarratibaEdukia`).
- **Voces nuevas** (71 clips: examen de Java, LANA, terminal de BD; y 2 frases de XANI regeneradas): **Piper** con las voces Maider y Antton (**CC BY 4.0**, misma atribución que §3 decies).

## 3 sedecies. Fusil y enemigos de A14.6 (30/11/2026): sin terceros nuevos

- **Enemigos adicionales** (`Assets/Resources/Misioak/EG_*.asset`): datos **propios** (posiciones, grupos e intensidad) que reutilizan los prefabs ya registrados: infectados Rocketbox (MIT, §3 undecies y duodecies), Creep (Asset Store, §3 sexies) y soldado corrompido (modelo del soldado, Asset Store, §3 sexies; sonidos, §3 undecies). No se copia ni se redistribuye ninguna malla.
- **Recogida del fusil y cajas de recursos:** los componentes y modelos existentes de A8–A9, colocados por código (`FusilKokapena`, `MisioEtsaiGehigarriak`).

## 4. Escenario (registrado antes de A2; no revisado en esta fecha)

- `Sci Fi Modular Pack` (MagixBox) y `Sci-Fi Old rusty props PBR` (KMProd), de la Unity Asset Store, con los términos del **EULA de la Asset Store**. Están en `Assets/ThirdParty/` y no se publican.
- **Pendiente para Ion:** confirmar los términos de cada paquete en "My Assets" y su atribución en los créditos.
- La criatura `Creep` (A3) **no** se importa hasta validar su licencia.

## 5. Reconstruir desde un clon limpio

Git no contiene `Assets/ThirdParty/`.

**Para el protagonista, hay que copiar a mano** estos archivos (sus copias de trabajo están en `~/ECLIPSE_babeskopia/`, fuera del repositorio):

| Destino | Origen local |
|---|---|
| `Assets/ThirdParty/HypJo_Cyborg/Cyborg_ECLIPSE_v2_RigMixamo65_Tpose.fbx` | `~/ECLIPSE_babeskopia/a2_blender/assets_candidatos/hypjo_cyborg/trabajo/mixamo/` |
| `Assets/ThirdParty/HypJo_Cyborg/T_Cyborg_{BaseColor,Emission,MetallicSmoothness_URP}_2k.png` | `~/ECLIPSE_babeskopia/a2_blender/assets_candidatos/hypjo_cyborg/trabajo/eclipse/texturas_v2/` |
| `Assets/ThirdParty/Quaternius_UAL/UAL1_Standard.fbx`, `License.txt`, `README.txt` | Paquete "Universal Animation Library [Standard]" (`~/ECLIPSE_babeskopia/a2_ebaluazioa/ext_ual/`) |

**Después**, en Unity: `ECLIPSE/Jokalaria/Bisuala: aplikatu`, o en batch `BatchJokalariBisuala -eclipseAplikatu`.
- La herramienta comprueba los SHA-256 anteriores.
- Rehace la importación (Humanoid, Avatar sin dedos, clips sin root motion), los materiales, el Animator y el prefab `Assets/Resources/Jokalaria/PF_Jokalaria_HypJo.prefab`.

**Si faltan esos archivos,** el juego sigue funcionando con la cápsula anterior, y el log muestra `ECL_JOKALARIA_BISUALA_ERROR`.
