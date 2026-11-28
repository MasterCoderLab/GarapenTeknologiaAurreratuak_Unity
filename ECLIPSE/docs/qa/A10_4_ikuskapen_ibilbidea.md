# A10.4 — Ruta de revisión manual (Ion)

**Cómo ir a cada punto sin tocar tu partida:** menú `ECLIPSE/QA/Ikuskapen-puntuak (A10.4)`, botón **Joan**.
- Abre una sesión QA (partida y preferencias aisladas), abre la escena, entra en Play y coloca a HypJo en el punto, en tercera persona.
- Si ya estás en Play en esa escena, solo lo coloca.
- Al salir de Play, la sesión se verifica sola (`ECL_QA_OK` en la consola).

Los puntos con «b» son las **copias de prueba** (`Eszenak/Proba/A10_4/`), con las luces de pasillo a 2,10 m: sirven para comparar con la oficial. Las coordenadas son de los pies de HypJo; el yaw, en grados (0 = norte/+z, 90 = este/+x).

## M1 — Laborategia

| # | Qué comprobar | Dónde | Resultado esperado |
|---|---|---|---|
| 1 | **Barandilla nueva** en el mirador de LabNagusia (antes se caía 3,6 m) | (45,25; 3,6; 47,5), yaw 180 | Andando al sur te detiene la barandilla. ¿Encaja visualmente con las demás (mismas barras y postes)? |
| 2 | **Pasamanos** de la escalera de LabNagusia (los dos lados) | (46,88; 0; 40,0), yaw 0 | Sube y, a mitad, pulsa A y D: no caes por los lados. ¿Se ven bien los pasamanos inclinados? |
| 3 / 3b | **Luces de pasillo** (D2): oficial frente a copia | (13,5; 0; 5,63), yaw 90 | En la oficial, ¿ves el destello sobre HypJo al cruzar cada luz? En la copia no debería haberlo. ¿El pasillo queda demasiado oscuro abajo o el techo demasiado brillante? |
| — | Cámara junto a paredes (D3) | Cualquier pasillo, pegado a la pared derecha | La cámara ya no se mete en la cabeza de HypJo |

## M2 — Energia

| # | Qué comprobar | Dónde | Resultado esperado |
|---|---|---|---|
| 4 | **Barandilla nueva** en la esquina NE de Sorgailuak (antes se caía a Kontrola por la ventana) | (66,3; 4,6; 45,0), yaw 0 | Andando o corriendo al norte te detienes en la barandilla |
| 5 | **Pasamanos** de la escalera (lado norte; el sur está contra el muro) | (54,0; 2,4; 31,2), yaw 90 | Pulsa A: no caes |
| 6 | **Cámara** en la pasarela este (D3) | (67,0; 4,6; 33,0), yaw 0 | Andando al norte, la cámara se queda detrás (≈ 2,2 m); antes, a 0,7 m y HypJo desaparecía |
| 7 | **Tubo bajo** (paso agachado) y enemigos (D4) | (57,6; 4,6; 31,2), yaw 90 | Con Ctrl pasas por debajo; los enemigos no pueden. Decide si la pasarela debe ser una zona segura |
| 8 / 8b | **Luces de pasillo** J1–J2: oficial frente a copia | (35,63; 0; 46,0), yaw 0 | Como en el punto 3 |

## M3 — Erreaktorea

| # | Qué comprobar | Dónde | Resultado esperado |
|---|---|---|---|
| 9 | **Pasamanos**, escalera oeste del reactor | (71,25; 1,8; 33,75), yaw 90 | A/D: no caes |
| 10 | **Pasamanos**, escalera este | (86,0; 1,8; 41,25), yaw 270 | A/D: no caes |
| 11 / 11b | **Luces de pasillo** J1–Erreaktorea: oficial frente a copia | (56,8; 0; 39,38), yaw 90 | Es el sitio de las capturas de la galería D2 |
| 12 / 12b | **Luz de la base del núcleo** (D2b): oficial frente a copia | (83,5; 0; 37,5), yaw 270 | Andando hasta la base del reactor: en la oficial, la luz (intensidad 10, 2 m) queda a unos 15 cm del casco. En la copia está dentro de la base (×1,5), sin destello |

## Pendiente de tu decisión (lo que no he aplicado)

1. **D2 y D2b, luces de los tubos y de la base del núcleo:** aplicarlas a las misiones oficiales (2,10 m ×1,4, o la alternativa de esquina) o dejarlas como están. Galería: `~/ECLIPSE_babeskopia/a10_20261126/a10_4/kapturak_ion/D2_pasillo_argiak/index.html`.
2. **D4, pasarela:** mantenerla como zona segura o dar acceso a los enemigos.
3. **Sondas de luz:** para el horneado definitivo, 512 muestras indirectas y multiplicador 16 (prueba de ruido: atípicas 37 → 5; Kontrola 0,47 → 0,22). Ver el informe A10.4, §6.
4. **Partida real:** restaurar o no la copia de antes de las 02:25 (solo cambian la fecha y la suma de control).
5. **Copias de prueba** (`Eszenak/Proba/A10_4/`, `Eszenak/Proba/A10_4_Zarata512/`): conservarlas o borrarlas.
