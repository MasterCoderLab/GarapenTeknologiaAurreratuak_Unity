# A14: guía de revisión (Ion)

Fecha: 30/11/2026. Todo **sin commit**. El punto de recuperación `eclipse-a12.12` (`f1e512fe`) sigue intacto. Pruebas hechas con Unity Pipeline en sesiones QA aisladas: la partida real y las preferencias no se tocan. Detalle técnico en `~/ECLIPSE_babeskopia/a14_20261130/A14_AURRERAPENA.md`.

## 1. Iruzkieta (M1): ejercicios de Java

1. M1, NPC Iruzkieta. En la conversación de los comentarios, contesta **BAI**.
2. **Ejercicio 1** (`handiena`, máximo de un array) y **ejercicio 2** (`badago`, `ArrayList` + `equalsIgnoreCase`). Cada uno tiene 3 comentarios: uno correcto y dos erróneos o con humor. Cada respuesta tiene su propia reacción.
3. Un fallo → el profesor enloquece → transformación (A11) → hay que matarlo. Si aciertas las dos, recibes el documento y el objetivo, como antes.
4. El código aparece en un panel con colores y números de línea. Las respuestas se eligen con teclado (↑↓ + E), ratón (clic) o DualSense (cruceta + ✕).
5. **La escopeta** de tu nota no se ha añadido: «no amplíes el alcance». Las armas siguen siendo EMP, fusil y katana.

## 2. XANI (M3): profesor de Datu Atzipena

- **Dónde:** M3, delante de la sala de control `Kontrola1` (≈ 27, 0, 60), antes del jefe final.
- **Encuentro:** al verte (≤ 11 m) se acerca con el cuchillo levantado y la conversación se abre sola a 2,2 m. Los tres finales activan la prueba.
- **Terminal de XANI** (al lado, △/E): `ikasleak.xml` y dos preguntas de DOM:
  - 1: `getElementsByTagName`;
  - 2: salida «HypJo · 2AG3».
  - Las respuestas erróneas tienen su réplica y vuelven al principio.
  - Tras la correcta: «NIRE JAVA KODEA GAINDITU DUZU!» → coge el hacha y se transforma (unos 2,6 s).
- **Minijefe:** 650 de vida, 20 de daño por golpe, barra «XANI · DATU ATZIPENA».
  - **Aviso de cada hachazo:** gruñido, brillo rojo en el hacha y silbido. Para la parada, pulsa L2 cuando el rojo esté al máximo (≈ 0,5 s después del gruñido).
  - **Bot de QA:** con paradas perfectas, 9,5 s; pulsando botones sin defenderse, HypJo muere en 5,5 s. **Tu impresión es la que cuenta:** si es fácil o difícil, se ajusta en `EtsaiFamiliak.Profila(Xani)`.
- **El terminal de protocolo** queda bloqueado mientras XANI siga vivo, con un mensaje que lo explica.
- **Guardar y continuar:**
  - XANI transformado y vivo → vuelve a transformarse;
  - derrotado → desaparece.
- **Corrección general (todos los enemigos):** cuando un enemigo encadenaba ataques, el segundo y los siguientes llegaban **sin animación, sin sonido y sin aviso** (daño «invisible»). Ahora cada ataque reinicia la animación (Azkarra 9/9, SoldaduUstela 5/5, XANI 4/4).

## 3. Colisiones (M1–M3)

- **Encontrado** (auditoría numérica, sin capturas del kit):
  - en los anillos de los pasillos, HypJo se metía en los paneles laterales (`Wall2` 14 cm, `Wall1` 11 cm a la altura de los pies) y la cámara atravesaba el panel superior (`Wall3`);
  - en las bocas de los pasillos de las salas (`WallIntersection`), 23–25 cm;
  - columnas finas de M3 sin colisión (18 cm) y dos tuberías de A11 en M1.
