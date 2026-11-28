# ECLIPSE · Protocol Zero: historia (A11, 28/11/2026)

**Fuente del contenido:** los textos de juego (euskera) están en `Assets/_Eclipse/Editor/Tresnak/NarratibaEdukia.cs` (diálogos y documentos) y `NarratibaMisioTresna.cs` (qué aparece en cada misión). Este documento resume el diseño para revisión; los textos de juego mandan.

## Premisa

- **ECLIPSE:** centro de investigación energética de Tolosaldea con un programa de formación (grupos 1AG3 y 2AG3). Las prácticas de 2AG3 se ejecutan sobre el sistema real del reactor (Java).
- **Experimento 004:** a medianoche se pone en marcha. Usa, sin permiso, los datos biológicos de los alumnos: latido, actividad cerebral y voz.
- **02:43:** un commit sin comentarios («konpondu») de `ikaslea07` añade la condición `!esperimentuaMartxan`. Desde entonces, Protocol Zero no puede activarse mientras el experimento esté en marcha.
- **03:05:** la temperatura del reactor pasa del 112 %, la instalación queda aislada y se envía una petición de ayuda automática.
- **HypJo:** agente cíborg de la Autoridad (Agintaritza), unidad H-7. Le dicen que investigue, recupere los datos y estabilice el reactor.
- **La verdad, que se descubre poco a poco:** la Autoridad ordenó el commit y firmó el despliegue con su certificado (`AGINTARITZA-ROOT`). Quiere los datos del experimento. Protocol Zero, en su especificación secreta, ordena enviar los datos, apagar el núcleo, aislar la instalación y no dejar testigos. Las criaturas son alumnos y personal transformados por el experimento.

## Introducción (escena `A11_Sarrera`, ≈ 50 s, se puede saltar con Esc)

1. 03:05, ECLIPSE: señal automática y silencio.
2. **Radio de la Autoridad y ficha de HypJo:** experimento 004 a medianoche; tres horas después, silencio.
3. **Alerta «PROTOCOL ZERO · INSTALAZIOA ZIGILATUTA»:** instalación sellada y reactor fuera de control.
4. **Aterrizaje y misión:** encontrar supervivientes, recuperar los datos y estabilizar el reactor.
5. **Llegada a pie:** «Biosentsoreek mugimendu ezezagunak... Ez fidatu inorez.» Responde HypJo: «Ulertuta. Sartzen naiz.»
6. Título y paso a M1, que empieza en la «SARRERA-ESKLUSA» con la voz del sistema.

## M1 · Laborategia: el error

- **Objetivos:**
  1. Hablar con el profesor de 2AG3 y obtener el código de seguridad en la sala de servidores (`irakaslea` + `kodea`).
  2. Activar el terminal de la sala de control (`segurtasuna`).
- **El terminal del código** pide la clave del profesor (bandera `kodea_ezagutzen`). Se consigue por dos vías:
  - la rama amistosa, en la que el profesor da la nota con 2AG3-4471;
  - la rama hostil, en la que se recoge la tableta tras vencerlo.
- **Dr. Ander Iruzkieta** (ficticio), en el aula 2AG3 (Lab1):
  - **A:** resolución pacífica.
  - **B:** conversación extra con prueba de código.
  - **C:** transformación hostil y combate.
  - **4.ª opción:** solo si se ha leído el commit.
- **Personajes:**
  - **Dra. Miren Olano:** contexto del incidente y aviso sobre el profesor.
  - **Sargento Goikoetxea:** «nadie sale», orden de la Autoridad.
  - **Unai Lasa:** el despliegue se firmó con `AGINTARITZA-ROOT`; primera pista de la conspiración.
  - **Dra. Ane Zabala:** el sistema no deja cortar la energía por orden de la Autoridad.
- **Documentos:**
  - aviso de la esclusa, con la voz del sistema;
  - normas de 2AG3;
  - commit 7f3a9c1;
  - registro del experimento 004;
  - nota de Olano sobre los datos biológicos;
  - registro de despliegue del servidor;
  - transmisión de emergencia.
- **Señalización:**
  - J1–J5 pasan a ATARIA, IKASGELAK, LABORATEGIAK, ZERBITZUAK e IPARRA;
  - LAB1 pasa a 2AG3, LABNAGUSIA a GARAPENA y BORROKA a PROBAK;
  - la puerta ciega se rotula 1AG3 (aula sellada);
  - en el mapa aparecen los nombres largos (por ejemplo, «2AG3 IKASGELA»).

## M2 · Energia: la contradicción

- **Objetivos:**
  1. Encontrar a la ingeniera en el control de energía y restablecer los tres puntos (`arana` + `fusibleak1` + `fusibleak2` + `pasabidea`).
  2. Activar la red (`sarea`).
- **Dra. Leire Arana**, superviviente:
  - Explica que el 73 % de la energía va al experimento y el 0 % a refrigeración.
  - Pide desviarla a seguridad.
  - **Decisión:** seguridad primero (`m2_arana_konfiantza`) u órdenes de la Autoridad (`m2_agintaritza_konfiantza`). Tras leer el correo aparece una tercera opción que destapa la mentira.
