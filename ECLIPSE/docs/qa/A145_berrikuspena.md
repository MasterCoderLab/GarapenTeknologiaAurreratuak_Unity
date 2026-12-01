# A14.5: guía de revisión (Ion)

Fecha: 30/11/2026. Todo **sin commit** (A13 y A14 tampoco). El punto de recuperación `eclipse-a12.12` (`f1e512fe`) sigue intacto. Pruebas hechas con Unity Pipeline en sesiones QA aisladas: la partida real y las preferencias no se tocan. Detalle del trabajo: `~/ECLIPSE_babeskopia/a14_20261130/A14_AURRERAPENA.md`.

Hilo narrativo: **M1** (examen de Java: la inyección SQL ya se usó) → **M2** (LANA y la base de datos: los datos de Protocol Zero están en el XML del reactor) → **M3** (XANI y el XML, como en A14).

## 1. M1: examen final de Java

- **Dónde:** terminal `Java_Azterketa_Terminala` en el aula (≈ 66,6; 0; 10,6), cerca de Iruzkieta. Pantalla ámbar «azterketa_finala.java».
- **Cuándo:** solo después de Iruzkieta, tanto si queda satisfecho (`kodea_ezagutzen`) como si lo derrotas (`irakaslea_garaituta`). Antes, la etiqueta dice «Lehenik, Iruzkieta irakaslea» y △ no hace nada. Es obligatorio: objetivo nuevo `azterketa`.
- **Ejercicios** (se elige un fragmento; no se escribe). Un fallo explica el error y repite la pregunta:
  1. `ArrayList`: borrar dentro de un `for` lanza una excepción → `ikasleak.removeIf(izena -> izena.isBlank());`
  2. Validación: `||` acepta cualquier nota → `return nota >= 0 && nota <= 10;`
  3. Inyección SQL (JDBC): el código concatena el usuario; se muestra la consulta que genera `' OR '1'='1' --`. Respuesta: **B**, `kon.prepareStatement(...)` con `?`.
  4. Parámetros: `ps.setString(1, erabiltzailea); ps.setString(2, h);` (los índices de JDBC empiezan en 1).
- **Final:** comparación `Statement` / `PreparedStatement`; el registro de accesos muestra que alguien ya entró con esa inyección en ECLIPSE-DB → pista hacia LANA (M2). Documento `dok_sql_erregistroa` y mensaje «AZTERKETA GAINDITUTA · …».
- **Qué mirar:** que el código se lea bien (colores Java/SQL, números de línea, etiqueta «JAVA · SQL»), sin cortes; las voces; con el DualSense: cruceta + ✕.

## 2. M2: LANA, profesora de Datu-baseak

- **Dónde:** junto a la terminal de BD, a unos 7 m de la terminal `sarea` (LANA ≈ 65,5; 0; 68,5, mirando hacia donde llegas desde Arana). Objetivo nuevo `lana`.
- **Aspecto:** Rocketbox `Medical_Female_03` con chaqueta petróleo, icono de BD en la manga y «LANA · DATU-BASEAK» en la espalda; versión infectada con manchas.
- **Conversación:** explica la inyección (concatenar texto), la cuenta `eclipse_app` con TODOS los permisos, los registros alterados (004 «EGONKORRA») y la pérdida de integridad. Sin exagerar: la inyección solo puede hacer lo que la cuenta puede hacer. Todo es ficticio.
- **Cuatro preguntas** (1 correcta y 2 incorrectas graciosas cada una):

  | Pregunta | Correcta | Fallos (ejemplos de reacción) |
  |---|---|---|
  | 1. Qué faltaba en `esperimentuak` | «PRIMARY KEY bat…» | «WHERE GABE DELETE BAT?! BURUA GALDU DUZU?!», «PRIMARY KEY BAT JARTZEA HAIN ZAILA AL DA?!» |
  | 2. Qué devuelve el `INNER JOIN` | «Zientzialari bat duten esperimentuak bakarrik…» | CROSS JOIN, «ON-ek egiten du lotura, ez WHERE-k!» |
  | 3. Permisos de `eclipse_app` | «SELECT bakarrik…» | ALL PRIVILEGES, root |
  | 4. Qué hace `ROLLBACK` | «Transakzioko aldaketak…» | «ROLLBACK ez da “berriz saiatu” botoia!», DROP DATABASE |

