# A12 — Ruta de revisión manual (Ion)

**Sin tocar tu partida:** en el menú `ECLIPSE/QA`, abre una sesión QA (partida y preferencias aisladas) antes de entrar en Play, o usa las escenas de prueba. Tu partida real (`eclipse_partida.json`, `0a14ed4f…`) no se ha modificado en A12.

Lo que yo **no he podido ver**: el soldado corrompido (modelo de la Asset Store) ni M3 por dentro (kit de la Asset Store). Por la cláusula de IA del EULA, la revisión visual de ambos la haces tú.

Coordenadas: pies de HypJo. Yaw en grados (0 = +z, 90 = +x).

| # | Qué comprobar | Dónde | Resultado esperado |
|---|---|---|---|
| A | **Partida completa** | `00_Hasiera` → PARTIDA BERRIA | Intro → M1 → M2 → M3 → jefe → huida → cinemática → victoria → HASIERARA. Comprobado con QA (bot): sin duplicados y con 0 errores |
| B | **Cámara** | cualquier misión | Siempre empieza en 3.ª persona (partida nueva, continuar, cambio de misión, reaparición); V sigue alternando |
| C | **Katana: defensa** | `04_BorrokaProba` | Botón derecho / LT con la katana: bloqueo frontal (pasa el 25 %); justo antes del golpe → parada (destello cian, enemigo aturdido) y contraataque. Si mantienes el bloqueo demasiado, la guardia se rompe. **Ratón real pendiente** (el virtual no llega con el Editor sin foco) |
| D | **Científicos** | M1 (Olano, Zabala, Lasa, Iruzkieta, Arana) | Humanos con cara, pelo y ropa propia; técnicos con «ECLIPSE · TEKNIKARIA» |
| E | **Infectados** | M1 y M2 | Antiguos científicos y técnicos, encorvados (postura corregida en A12.10), piel gris verdosa, ropa manchada. El rápido es una técnica más encorvada y veloz |
| F | **Profesor** | M1, aula 2AG3 | Se transforma en su versión infectada (no en un maniquí rojo) y pelea |
| G | **Soldado corrompido** | M2 y M3 | **A ciegas (Asset Store):** blindaje oscurecido, luz roja en el visor, cabeza baja con espasmos, culatazo lento. ¿Se distingue de los aliados? ¿La postura es creíble? |
| H | **Aliados** | M2 (sala de generadores) y M3 (cruce J1) | Se unen al acercarte («HypJo! …»), te siguen y combaten. En M3 se quedan en la entrada de la zona final. Si mueren, la misión sigue |
| I | **Jefe ESPERIMENTUA 004** | M3, zona final (x 94–120, z 50–66) | Aparece al entrar cuando caen los guardias (o a los 45 s). Barra arriba. Mientras viva, la puerta de salida está cerrada |
| J | **Jefe: cómo se vence** | `04_BorrokaProba` (banco) o M3 | Zarpazo: para con la katana → cae y el núcleo brilla (katana ×1,8). Golpe pesado (implantes en rojo): apártate. Carga (fase 2): esquiva al lanzarse, choca con la pared y cae. Salto (fase 3): sal del anillo rojo. EMP: unos 3 tiros lo derriban. Fusil: los nodos de la espalda |
| K | **Jefe: reaparición** | M3 | Si mueres, reapareces en la entrada de la zona; el jefe vuelve a su sitio y recupera un 20 % |
| L | **Final** | M3 tras el jefe | Se abre la puerta → pasillo → nave → cinemática y epílogo de siempre |
| M | **A12.11: pelo, ojos, gafas y visera** | Galería `~/ECLIPSE_babeskopia/a12_20261128/a12_11/kapturak/alderaketa_*.png` (7 vistas, antes/después) y M1 | Pelo sin brillo metálico ni rayas negras; pestañas suaves; gafas con lente tenue; visera de `Construction_Male_01` transparente. En M1: Olano, Lasa y Zabala de cerca |
| N | **A12.11: vestuario por puesto** | M1–M3 | Científicos con bata; ingenieros en grafito técnico (Arana, `Business_Female_02`); mantenimiento con uniforme industrial «ECLIPSE · MANTENTZEA»; profesor con abrigo propio y sin estetoscopio; infectados como versión deteriorada de su puesto |
| O | **A12.11: luz de las misiones** | M1–M3 (kit de la Asset Store: no lo he capturado) | ¿Los personajes se leen bien con la iluminación real? Mi «luz ECLIPSE» es un pasillo propio con `VP_Eclipse` |
| P | **A12.12: infectados avanzados** | M2 (2 de los 5 enemigos), M3 (el rápido) y fase 2 del jefe. Galería: `~/ECLIPSE_babeskopia/a12_20261128/a12_12/kapturak/alderaketa_*_Aurreratua.png` y `*_A12_12.gif` | Mismo personal, más deteriorado: ropa rota con carne, piel necrótica, tumor o brazo hinchado, espolones, implantes con luz cian. Cabeza ladeada, brazo colgante, temblores y tirones de cabeza. En M1 siguen los recientes. ¿Es «moderado» o lo quieres más fuerte o más suave? |
| Q | **A12.12: conversaciones** | M1 (Olano, Zabala, Lasa, Iruzkieta) y M2 (Arana), con F encendida y apagada | Cara visible también con la linterna apagada; luz lateral suave y retrato sin quemar. Si no te gusta, el tono se ajusta en `NpcElkarrizketa.GakoArgia` y la atenuación en `PertsonaiArgiak.ElkarrizketaKaskoa` |
| R | **A12.12: combates** | M1–M3 a 3–8 m de los enemigos | Uniformes y siluetas legibles cerca y oscuridad a partir de ~14 m; el entorno no se ilumina más. Valores: `JokalariArgia.PertsonaiBetegarria` (0,45) y `ErtzIntentsitatea` (0,7) |
| S | **A12.12: aliados** | M2 (sala de generadores) y M3 | **A ciegas (Asset Store):** lámpara blanca en el pecho que alumbra hacia delante; los enemigos no la llevan. ¿Se distinguen bien? ¿Molesta al mirarlos de frente? |

## Sonidos para escuchar (elegidos por medición, no por escucha)

- Jefe: `Assets/Resources/Audioa/A12/Nagusia/` (rugidos con susurros de voces de alumnos invertidas, latido, golpes).
- Infectados: `Audioa/A12/Infektatua/` y `Audioa/A12/Azkarra/`. Soldado corrompido: `Audioa/A12/Ustela/`.
- Aliados: `Audioa/A12/Soldaduak/` (13 frases Piper).
- Katana: `Audioa/A12/Katana/`.

## Qué decides tú

1. **Equilibrio del jefe:** 2200 de vida. Ataques: zarpazo 22 (6 bloqueado), golpe pesado 45, carga 38 y salto 40. Medido con un bot: katana ~60–85 DPS, EMP ~36–46 y fusil ~50. Si lo notas largo o corto, se ajusta en `Esperimentua004.BizitzaMax` y en `NagusiLogika`.
2. **Tamaño del jefe:** unos 3 m encorvado y 3,7 m erguido. Se puede subir `Esperimentua004.Eskala` (ahora 2,3; el techo de la zona está a 7,5 m).
3. **Mixamo:** si inicias sesión en la pestaña de Chrome, hago la comparación A/B del jefe con el «Mutant» (sus archivos irían fuera de Git).
4. **Commit** (tuyo), con el mensaje propuesto en el informe final.
