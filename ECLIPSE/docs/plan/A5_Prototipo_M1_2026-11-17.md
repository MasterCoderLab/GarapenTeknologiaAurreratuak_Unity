# A5 — Prototipo aislado del rediseño de M1 (17/11/2026)

Autor: Claude (agente). **Las misiones definitivas no se han tocado.** El prototipo es una escena nueva, generada con el mismo generador y el mismo kit que las misiones.

- **Escena:** `Assets/_Eclipse/Eszenak/Proba/08_M1_Prototipoa.unity` (+ su carpeta de iluminación).
- **Datos:** `Editor/Tresnak/EszenaEraikitzailea.MailaPrototipoak.cs` (`Mision01Prototipoa`).
- **Cómo regenerarla (Unity cerrado):** `BatchMailaEraiki -eclipseMaila 1p` → `BatchMailaProbatu` → `BatchMailaPrestatu` → `BatchMailaBake`.
- **Comparativa de planos (misma escala):** `docs/plan/irudiak/A5_M1_planoa_konparazioa.png`.

## Qué cambia respecto a M1 actual

| | M1 actual | Prototipo |
|---|---|---|
| Salas / pasillos / cruces 1×1 | 11 / 23 / 6 | 10 / 4 / 0 |
| Recorrido mínimo de misión | 216 m | 149 m |
| Laboratorio principal | 11,25 × 15 m, 7,5 m de alto | **30 × 22,5 m, 7,5 m de alto** |
| Laberinto de mantenimiento | Sí (288 m²) | No |
| Triángulos de la escena | 4,4 M | 1,2 M |

## Distribución

1. **`Esnatzea`** (bahía médica) → pasillo principal corto → **`Harrera`** (control de seguridad).
2. **Atrio `LabNagusia`**: se entra por un portal de 7,5 m de ancho y altura completa. En el centro, la **cámara de contención acristalada** con un panel roto (se puede entrar). **Entreplanta** a 3,6 m en L (sur y este) con escalera y barandillas.
3. **Adosadas al atrio, con cristaleras y aberturas de 3,2 m, sin pasillo:** `Biologia` y `Lab1` (sur), `Zerbitzariak` y `Kontrola` (norte), `Koarentena` (este).
4. **Ruta secundaria oscura:** `Esnatzea` → `Biltegia` → `Zerbitzariak`.
5. **Salida:** `Koarentena` → pasillo con puerta bloqueada → `Irteera`.

Los dos terminales de misión siguen en `Zerbitzariak` y `Kontrola`; el flujo de `LevelManager` es el mismo.

## Cambios en el generador (aditivos; las tres misiones no cambian)

- **`Irekidura`**: abertura transitable entre dos salas contiguas, de una celda de ancho (3,75 m; varias seguidas forman un portal). Se aplica sola a las dos salas, con dintel y jambas. Los props respetan el paso.
- **Tabique interior de cristal** (`HVb`/`HHb`): zócalo, vidrio y marco hasta 3 m.
- **Carpeta de escena configurable** y diccionario `Prototipoak` (`-eclipseMaila 1p`), separado de las misiones definitivas para que las herramientas de contenido y NavMesh no lo recojan.

## Comprobado (batch)

- Construcción: 1 376 piezas; segunda pasada sin cambios.
- `BatchMailaProbatu`: **0 fallos** (inundación, alcance de terminales, coleccionables y salida, techos, ruta por fases con el bloqueo).
- Iluminación v1: 45 luces horneadas, 3 lightmaps en 363 s. v2: 47 luces (bake: ver `docs/estado.md`).

## Iteración v2 (20/11/2026): estructura, contención y atmósfera

Revisada con una **maqueta de volúmenes** (ver abajo), que mostró tres carencias: mitad superior del atrio vacía, contención baja e iluminación plana. Cambios (solo en el prototipo):
- **Estructura de acero:** 3 vigas de 22,4 m bajo el techo del atrio (entre las filas de paneles) y 6 pilares de 7,5 m en los muros, entre cristaleras.
- **Contención:** vidrio de 5 m (antes 3 m), techo a 5,2 m y, en el centro, un **tanque de espécimen** de 3 m de base y 4 m de vidrio con núcleo y luz roja pulsante. El panel roto se mantiene.
- **Atmósfera:** luz general del atrio de 8 a 5,5; pozos de luz cian en los tanques laterales; niebla exponencial suave (0,018, azul oscuro) **solo en el prototipo**: las misiones no se tocan (el generador solo aplica niebla si el nivel la define).
- **Iluminación propia:** el prototipo usa `ECLIPSE_Prototipoak.lighting`; ya no modifica el ajuste de las misiones.

