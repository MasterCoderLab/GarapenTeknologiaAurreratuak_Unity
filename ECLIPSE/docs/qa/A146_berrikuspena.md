# A14.6: guía de revisión (Ion)

Fecha: 30/11/2026. Todo **sin commit** (A13–A14.5 tampoco). Punto de recuperación `eclipse-a12.12` (`f1e512fe`) intacto. Pruebas con Unity Pipeline en sesiones QA aisladas: tu partida real no se ha tocado (hash `6200c874…`). Detalle: `~/ECLIPSE_babeskopia/a14_20261130/A14_AURRERAPENA.md` y `a14_20261130/a146/` (registros de cada recorrido).

## 1. Fusil (regresión de A13, corregida)

- **Causa:** desde las esclusas de A13, M2 y M3 empiezan dentro de la cámara de la esclusa. `FusilaJarri` buscaba un sitio a 3 m delante del jugador con línea de visión, solo encontraba la puerta cerrada y las paredes, y no ponía el fusil.
- **Ahora:** aparece **justo al salir por la puerta delantera** de la esclusa de entrada, girando en el suelo como antes. Solo si no lo tienes ya y no hay otro en la escena.
  - M2: (8,89; 0; 43,13), en SARBIDEA.
  - M3: (8,89; 0; 39,38), en SEGURTASUNA.
  - Se recoge al pasar por encima, igual que en A9 (teclado o mando).
- **Comprobado:**
  - no está dentro de paredes ni de objetos (volumen libre, incluidas las colisiones de A14.3);
  - tiene camino desde la puerta;
  - guardar/continuar y morir, antes y después de recogerlo: nunca hay dos;
  - recogido con mando en M2 y con teclado en M3;
  - de M2 a M3 se conserva con su munición (30/60) y en M3 no aparece otro;
  - si no lo cogiste en M2, aparece en M3.
- **Nota (de antes, A9):** cada misión empieza con la EMP en la mano; el fusil se elige con la cruceta ↑ o la tecla 2.

## 2. Enemigos: antes y después

Sin contar los profesores transformados (Iruzkieta, LANA, XANI) ni el jefe y sus esbirros.

| Misión | Antes | Ahora | Nuevos |
|---|---|---|---|
| M1 | 2 | 4 | +2 infectados |
| M2 | 5 | 16 | +2 infectados, +1 rápido, +2 avanzados, +3 soldados corrompidos, +1 Creep, +1 Creep rápido |
| M3 | 6 | 16 | +3 infectados avanzados, +3 rápidos avanzados, +2 Creep, +1 Creep brutal, +1 soldado corrompido |

### Dónde están

- **M1** (el inicio narrativo no cambia): dos infectados **tras la barrera de salida** (pasillo J6 → salida y sala de salida). Aparecen al terminar la misión.
- **M2** (de la entrada hacia la salida, que lleva al reactor):
  1. **Túnel de entrada** (SARBIDEA → J1): un infectado. Primer contacto después de coger el fusil.
  2. **Cruce J3:** emboscada por los dos lados (un rápido y un avanzado en los pasillos laterales). No se ven hasta entrar en el cruce.
  3. **FUSIBLEAK2:** un soldado corrompido en la esquina, lejos de la terminal. Botiquín en la sala.
  4. **Túnel J4–J5** (oscuro): un infectado y un rápido avanzado.
  5. **Cruce J5:** un Creep sube desde el pasillo de MANTENTZEA.
  6. **BOBINAK:** un soldado corrompido más (junto al enemigo de A12).
  7. **Salida** (tras la barrera Kontrola → J6): caja con balas, EMP y botiquín en el pasillo. Después, emboscada de avanzado, soldado y Creep rápido antes de la esclusa.
- **M3** (la intensidad crece hacia el reactor):
  1. **Túnel SEGURTASUNA → DESKONTAMINAZIOA:** un infectado avanzado.
  2. **DESKONTAMINAZIOA:** un rápido avanzado, fuera de la vista de los aliados de J1.
  3. **Cruce J3:** emboscada de dos infectados.
  4. **KONTROLA2** (sala lateral): un infectado. Botiquín y EMP.
  5. **J5, puerta sur del reactor:** un Creep, y un rápido en el pasillo de MANTENTZEA.
  6. **MANTENTZEA** (opcional, techo bajo): un **Creep brutal**. Siempre deja balas y botiquín.
  7. **Pasillos del jefe:** un Creep en J4 y un soldado corrompido en J6, donde se plantan los aliados.
  - En la **puerta norte del reactor**, por dentro, hay una caja con balas, EMP y botiquín.