- **Corrección** sin tocar las escenas:
  - `ECLIPSE/Talkak` (`TalkaTresna`) genera `Resources/Talkak/TK_<escena>` (M1 325, M2 466, M3 353 cajas y cápsulas);
  - `TalkaOsagarriKargatzailea` los coloca al cargar la misión. Si hiciera falta, se desactiva borrando esos datos.
- **Qué mirar:**
  - roza las paredes de los pasillos y los marcos de las bocas: no debería entrar ni la cámara ni el cuerpo;
  - por debajo de las tuberías se sigue pasando agachado;
  - ninguna puerta ni esclusa queda bloqueada.
- **Resultado del A/B:**
  - la superficie transitable baja solo un 0,8–1,1 % (la franja pegada a las paredes);
  - no cambian las zonas de agacharse;
  - los terminales, NPC y esclusas se siguen alcanzando.
- **Sin tocar:**
  - paredes de salas `Wall12` (7 cm);
  - la barra de cierre de la esclusa (11 cm: se mueve al abrir la puerta);
  - las vigas horizontales de LabNagusia (7 cm a la altura de la cabeza en la pasarela: con colisión, habría que agacharse);
  - el atrezzo de demostración (`Atrezzo_Demoa`), que solo existe en el Editor.

## 4. Linterna del casco

- **AUKERAK › OROKORRAK › KASKO-ARGIA:**
  - **AUTOMATIKOA** (por defecto): se enciende en la oscuridad y se apaga en las salas iluminadas. En las salas intermedias mantiene el estado (sin parpadeos).
  - **ESKUZKOA:** como en A8–A13.
  - **ITZALITA:** apagada; F muestra «DESGAITUTA · AUKERAK».
- **Teclas:** F / cruceta ↓ siguen funcionando. En automático, encenderla o apagarla a mano vale hasta la siguiente decisión automática; el HUD lo indica con «· ESKUZ».
- **Umbrales** medidos en 3 688 puntos de las misiones:
  - se enciende por debajo de 0,085 a los 0,5 s y se apaga por encima de 0,20 a los 2 s;
  - pasar por debajo de una lámpara de pasillo no la apaga.
- **Aspecto:**
  - cookie propia: centro suave y borde difuminado;
  - cono de 58°/14°, alcance 18 m;
  - encendido y apagado suaves (0,22/0,30 s);
  - pegado a una pared baja hasta ×0,35 (no se quema).
- **Espalda de HypJo** en tercera persona: luz de espalda que solo afecta a HypJo (capa de renderizado 2), con el 60 % si la linterna está apagada. El entorno sigue igual de oscuro (medido: 0,009 con y sin ella). En primera persona está apagada.
- **Qué mirar:**
  - el tono del haz en paredes reales y metales de las misiones: el kit no se captura, así que **solo lo puedes valorar tú**;
  - que la espalda de HypJo se lea sin «iluminar el pasillo».

## 5. Pruebas superadas

- EditMode: **232/234** (2 inconclusos, que solo se ejecutan en batch); 21 tests nuevos de A14.
- **Play (QA aislado):**
  - Iruzkieta: tres ramas, ratón y mando;
  - XANI: encuentro, prueba (todas las respuestas), transformación, combate (tres estilos de bot), bloqueo del protocolo y guardar/continuar (dos estados);
  - colisiones: A/B en M1–M3;
  - linterna: modos, F, cruceta virtual y tiempos;
  - **regresión:** esclusa M1→M2 a pie (llegada a los 9,1 s), arena del jefe + Esperimentua 004 (eliminado con QA, declarado) + salida → cinemática → victoria con ○ (0,2 s).
- Consola: 0 errores. VRAM 2,1/8 GB.

## 6. Pendiente (Ion)

- Revisión visual en las misiones (pasillos, linterna, XANI) y la sensación de dificultad del minijefe.
- DualSense físico (A13) y prueba en Windows.
- `Assets/Resources/Letrak/*.asset` aparecen modificados: TMP amplía el atlas dinámico con los glifos nuevos (código, comillas «»). Es normal y puedes incluirlos en el commit.
