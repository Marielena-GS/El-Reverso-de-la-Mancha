# El Reverso de la Mancha · ALFA (Unity 6, 2D)

Recorrido corto para presentar: **Intro → Sala de espera → Nivel 1 jugable → Diario (sellos) → torbellino → Nivel 2 → Diario → torbellino → Nivel 3 → Diario → Final (6/6 sellos)**.
La mecánica principal ya funciona en el Nivel 1: **dos mundos separados, tarjetas con anillo, interruptor de Lumo → puente de Numa → puerta → nube**.
Los Niveles 2 y 3 muestran sus escenarios (sin color y con color al resolver); su mecánica está marcada como "por implementar".

## Cómo abrirlo
1. Proyecto nuevo de Unity 6 con la plantilla **Universal 2D** (o 2D Core).
2. Copia la carpeta `ElReverso` (con `Scripts` y `Resources/Arte`) dentro de `Assets/`.
3. En `SampleScene` crea un **GameObject vacío** y arrástrale el script `PrototipoNivel1`.
4. Pulsa **Play**. Todo se construye por código. Funciona con el Input System nuevo o el antiguo.
(Opcional) Crea las capas `Anverso` y `Reverso` en Project Settings > Tags and Layers: si existen, cada cámara solo dibuja la suya.
Si hay errores de compilación, copia el mensaje exacto de la consola.

## Pantallas
- **Intro:** 4 viñetas (Enter o clic). **Sala:** Enter empieza, **H** explica los controles, **F4** activa "Reducir movimiento".
- **Nivel 1:** jugable. Al llegar a la puerta, vuelve el color y Enter lleva al torbellino.
- **Niveles 2 y 3:** Enter marca el desafío como resuelto (el Anverso se llena de color), **D** abre el boceto del desafío, Enter continúa.
- **Diario de Recuerdos:** al terminar cada nivel se abre el cuaderno y se pegan 2 sellos (Anverso + Reverso) con animación; al terminar el Nivel 2 la cola de tarjetas pasa de 3 a 5. En el Nivel 1 puedes consultarlo con **G** (Numa) / **K** (Lumo); el juego se pausa.
- **Final:** jardín, "Eran la misma mancha" y créditos del equipo.
- En todas las vistas: **F1** dividida · **F2** solo Numa · **F3** solo Lumo (lo que vería cada computadora).

## Controles del Nivel 1
| Acción | Numa (Anverso, izquierda) | Lumo (Reverso, derecha) |
|---|---|---|
| Mover | A / D | ← / → |
| Saltar | no salta (cruza con puentes) | ↑ (salto corto) |
| Anclarse / soltarse en un interruptor | no usa | Enter |
| **Anillo de tarjetas** | mantén **Q**, gira con A/D, suelta para enviar | mantén **Shift derecho**, gira con ← →, suelta |
| Atajos: círculo, estrella, espiral, espera, avanza, listo, no entiendo | 1 2 3 4 5 6 7 | Z X C V B N M |
Otros: **Tab** modo individual (compañero) · **R** reiniciar el nivel · **G / K** diario · **F4** reducir movimiento · **F5** tarjetas de alto contraste.

**Cómo se resuelve:** Numa ve dos huecos marcados con ★ y ◎ y no puede cruzarlos. Lumo ve tres interruptores (★, ◎ y el señuelo ○) y no sabe cuál sirve.
Numa le envía la tarjeta del símbolo; Lumo se ancla (Enter) y aparece el puente. Numa cruza, avisa "listo", Lumo se suelta, salta a la siguiente isla, se ancla en ◎ y repite.
Numa toca la puerta: la nube del Reverso se disipa y el escenario recupera el color.
**Modo individual (Tab):** el compañero hace de Lumo (Sensar → Pensar → Actuar con FSM). Si le pides el círculo, va al señuelo y no pasa nada.

## Qué cumple del GDD
- Dos mundos separados (100 unidades) y cada jugador ve solo el suyo; Numa 4,5 u/s, Lumo 3,5 u/s, aceleración ~8 cuadros.
- Tarjetas como único canal: anillo, enfriamiento 2 s, caducidad 15 s, cola de 3.
- Puente con gracia de 0,5 s; si desaparece con Numa encima vuelve a la orilla sin castigo.
- Torbellino de transición (fundido con Reducir movimiento), final sin voz, escenarios sin color / con color.

## Arte nuevo en esta versión
- Numa y Lumo = **cuerpo + cara** que cambia según la emoción (normal, calma/parpadeo, feliz, duda) y poses completas (caminar, saltar, anclarse, pedir con los brazos arriba, celebrar), con sombra y aro de anclaje.
- Recibir una tarjeta muestra un “!” sobre el personaje y cambia su cara (listo → feliz, no entiendo → duda).
- Interruptores con su botón (★ ◎ ○) que se hunde al anclarse; puentes de cristal de 3 piezas que aparecen una tras otra; destellos/salpicadura; nubes que flotan; cristal de pigmento al terminar; cinta con el nombre del nivel; viñetas de la intro con marco y texto.

## Scripts
`PrototipoNivel1.cs` (flujo, Nivel 1, interfaz) · `Diario.cs` (cuaderno y sellos) · `Personaje.cs` · `Objetos.cs` (Interruptor, Puerta, Puente, Deriva) · `CompaneroBot.cs` · `Entrada.cs` · `Arte.cs`.
`Resources/Arte`: tus ilustraciones (fondos por nivel, desafíos, torbellino, jardín, sala, viñetas), 7 tarjetas, rueda y poses de Numa y Lumo.

## Límites honestos
- Numa y Lumo son dibujos por pose, sin rig ni animación de huesos. Lumo salta corto porque en el Reverso las islas están a ~1,6 u (decisión de esta alfa).
- La nube del Reverso se disipa como bruma sobre un relleno borroso (no hay ilustración del Reverso despejado); conviene pintarlo.
- Niveles 2 y 3 son vistas; falta Alzar/Anclar, marcas, pedestales, eco, red (Lobby + Relay), audio y A*. El Diario ya existe pero solo como cuaderno con 6 sellos (sin más recuerdos).
