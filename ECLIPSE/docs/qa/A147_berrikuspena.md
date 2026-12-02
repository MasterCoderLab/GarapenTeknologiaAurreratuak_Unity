# A14.7 · Fusil y mapa

**Fecha:** 02/12/2026. **Base:** `eclipse-a14.6` (`61ed8070`). Validación en Unity 6000.6.0f1 con Pipeline y sesiones QA aisladas. Revisión personal de A14.7 pendiente de Ion.

## Munición y continuidad

La reserva inicial del fusil pasa de 60 a 90. El modelo de guardado toma sus valores iniciales de `GameSession`. Las partidas con el arma adquirida recuperan los valores almacenados, incluidos los inferiores a 90. El cargador admite 30 y la reserva hasta 180.

El generador `MisioEtsaiakTresna` cambió de 15 a 30 la caja de la emboscada final de M2 (73,5; 65,0) y la de la puerta norte del reactor de M3 (75,6; 45,8). La vista previa detectó esos dos recursos y la posterior dio cero cambios. En el diff de los dos recursos solo varía `Kopurua`.

Durante la primera recogida física en M2 la reserva pasó de 90 a 150. Los contactos del jugador podían procesarse varias veces antes de que Unity destruyera la caja. Las cajas fijas de fusil agotan ahora su cantidad en el primer abono efectivo. Los enemigos siguen usando la llamada anterior para su botín.

| Comprobación en Play | Cargador / reserva |
|---|---|
| M2, adquisición del fusil | 30 / 90 |
| M2, una caja recogida por contacto | 30 / 120 |
| Guardar con munición de control, volver al menú y continuar M2 | 17 / 11 → 17 / 11 |
| Una muerte confirmada y reaparición en M2 | 17 / 11 → 17 / 11 |
| Transición asíncrona E-23 a M3 | 17 / 11 → 17 / 11 |
| M3, una caja recogida por contacto | 17 / 11 → 17 / 41 |

Método: posicionamiento diagnóstico con `Qa.Kokatu` junto a los objetos y recogida por el trigger del juego. Para distinguir una reposición indebida se fijaron 17/11 en memoria dentro de la partida QA. La muerte se provocó con la herramienta de A14.6. Se llamó al método de transición de la esclusa. Esta comprobación cubre la continuidad entre escenas, sin repetir los objetivos de misión.

## Geometría del mapa

`MapaPanela` centra y escala conjuntamente el mapa y su columna dentro del espacio disponible. El fondo conserva la cobertura completa. La referencia de diseño procede del Canvas existente. El HUD principal conserva sus anclajes y su escalado.

Mediciones de los rectángulos reales en Game View, en las escenas oficiales `Mision02_Energia` y `Mision03_Erreaktorea`. Coordenadas Y en píxeles desde el borde inferior. En las seis combinaciones quedaron dentro del fotograma la zona cartográfica, la columna lateral, la flecha y letra de norte, los ocho símbolos y textos de la leyenda y la ayuda «Itxi».

| Resolución | Mapa y columna, intervalo Y | Margen superior e inferior | Composición |
|---|---:|---:|---|
| 1920 × 779 | 21,6–757,4 | 21,6 px | Antes sobresalían 43,6 px por cada borde |
| 1920 × 1080 | 30–1050 | 30 px | Rectángulos originales de diseño |
| 1280 × 720 | 20–700 | 20 px | Rectángulos originales a escala 2/3 |

Se midieron coordenadas sin capturas. Se retiraron los tamaños temporales de Game View y se verificaron la selección y el encuadre originales. El Editor terminó en `00_Hasiera`, en Edit Mode y con la escena guardada.

## Regresión y evidencias

- Compilación correcta. Unity emitió avisos de API o directivas obsoletas (CS0618, UAC0009 y UAC0020).
- EditMode tras la corrección final: 248 superadas, 0 fallos, 2 inconclusas exclusivas de batch. El Editor permaneció abierto.
- Partida real verificada por SHA-256 y cero claves de preferencias del juego modificadas. El aviso `ECL_QA_AKTIBO` es el aviso intencionado de aislamiento.
- Respaldo local: `~/ECLIPSE_babeskopia/a147_20261202_0012/`, con copias originales y manifiestos SHA-256.
- Informes de aislamiento: `~/ECLIPSE_babeskopia/qa_saioak/`, sesiones `20261202_002358_a147_erregresioa`, `20261202_002405_a147_fusila_fluxua` y `20261202_002450_a147_mapa`. Las tres terminaron con `ECL_QA_OK`.
- Incidencia del Editor: durante la validación Unity escribió los atlas y tablas de glifos de Montserrat Bold/SemiBold y SourceCodePro Regular/Semibold en `Assets/Resources/Letrak/`. Son archivos protegidos ajenos al cambio funcional.

La lista global activa y el perfil Windows (que hereda esa lista) incluyen el menú, las tres misiones, la introducción `A11_Sarrera` y la cinemática final `07_AmaieraZinematika`. Los bancos `04_BorrokaProba` y `06_NpcProba` quedan fuera de esa lista. El generador Windows `JokoFluxuaTresna` tiene una lista explícita de cinco escenas con la cinemática final. La inspección corresponde a la configuración del proyecto; A14.7 no produjo un ejecutable.