- **Humor y enfado:** cada acierto la alegra («Azkenean, SQL dakien ikasle bat!»). Los fallos se acumulan (también si sales y vuelves a hablar):
  - 1.º → protesta;
  - 2.º → grito («NORK EGIN DU KONTSULTA HAU?!», «PreparedStatement erabili behar zenuten!»);
  - 3.º → solo queda «LASAI, LANA! BACKUP BAT DAUKAGU!» → «COMMIT EGINDA!» → **se infecta**.
- **Rutas:**
  - 0 fallos → aliada (`lagun_1`); 1–2 fallos → aliada con reproche (`lagun_2`).
  - 3 fallos → infectada hostil (sistema de A12, familia Infektatua, 300 de vida; Iruzkieta tiene 360). Al derrotarla, el objetivo `lana` también se cumple.
- **Combate (bot de QA, solo mando):** con katana y paradas (L2 cuando empieza el zarpazo; el golpe llega a 0,6 s y la ventana de parada es de 0,2 s) cae en 5,5 s con 2 paradas y 2 contraataques, sin recibir daño. Un bot que dispara la EMP sin moverse muere: hay que apartarse o parar. Los soldados aliados también le disparan. **Tu impresión es la que cuenta:** se ajusta con la vida en `LanaTresna` (`IrakasleEtsaia`, 300) o la familia.
- **Guardar y continuar:** transformada → vuelve a transformarse; derrotada → no reaparece; aliada → sigue (y su conversación pasa a `lana_2`).

## 3. M2: terminal de la incidencia de BD