### Qué se ha respetado

- **Zonas narrativas:** ningún enemigo nuevo en el aula 2AG3 ni cerca de Iruzkieta, el examen de Java, LANA, Arana, Etxeberria, la terminal de BD, la terminal *sarea*, XANI ni el protocolo. Las distancias mínimas están en `A146Tests`.
- **Arena del jefe:** no se ha añadido nada.
- **XANI:** comprobado que su conversación se abre con 0 enemigos en combate a 40 m.
- **Diálogos:** el juego se pausa durante las conversaciones (A11), así que nadie te ataca mientras hablas.

## 3. Cómo se ha calibrado (bot con mando, sin asistencia de vida y sin esquivar)

- **M2, recorrido completo:** los 11 nuevos derrotados con 3 muertes (J3, túnel J4–J5 y al cambiar de arma junto a la emboscada final).
  - La EMP siempre llena (reserva al máximo de 64).
  - Las balas del fusil se agotaron una vez y se recuperaron con lo que dejan los enemigos y con la caja.
  - La caja de la salida le subió de 10 a 100 de vida.
- **M3, ruta principal:** 5 muertes. El M3 **original** ya le costaba 3, todas en el reactor; ahora suma 2 en J5.
  - Los aliados combatieron a tu lado desde J1 (más de 100 impactos).
  - MANTENTZEA (opcional): 3 muertes contra el Creep brutal.
- **M1:** la pareja final, 0 muertes (solo EMP).
- **Ajustes hechos al jugar:**
  - el disparo del fusil alerta a los enemigos a **32 m a través de las paredes**, así que los grupos cercanos se encadenaban;
  - en M3, J3 y J5 son ahora infectados (los soldados quedan para los pasillos del jefe);
  - el de J5 está fuera de ese radio;
  - se quitaron los dos grupos pegados al reactor (norte y este): con ellos acababan 7 enemigos a la vez en el reactor.
- **Ojo:** el bot no esquiva, no se cubre ni hace paradas, así que sus muertes exageran la dificultad. Tu impresión es la que cuenta.

## 4. Limitación conocida (A13, no corregida)

- En M2, la NavMesh sigue cortada en la barrera Kontrola → J6 aunque se abra al final.
- **Consecuencias:**
  - los aliados no te siguen hasta la salida, así que la emboscada final se lucha sin ellos;
  - los enemigos de allí no pueden salir hacia KONTROLA.
- El jugador sí pasa. Arreglarlo exige rehornear la NavMesh de M2, y no se ha hecho.

## 5. Para ajustar

- **Enemigos:** una sola tabla, `MisioEtsaiakTresna.Gehigarriak` (`Assets/_Eclipse/Editor/Tresnak/MisioEtsaiakTresna.cs`): grupo, intensidad, prefab, posición y orientación, más las cajas.
  - Después: menú `ECLIPSE/Misioak/Etsai-banaketa (A12): aplikatu`. Es idempotente (una segunda vez da 0 cambios) y deja el informe en `docs/qa/tresnak/`.
  - Valida los prefabs y las zonas protegidas antes de escribir.
- **Volver a lo de antes:** borrar `Assets/Resources/Misioak/EG_*.asset`. El juego funciona sin ellos.

## 6. Archivos

- **Runtime:**
  - `Scriptak/Misioak/MisioEtsaiGehigarriak.cs` (nuevo, datos);
  - `Scriptak/Misioak/FusilKokapena.cs` (nuevo, lógica pura);
  - `MisioEdukiKargatzailea.cs` (fusil, enemigos y cajas);
  - `Borroka/EtsaiSortzailea.cs` (crear en posiciones explícitas; los marcadores no cambian).
- **Editor:** `Tresnak/MisioEtsaiakTresna.cs` (datos de A14.6 y validación).
- **Generados:** `Resources/Misioak/EG_Mision0{1,2,3}_*.asset`.
- **Tests:** `Tests/EditMode/A146Tests.cs` (7). EditMode completo: 248 superados, 0 fallos, 2 inconclusos (solo batch).
- **Informes:** `docs/qa/tresnak/MisioEtsaiakTresna_2026-11-30_*.md`.