## Maqueta de volúmenes (revisable sin abrir assets de la Asset Store)

- `BatchMaketaEsportatu -eclipseMaila 1|2|3|1p -eclipseIrteera <json>` exporta solo datos propios: colisionadores generados, volúmenes de sala, cristales propios, luces y cámaras de misión. No exporta mallas del kit.
- `a2_blender/scripts/a5_maketa.py` construye y renderiza la maqueta en Blender (sin techos; barandillas translúcidas), con las mismas cámaras que las capturas `ion_*`.
- Comparativa: `docs/plan/irudiak/A5_M1_maketa_konparazioa.png`.

## Pendiente

- **Revisión visual de Ion** en Unity: las capturas (`Recordings/qa/<ejecución>/M1P_*.png`) contienen el kit de la Asset Store y no las he abierto.
- Atrezzo de laboratorio, NPC y contenido de misión en el prototipo (hoy solo arquitectura, tanques, pantallas y props básicos).
- Probarla jugando: `LevelManager` crea al jugador al dar a Play en la escena.
- Si se aprueba: trasladar el diseño a `Mision01_Laborategia` con respaldo, rebake, NavMesh, atrezzo, contenido y regresión completa.

## Evolución incremental de M1 (20/11/2026): `09_M1_Bilakaera`

Ion pide **mejorar el M1 actual, no sustituirlo**. El prototipo `08_M1` queda como referencia de ideas (atrio, contención, entreplanta). La evolución parte de los **datos reales de `Mision01()`** y solo aplica diferencias (`Mision01Bilakaera()` en `EszenaEraikitzailea.MailaPrototipoak.cs`, `-eclipseMaila 1b`, escena aislada en `Eszenak/Proba/`).

### Qué se conserva (funciona)
- Las 14 salas restantes (incluidos los cruces J4–J6) con su posición, nombre, props, terminales, coleccionables, enemigos y coberturas.
- Inicio (`Esnatzea` → pasillo → `Harrera`), arena `Borroka`, `Kontrola`, bloqueo de fase 2 (`J6`, ENERGIA) e `Irteera`.
- La ruta secundaria oscura (`Mantentzea` → `Biltegia` → `J5` → `Borroka`) y el ramal de `Biologia` con el callejón del coleccionable (`J4`).
- Flujo de `LevelManager`, fases y textos.

### Qué se mejora (era lo malo)
| Problema en M1 actual | Cambio |
|---|---|
| Rejilla de cruces J1–J3 y 9 tubos en el centro: lectura de laberinto | Se eliminan; **el laboratorio principal crece hasta un atrio** de 22,5 × 30 × 7,5 m que ocupa ese hueco y reparte a Harrera, Lab1, Mantentzea, J4, Zerbitzariak y Borroka |
| El objetivo (servidores) se ve por la cristalera pero hay que rodearlo por tubos | **Paso directo** atrio ↔ servidores entre dos cristaleras |
| Pasillo-serpiente de mantenimiento con callejones | Sala abierta con dos tabiques (coberturas, sin callejones) |
| Laboratorio principal sin punto focal ni alturas | Contención de vidrio de 5 m con tanque de espécimen y luz roja, **entreplanta en L** con escalera, vigas y pilares, gran pantalla |
| Iluminación plana | Luces de acento (contención, galería, entreplanta) y niebla suave por nivel |

Cifras: pasillos 23 → **18**, cruces 6 → **3**, salas 17 → 14 (los cruces cuentan como salas), `BatchMailaProbatu` **0 fallos**, segunda construcción **0 cambios**, `ECLIPSE_Mailak.lighting` sin tocar (hash).

Comparativa: `docs/plan/irudiak/A5_M1_bilakaera_konparazioa.png`.

### Estrategia por pasos (cada uno se prueba y se aprueba antes del siguiente)
1. **Núcleo** (hecho en la escena de prueba): atrio, paso a servidores y mantenimiento.
2. **Atrezzo y contenido del atrio:** terminales secundarios, NPC/cadáveres de `MisioEdukia`, decals si se aprueban, coleccionable en la entreplanta.
3. **Segundo tramo:** acortar `Biltegia` → `J5` → `Borroka` (9 celdas de tubo) y revisar el callejón de `J4`.
4. **Traslado a `Mision01_Laborategia`** con copia y hashes: aplicar las diferencias a `Mision01()`, reconstruir, rebake, NavMesh, contenido y regresión completa (robot, HUD, combate). Solo con aprobación de Ion.
5. Si funciona, el mismo método (diferencias sobre los datos actuales) para M2 y M3.