- **Dónde:** `DB_Gorabehera_Terminala`, en la pared norte junto a LANA (pantalla verde «eclipse_db · #2711»). Objetivo nuevo `datubasea`.
- **Cuándo:** solo con LANA aliada o derrotada. Antes, y **mientras está infectada**, la etiqueta dice «Lehenik, LANA irakaslea».
- **Esquema ficticio:** `sektoreak`, `zientzialariak`, `esperimentuak`, `erabiltzaileak`, `sarbide_erregistroak`.
- **Tres pasos** (resultados simulados en tablas; un fallo explica y repite):
  1. Localizar los registros alterados → **B** (filtrar por `aldatzailea = 'eclipse_app'` y la hora del ataque; A lee 1 337 412 filas, C borra las pruebas). Salen 004, 007 y 012, y la copia dice otra cosa.
  2. Completar el `INNER JOIN` → `e.zientzialari_id = z.id`.
  3. Recuperar desde la copia verificada → **B**: `START TRANSACTION; UPDATE … JOIN babeskopia … WHERE …; COMMIT;` (A: `DELETE` sin `WHERE` ni transacción, y se pierden los cambios buenos posteriores; C: `UPDATE` sin `WHERE`, todo «ARRISKUTSUA»).
- **Final:** se recupera parte de los registros; la nota del 004 dice que los parámetros de Protocol Zero están en `/erreaktorea/protokoloa_zero.xml`, a cargo de XANI → M3. Documento `dok_db_berreskurapena` y mensaje «ERREGISTROAK BERRESKURATUTA · …».
- **LANA después:** si sigue aliada, su segunda conversación ofrece «Erregistroak berreskuratu ditugu!» (aparece solo tras el examen) con el enlace al XML.

## 4. M3

- Solo cambian dos frases de XANI al empezar («LANA-ren datu-basetik zatoz…», «protokoloa_zero.xml, erregistroek diote zuk daukazula»), con su voz regenerada.
- Sin tocar: ejercicios XML, encuentro, hacha, Esperimentua 004, nave, huida, cinemática y epílogo.

## 5. Correcciones encontradas en el QA de esta fase

1. **LANA estaba encajada** entre una estantería (`Rack__000`, 1 m de alto) y la pared, en una isla de NavMesh (agente de radio 0,5). Se podía hablar con ella desde el pasillo, pero infectada no podía salir de ahí. Se ha movido a la NavMesh principal (camino completo desde Arana; ≥ 1,4 m hasta el borde). Comprobado a pie desde la esclusa, solo con el mando.
2. **La terminal de BD se activaba al transformarse LANA:** se podía abrir en mitad del combate. Ahora exige `lana_lagun` o `lana_garaituta`, como el examen de Java. La bandera `db_proba` se ha eliminado. La firma de las terminales en `LanaTresna` incluye ahora sus condiciones: antes, cambiarlas no se detectaba.
3. **Etiquetas de la espalda boca abajo** (LANA y XANI de A14.2): la isla UV está girada 180°. Texturas regeneradas; solo cambia el recuadro de la etiqueta (≈ 8 000 píxeles).

## 6. Para decidir (fuera de esta fase)

- **No aparece el fusil en M2 (regresión de A13, sin corregir).** Desde las esclusas, M2 empieza dentro de la cámara de la esclusa (3,6; 0; 43,1). `MisioEdukiKargatzailea.FusilaJarri` busca un sitio a 3 m con línea de visión, no lo encuentra y avisa: `ECL_MISIOEDUKIA_OHARRA fusilaren bilketarako lekurik ez Mision02_Energia-n`. Comprobado: sin fusil en el inventario y sin objeto de recogida. En M3 probablemente pasa lo mismo.
  - **Propuesta:** reintentar la colocación cuando el jugador sale de la esclusa.
  - No lo he cambiado porque es de A13 y queda fuera de A14.5.
- **Cierre inesperado de Unity (12:08):** desbordamiento de pila en una consulta mía de QA (serializar un componente), no en el juego. Al reabrir, Unity pidió restaurar `Temp/__Backupscenes/0.backup`: era la copia automática de M2 al entrar en Play, sin cambios. No la restauré: está guardada en `~/ECLIPSE_babeskopia/a14_20261130/informes/Backupscenes_crash_20261130/` (con SHA-256).

## 7. Archivos

- **Runtime:**
  - `Scriptak/Narratiba/AzterketaTerminala.cs` (nuevo);
  - `KodeNabarmentzailea.cs` (SQL y tablas);
  - `NarratibaKudeatzailea.cs` (código en las respuestas);
  - `IrakasleEtsaia.cs` (recuperar la transformación al cargar; opcional, solo LANA);
  - `Npc/NpcItxura.cs` (`LANA`).
- **Editor:**
  - `Tresnak/LanaTresna.cs` (nuevo, `ECLIPSE/Narratiba/LANA eta azterketak`);
  - `NarratibaEdukia.cs`;
  - `NarratibaMisioTresna.cs`;
  - `XaniTresna.cs` (ayudantes `internal`; 0 cambios en sus assets).
- **Generados por herramienta:**
  - `Resources/Narratiba/EL_{java_azterketa,lana_m2,lana_2,db_azterketa}`, `DOK_dok_{sql_erregistroa,db_berreskurapena}`;
  - `NA_Mision01/02` y `EL_xani_m3`;
  - `Datuak/Lana/*`, `Datuak/Azterketak/*`, `Resources/Pertsonaiak/PF_RB_Lana(_Infektatua)`.
- **Texturas:** `Datuak/Pertsonaiak/Lana/Testurak/*` y `Datuak/Pertsonaiak/Xani/Testurak/*` (v2).
- **Voces:** `Resources/Audioa/A11Piper/Elkarrizketak/{java_azterketa,lana_m2,lana_2,db_azterketa}__*.wav` (71) y `xani_m3__{hasiera,hypjo_1}.wav`.
- **Tests:** `Tests/EditMode/A145Tests.cs` (9). EditMode completo: 241 superados, 0 fallos, 2 inconclusos (solo batch).
- **Informes de herramientas:** `docs/qa/tresnak/{LanaTresna,NarratibaTresna,NarratibaMisioTresna}_2026-11-30_*.md`. Segunda pasada: 0 cambios.
- **Copias previas:**
  - `~/ECLIPSE_babeskopia/a14_20261130/babeskopia_a145/`: Resources/Narratiba antes de la fase; texturas antes de la etiqueta; scripts y assets antes de mover a LANA (con `SHA256SUMS`).