- **Capitán Etxeberria:**
  - Afirma que viene un rescate y que no queda nadie vivo. Las dos cosas son **mentira**: Arana está viva y el correo dice «erreskaterik ez».
  - Tras leer el correo puede confrontarse (`m2_gezurra_agerian`).
- **Documentos:**
  - reparto de energía;
  - correo cifrado de la Autoridad al capitán («Datuak lehenik... Lekukorik ez»);
  - diario de Arana: las criaturas son personas transformadas y buscan energía.

## M3 · Erreaktorea: la revelación

- **Objetivos:**
  1. Estabilizar las tres consolas (`behea`, `iparra`, `hegoa`).
  2. Conocer la verdad de Protocol Zero y desactivar el bloqueo del experimento en el control norte (`egia` + `protokoloa`).
- **Especificación de Protocol Zero:**
  - Es el único código bien comentado de toda la instalación: la ironía para el profesor.
  - Lleva voz del sistema.
  - Se puede leer antes y el objetivo se completa al llegar su fase.
- **Último registro de `ikaslea07`:** la Autoridad le dio el certificado y la orden. «Barkatu, Iruzkieta irakaslea. Zuk arrazoi zenuen».
- **Desenlace:**
  - desactivar el bloqueo permite que Protocol Zero apague el núcleo;
  - combate en el hangar;
  - huida en la nave (cinemática final existente).

## A11.11: ajustes de coherencia (28/11/2026)

- **Protocol Zero tiene dos fases:**
  1. **Aislamiento:** activo desde las 03:05 (por eso la instalación está sellada; mensaje de inicio de M1).
  2. **Apagado del núcleo:** bloqueado por la condición `!esperimentuaMartxan` del commit de `ikaslea07`.
  Lo dicen el aviso de la esclusa (`dok_ongietorri`: fase 1 activa, fase 2 bloqueada), la transmisión de emergencia («NUKLEOA EZIN DA ITZALI») y el registro del experimento 004 («gelditu esperimentua. Ez utzi martxan.»). Al desactivar el bloqueo en M3 arranca la fase 2: apaga el núcleo y corta el soporte vital (sin testigos). De ahí la huida.
- **Documentos: 13** (no 14), con código, departamento, asunto y nivel (de normal a clasificado). `dok_protocol_zero` es el único «Sailkatua».
- **Profesor:** nueva pregunta «Zergatik Java, eta ez Python?», con un chiste de DAM sobre las llaves (`irakaslea_2`, nodo `java`). Reacciona al acercarte (te mira) y se enfada en los nodos de alerta.
- **Salas de M1:** la fila de servidores y el puesto de seguridad refuerzan dónde se desarrolló y vigiló el software del experimento.

## A11.12: voces y cierre (28/11/2026)

- **Voces (opción AHOTSAK, B por defecto):** las 43 líneas de diálogo y las locuciones narrativas están locutadas con Piper (Maider, Antton). Los subtítulos se mantienen.
- **Coherencia corregida en las locuciones:** la especificación de Protocol Zero dice «datuak bidali, nukleoa itzali, instalazioa isolatu» (antes decía «ezabatu»); la alarma dice «Nukleoa ezin da itzali: esperimentua martxan» (antes, «Protokolo zeroa ezin da aktibatu»); la intro dice «004 esperimentua», igual que su subtítulo.
- **Cierre:** al final de la cinemática, Agintaritza llama por radio («Datuak dituzu? Erantzun, HypJo... HypJo?») y HypJo no contesta. La pantalla de victoria resume la historia («esperimentuaren blokeoa kenduta, Protocol Zero-k nukleoa itzali du») y añade un **epílogo según las banderas**: el profesor (`irakaslea_lagun` / `irakaslea_garaituta`), la decisión de M2 (`m2_gezurra_agerian`, `m2_arana_konfiantza`, `m2_agintaritza_konfiantza`) y la verdad (`egia_ezagutzen`).

## Banderas y decisiones guardadas (`eclipse_narratiba.json`)

| Bandera | Significado |
|---|---|
| `irakaslea_lagun` | Final amistoso con el profesor |
| `irakaslea_etsai` / `irakaslea_garaituta` | Final hostil |
| `kodea_ezagutzen` | Clave del profesor obtenida |
| `hedapena_kanpotik` | Pista del certificado de la Autoridad |
| `goikoetxea_agindua` / `energia_agindua` | Órdenes de aislamiento y de no cortar la energía |
| `m2_arana_konfiantza` / `m2_agintaritza_konfiantza` | Decisión de M2 |
| `dok_posta` / `m2_gezurra_agerian` | Mentira del capitán descubierta |
| `egia_ezagutzen` / `ikaslea07_egia` | Revelación de M3 |

## Pendiente (propuestas)

- **Epílogo en la cinemática final según las banderas:** estado del profesor, decisión de M2 y si la verdad se hizo pública.
- **Más presencia de las criaturas:** voces de alumnos en la ventilación (audio).
- Revisión del euskera por Ion o la profesora si se desea.
