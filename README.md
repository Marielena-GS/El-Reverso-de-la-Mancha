# El Reverso de la Mancha · versión alfa

Juego cooperativo en 2D para dos personas, hecho en **Unity 6**. Una gota de tinta parte un cuaderno de acuarela en dos caras:
**Numa** vive en el **Anverso** (la cara clara) y **Lumo** en el **Reverso** (la cara oscura). No pueden verse ni hablarse:
solo se comunican con **siete tarjetas mágicas**, y tienen que ayudarse para devolver el color al cuaderno.

> **Importante: esto es la alfa (un prototipo).** En el juego final cada persona jugará en **su propia computadora** y verá
> **solo su mundo**: Numa no ve lo de Lumo y Lumo no ve lo de Numa. Como la red todavía no está hecha, en esta alfa los dos
> mundos se muestran a la vez en **una sola pantalla dividida** (izquierda Numa, derecha Lumo). Las teclas **U / I / O**
> permiten ver lo que vería cada computadora por separado.

---

## Índice
1. [Novedades de esta versión](#1-novedades-de-esta-versión)
2. [Cómo abrir y ejecutar en Unity](#2-cómo-abrir-y-ejecutar-en-unity)
3. [Cómo sacar el ejecutable (.exe)](#3-cómo-sacar-el-ejecutable-exe)
4. [Recorrido del juego](#4-recorrido-del-juego)
5. [Controles](#5-controles)
6. [Las siete tarjetas](#6-las-siete-tarjetas)
7. [Cómo se juega el Nivel 1](#7-cómo-se-juega-el-nivel-1)
8. [Accesibilidad](#8-accesibilidad)
9. [Guardado de la partida](#9-guardado-de-la-partida)
10. [Estructura del proyecto](#10-estructura-del-proyecto)
11. [Sistemas técnicos](#11-sistemas-técnicos)
12. [Git: ramas y etiqueta](#12-git-ramas-y-etiqueta)
13. [Qué falta (límites de la alfa)](#13-qué-falta-límites-de-la-alfa)
14. [Problemas frecuentes](#14-problemas-frecuentes)

---

## 1. Novedades de esta versión

### Lo último que se hizo
**Regresar con el compañero (niveles 2 y 3, 1 jugador)**
- **Ida y vuelta:** si te regresas, el compañero regresa contigo, juegues con Numa o con Lumo. Lo ya resuelto se conserva.
- **Los puentes sostenidos se siguen cerrando al soltar.** Si vuelves a sostener uno, el compañero lo cruza hacia el otro lado:
  así puede volver a pisar lo que le faltó. También te sostiene el tuyo cuando quieres regresar.
- **Si vas rápido:** el compañero corre para alcanzarte y, si queda muy lejos, aparece cerca entre destellos (nunca al otro lado
  de un puente cerrado).
- **Túnel del Nivel 2:** si las marcas se reinician, los dos primeros pasos siguen abiertos para poder volver a la primera.

**Puentes del escenario, espejos y personajes limpios**
- **Puentes originales:** en el Nivel 3 se ve el puente pintado del escenario al apartarse las nubes, sin tablas encima. Al
  **Puente de los Dos Mundos** (Nivel 2) le llegan volando solo las tablas que le faltan, recortadas del mismo dibujo.
- **Espejos de Numa** fuera del arco de la cueva: el pilar ya no tapa el primero.
- **Arcos del túnel (Nivel 2):** Numa y Lumo salen por dentro del arco, detrás de la piedra y de las raíces.
- **Charcos y zarzas (Nivel 3):** quien toca la tinta vuelve antes del charco, con sitio para saltarlo; ya no puede quedarse
  reapareciendo dentro.
- **Soplar:** Lumo ya no lleva borde blanco ni sombra pegada; Numa, tampoco la sombra.
- **Fantasmitas:** en 1 jugador, el compañero Lumo camina hasta el fantasmita para espantarlo.

**Lo que dice el GDD, en el juego, y proyecto limpio**
- **Dos fantasmitas en el Nivel 3:** viven en el Reverso, junto al eco del color, y roban el símbolo de un pedestal: queda
  vacío en los dos mundos unos segundos. Lumo los ahuyenta con **Enter** estando cerca o con la tarjeta de ese mismo símbolo.
  En 1 jugador, el compañero Lumo también los espanta. El ajuste **Sin peligros** los quita.
- **Cada sello da una ayuda** desde que se recoge, sin resolver nada por ti. En el diario (**G** / **K**) se ven las ganadas:
  Hoja (dice cuál es el siguiente paso), Estrella (recuerda el protocolo de las tarjetas), Gota (atlas de siluetas),
  Espiral (la cola guarda 5 tarjetas), Flor (anota los símbolos del eco) y Mancha (el eco se repite sin pausa larga).
- **El sello Mancha** está ahora en la galería del Reverso, antes del eco, para que su ayuda sirva.
- **Limpieza:** fuera los dibujos, scripts y funciones que nada usaba; la carpeta de sonido se llama `Audio` también en Git.

**Elige con quién juegas en pareja, personajes que caminan y letreros de pergamino**
- **2 jugadores, tú eliges:** al escoger "2 jugadores" se elige a Numa o a Lumo, y el otro personaje le queda al compañero.
  Se puede cambiar con ← → o con un clic en el otro círculo hasta crear la sala. El código guarda la elección: quien se une
  con él recibe siempre el personaje libre.
- **Caminan de verdad:** Numa y Lumo dan pasos (8 poses cada uno) que avanzan según lo que recorren, con los pies en el suelo
  y su sombra debajo; ya no se deslizan.
- **Cuevas y huecos de los niveles 2 y 3:** los personajes pasan por detrás de los pilares y bordes de roca y se ven dentro
  de los arcos. Con el hongo **Gigante** no caben, así que mientras dura pasan por delante.
- **Sin franja blanca:** la cámara ya no se sale del dibujo en los extremos de los niveles 2 y 3.
- **Letreros:** el nombre del nivel, el objetivo y los avisos van en pergaminos que se ajustan al texto, sin cortarlo.
- **Placas de Lumo con su color** desde el principio; solo se apagan cuando un fantasma las mancha de tinta.
- **Tus teclas** usa el mismo fondo de la pausa, con título, nombres y botones de pergamino.

**Doble salto de Lumo, cuevas por dentro y compañeros con paciencia**
- **Doble salto:** en los niveles 2 y 3, Lumo puede volver a saltar en el aire, un poco más alto y con un destello,
  para subir a los salientes y pasar los obstáculos altos.
- **Cuevas del Nivel 3:** la roca alrededor de los arcos de la entrada de la cueva queda por delante de Numa y Lumo:
  pasan por detrás de los pilares y se les ve dentro del arco, en vez de caminar por encima del dibujo.
- **Compañeros con paciencia:** al llegar a donde deben esperar se quedan quietos (ya no van y vienen por pasitos).
  Si intentan avanzar y no se mueven, primero prueban a saltar y, a los 3 segundos, la magia del cuaderno los pasa
  con destellos al otro lado del obstáculo.
- **Tus teclas con el teclado:** en Opciones se elige con ↑ ↓ ← →, Enter cambia la tecla marcada y Esc vuelve; los
  botones de abajo (Restablecer, Cambiar de personaje, Listo) son pastillas con borde dorado que brillan al elegirlas.

**Tus teclas y la luz de los espejos**
- **Teclas a tu gusto:** en un nivel, Esc → **Opciones (teclas y personaje)**. Se toca una acción y se pulsa la tecla
  nueva; si esa tecla ya la usaba otra acción, las dos se intercambian. En 1 jugador solo salen las teclas de quien
  juega (el compañero mágico no usa teclas); en pareja, las de los dos. **Restablecer** vuelve a las de siempre. Se
  guardan entre partidas, y el tutorial, la ayuda (H), las pistas que flotan sobre el personaje, los objetivos y la
  narrativa muestran siempre la tecla elegida. Esc, Tab, R, H, Supr y 8/9/0 quedan reservadas para el juego.
- **Luz de los espejos:** en la cueva del Nivel 3 se ve el rayo que sale del nicho y rebota en cada espejo de Numa;
  al girarlo con su tecla el rayo barre el aire, y cuando apunta bien brilla y enciende su runa.
- **Sellos:** los compañeros mágicos recogen los sellos de su mundo al pasar cerca, aunque estén ocupados.
- **Bruma de las uniones** más suave y del tono del dibujo, sin manchas blancas.

**Uniones con bruma mágica y letreros en la cinta**
- En la unión de dos ilustraciones ya no aparece el dibujo doble ni Numa se esconde de la nada: una bruma de papel
  (azul de noche en el Reverso) respira sobre la unión, con motas de luz doradas o turquesa que suben, y queda por
  detrás de los personajes.
- El nivel ("Nivel 2 · 1 jugador") y el objetivo del momento van en la misma cinta de papel que el nombre del nivel al
  empezar; la cinta se estira por el centro, conserva sus puntas y la letra se achica para caber.

**Nivel 3 en 1 jugador: el compañero mágico ya no se queda quieto**
- Cuando Numa mantiene **F** en una silueta, el compañero Lumo cruza solo la plataforma que se abre (antes esperaba
  a que Numa avanzara y, al soltar F, la plataforma se cerraba). Lo mismo al revés: si juegas con Lumo y te anclas,
  el compañero Numa cruza el puente.
- El compañero salta charcos de tinta y zarzas justo al borde, sube los escalones altos, espera a que caiga la gota
  de tinta antes de pasar y, al final, entra en su puerta cuando tú llegas a la tuya.
- En las rampas la gravedad ya no arrastra al personaje hacia atrás (incluso con el hongo Lento).
- Una prueba automática juega el Nivel 3 entero en 1 jugador con Numa (siluetas, eco del color, espejos y prisma,
  puertas) y el nivel se completa.

**Niveles 2 y 3 más pulidos y con más magia**
- **Sin trabarse:** el hongo GIGANTE agranda solo el dibujo, no el cuerpo que choca, así ya no se atasca en cuevas y
  escaleras. En las rampas el personaje mira también el suelo de delante y sube sin frenarse. Al tropezar vuelve
  un paso atrás con un destello, en vez de aparecer lejos de golpe. Hay una prueba automática que recorre los dos niveles.
- **Interruptores nuevos:** placas de piedra con su símbolo (`Objetos/placa_circulo|estrella|espiral_off/on`): apagadas
  hasta que Lumo se ancla, entonces se encienden con su color.
- **Huecos que se ven:** donde se cae al túnel hay una boca de tinta negra con su sombra hacia abajo (`Trampas/hueco_tinta`).
- **Siluetas mágicas:** las siluetas de ALZAR son grises y respiran con un brillo suave; con Numa cerca laten más fuerte
  y al mantener F se encienden en dorado con destellos. La marca baja de Lumo también es gris en el Anverso.
- **Nada flota:** los espejos de Numa están sobre un pie de madera y los del Reverso cuelgan de cadenas del techo; la
  barrera de zarzas de la cueva conserva su forma (ya no está estirada).
- **Uniones sin cortes:** entre una ilustración y la siguiente hay un fundido suave de las dos, alineado en altura, cubierto
  por una bruma de papel que respira, con motas de luz que suben (`BrumaMagica`). Nada de la unión pasa por delante de los
  personajes: Numa y Lumo ya no se esconden donde no hay cueva.
- **El soplo se ve:** al soplar sale un orbe de luz (Numa) o de agua (Lumo), y Lumo suelta un torbellino si ahuyenta a un
  bicho. El compañero mágico también sopla cuando un bicho se le acerca.
- **Bichos sin parpadeos:** el erizo se apaga y se enciende poco a poco, y los bichos ahuyentados se desvanecen y vuelven
  con destellos.
- **Pausa y salida:** el título PAUSA es más pequeño y sin el borde blanco, igual que los adornos dorados y las cintas; "¿Cerrar el cuaderno?" usa el mismo fondo de
  la pausa, apagado y grisáceo. El nombre de los niveles 2 y 3 sale en la misma cinta que el del Nivel 1, sin cortarse.

**Sala de espera nueva y viva**
- Ilustración nueva: el Anverso dorado (pagoda, faroles, grullas) a la izquierda y el Reverso turquesa (hongos, fantasmitas) a la derecha.
  Numa se para en el **círculo dorado** y Lumo en el **turquesa**.
- Todo se mueve: los faroles laten, hojas de papel vuelan con el viento, dos fantasmitas pasean por el cielo del Reverso,
  hay luciérnagas junto a los hongos y chispas que viajan por la cinta de luz entre los dos círculos.
- **¿Cómo quieren jugar?** se elige ahora en la sala (ya no al entrar al Nivel 1):
  - **1 jugador:** eliges a Numa o a Lumo pasando por su círculo; tu personaje entra caminando y el **compañero mágico** aparece en un remolino de luz en el otro círculo.
  - **2 jugadores:** eliges a Numa o a Lumo y creas una sala (el otro le queda a tu compañero), o te unes con un código y recibes el que está libre. Mientras falta el compañero, su personaje espera en el círculo
    con *"esperando…"*; cuando llega, aparece en un remolino y saluda por el chat. El micrófono y el chat solo salen en 2 jugadores.
  - **Tab** vuelve a elegir el modo. **¡Comenzar la aventura!** aparece cuando la sala está lista.
- La red todavía no existe: la llegada del compañero y sus respuestas en el chat las **simula** `SalaRed` (sección "simulación"). Al entrar al nivel,
  2 jugadores es pantalla partida en esta computadora. Cuando se agregue la red, solo cambia el interior de `SalaRed`.

**Hongos con magia, narrativa del Nivel 3 y micrófono de verdad**
- **Hongo del Eco:** al tomarlo salen destellos y un aura de color rodea al personaje. **Gigante:** crece con un rebote elástico hasta 2,5 veces y aplasta bichos (aura rosa).
  **Dorado:** brilla como oro líquido y es inmune a la tinta. **Lento:** se vuelve azul y va al 30 %. En el último segundo y medio el aura parpadea para avisar que se acaba.
- **Narrativa antes del Nivel 3:** seis páginas que cuentan la parte difícil y enseñan cómo se juega: la tinta seca sube como humo, un **torbellino** de hojas,
  el **eco de tres colores** (la tercera ronda al revés), el **Ojo Cósmico** que abre y cierra mientras su haz rebota en el espejo (C, Numa) y se parte en el prisma
  (Enter, Lumo) hasta encender tres runas, el **Guardián de Origami** que despierta con un estallido de luz y un **portal en espiral** que se traga la pantalla.
- **Micrófono:** ahora graba tu voz de verdad y las ondas crecen con el volumen. Si no hay micrófono conectado, avisa.

**Personajes limpios**
- Los dibujos de Numa y Lumo ya no tienen el halo claro, la sombra ni las chispitas pegadas alrededor: solo el personaje. Además todas las poses
  tienen el mismo tamaño que la de reposo (antes algunas, como celebrar o dudar, salían casi el doble de grandes).
- La sombra bajo los pies era una mancha blanca: ahora es un óvalo de tinta oscura y difuminada (se borraron `numa_sombra` y `lumo_sombra`).
- En la sala, antes de elegir el modo, en cada círculo solo se adivina una **silueta de tinta** con un resplandor y destellos que titilan;
  al elegir 1 o 2 jugadores, la silueta se llena de color con un brillo y aparecen Numa y Lumo. Los fantasmitas cruzan el cielo del Reverso en un flujo continuo.
- En la intro, las hojas que vuelan desde la puerta son los dibujos de hojas de papel del cuaderno.

**Nivel 2 sobre el dibujo**
- Se camina **por los caminos y puentes pintados**: el suelo sigue la ilustración (piedras, puentes colgantes, escaleras, el túnel y las plataformas
  entre cascadas del Reverso). Las siluetas que brillan en la roca son las marcas de verdad.
- Los puentes que Numa aún no puede cruzar están **tapados por nubes de tormenta**; al activar la marca, las nubes se apartan con destellos.
  Lumo salta entre las plataformas del Reverso y la magia le pone **plataformas de pigmento** cuando Numa alza su silueta.
- **Soplar:** Numa pulsa **S** y Lumo **Enter** para ahuyentar a la polilla o al piojito que tienen delante (sobre el personaje aparece la tecla cuando hay uno cerca).
- Como en el Nivel 1, **se juega sin color**: el mundo recupera el color solo al resolver el nivel (los fondos `esc_n2_a_gris` y `esc_n3g_a_gris` ahora son grises de verdad).
- Después del puente se **baja al túnel de abajo** (el de los arcos con rayos) y se cruza por dentro hasta la puerta, al fondo:
  Numa baja por detrás de la roca, que se dibuja delante de ella (`esc_pte_a_*_frente.png`), y Lumo salta a la losa; dentro del túnel
  la cámara se acerca y unas tablas cruzan la grieta del suelo.
- El **Puente de los Dos Mundos** se arma tabla por tabla (`Puente/puente_a0…4` y `puente_r0…2`, cada una llega volando) y se pisa en pendiente de orilla a orilla.
- Los **hongos** son más grandes y brillan; al comerlos sale un estallido de luz y un aviso con su poder (GIGANTE, DORADO o LENTO).
- El compañero del modo individual **salta solo** paredes y huecos pequeños para seguir las plataformas.
- **Objetivo del momento:** arriba al centro, con una estrellita, una frase corta dice qué hacer ahora (cambia al cumplir cada paso).
- **Nivel 3 sobre el dibujo:** ya no hay franja de suelo. Numa sube las escaleras y cruza los puentes colgantes de la galería; Lumo salta entre
  sus islas flotantes. Los puentes que se ganan con ayuda del otro están tapados por **nubes de tormenta** que se apartan (Lumo se ancla → puente
  de Numa; Numa mantiene **F** → puente de Lumo). Donde el dibujo no deja subir hay escaleras de piedra recortadas de la propia cueva
  (`Nivel3/escalera`) y un escalón de pigmento junto a la cascada.
- **Cueva del Ojo:** el prisma es el cristal pintado de la rueda (Lumo la gira con **Enter**), el Guardián es el de la ilustración (sus ojos se
  encienden al despertar) y su puente es el acordeón pintado, tapado por nubes hasta que despierta. Espejos, prisma y runas no estorban al caminar.
- **Eco del color:** cada acierto da un destello y un aviso (*"¡Bien! 1 de 2"*), y el objetivo de arriba dice quién ve los símbolos, quién pulsa
  y cuánto falta.
- **Personajes en rampas:** al caminar siguen la pendiente de escaleras y rampas, y no resbalan al quedarse quietos.
- **Nivel 2:** las uniones entre ilustraciones se funden (`Costuras/`) bajo una bruma mágica, el
  camino se hunde un poco en la piedra pintada y el Puente de los Dos Mundos solo rellena el tramo que falta, con las mismas tablas del dibujo.
- **Narrativa del Nivel 3:** sin Numa y Lumo flotando; la cámara se acerca a lo que cuenta cada página y la magia va sobre el dibujo
  (runas, Ojo, Guardián, grullas de papel), con el texto en un pergamino.

**Ajustes mágicos explicados**
- En la sala, los ajustes se abren con el botón **ajustes** de abajo a la izquierda (o al pulsar 8, 9 o 0); cada uno lleva una línea que dice para qué sirve, y al cambiarlo en un nivel sale un aviso.
- **Alto contraste** ahora sí cambia algo: un velo apaga el fondo y lo que se usa resalta.

**Personajes en su proporción**
- Unity reescalaba todas las imágenes a medidas de potencia de 2 (por ejemplo 133×148 → 128×128) y las deformaba.
  Ahora se importan a su tamaño real (`nPOTScale: 0`), así que Numa, Lumo y los demás dibujos ya no se ven alargados.

**Retratos de Numa y Lumo**
- Retratos grandes en acuarela (`Resources/Arte/Retratos/`), sin el halo blanco y con sus destellos, en la ayuda, la elección de personaje y la despedida al cerrar el cuaderno. Las tarjetas de 1 y 2 jugadores conservan sus dibujos de siempre.

**Imágenes más nítidas**
- Todas las imágenes PNG se importan **sin compresión y sin mipmaps**, y el color de su borde se extiende hacia lo transparente:
  ya no salen manchas ni un halo claro alrededor de los dibujos al escalarlos.
- En la ayuda (tecla **H**), Numa y Lumo salen a un tamaño que su dibujo aguanta, con un resplandor suave y flotando, en vez de estirados.
- En el título **PAUSA**, los huecos de las letras **A** ya no son blancos.
- El cambio de nivel vuelve al **remolino de antes** (`torbellino.jpg`): la ilustración gira y se acerca mientras Numa y Lumo dan vueltas hacia el centro.

**Enemigos según el nivel**
- **Nivel 2:** las **polillas** y los **piojitos** (escarabajos) están en el mundo de **Numa**, que lleva la tarea pesada; **Lumo descansa** (sin bichos ni fantasmitas) y solo hace su parte de las marcas.
  Con un hongo **Gigante**, Numa los aplasta.
- **Nivel 3:** los **dos** mundos tienen bichos y erizos eléctricos, y en el Reverso hay además dos fantasmitas: los dos trabajan duro.
- Los bichos tienen animación (aletean / corren) y su dibujo al ser derrotados (polilla golpeada, piojito aplastado). El compañero mágico los espanta al pasar, y espera a que el erizo se apague.

**Niveles 2 y 3 jugables**
- **Nivel 2 · El camino de las manchas:** exterior, túnel y Puente de los Dos Mundos. Numa ya puede caer (sin castigo) y usa **ALZAR (mantener F)**;
  el ancla de Lumo abre sus puentes. Polillas y piojitos en el mundo de Numa (no dañan: te hacen tropezar), un goteo de tinta y el **Hongo del Eco**
  (gigante, dorado o lento). Sellos Gota y Espiral.
- **Narrativa** entre el Nivel 2 y el 3: cuenta la parte difícil con torbellino, eco del color, Ojo Cósmico, Guardián y portal (Enter avanza, Esc la salta).
- **Nivel 3 · El eco del color:** puentes vivos, el eco del color y la cueva del **Ojo Cósmico**: Lumo gira el prisma, Numa gira los espejos
  (**C**) y triplica el haz (**F**); con las tres runas cargadas despierta el **Guardián de Origami**. Sellos Flor y Mancha.
- En 1 jugador, el compañero de estos niveles (AyudanteNiveles) hace su mitad de cada acertijo.
- **Dibujos nuevos** de Numa, Lumo y el fantasmita en todo el juego (también en las ventanas), 17 fondos nuevos y el arte de los niveles 2 y 3.

**Jugar solo o en pareja**
- En la sala se elige **1 jugador** o **2 jugadores** (ver arriba).
- En **1 jugador** se juega con **Numa** o con **Lumo** (con las mismas teclas de siempre) y un compañero mágico mueve al otro en su propio mundo.
  Dentro del nivel, **Tab** o el menú de pausa permiten cambiar de personaje.
- Lo que hace el compañero se ve en una **nube de sueño** arriba a la derecha (se oculta en los acertijos de la puerta).
- Los dos compañeros recogen su sello: Numa la **Hoja** y Lumo la **Estrella** (la magia la hace bajar hasta él).
- **2 jugadores** sigue siendo pantalla partida en la misma computadora, porque la red todavía no está hecha.

**Tutorial guiado dentro del nivel**
- Sale **siempre** al empezar, para cada personaje que maneja una persona. La tecla flota sobre el personaje con destellos y solo deja usar
  esa tecla (y las ya aprendidas). La primera vez que Lumo pisa un interruptor, la pista **Enter** espera a que se ancle.

**Pantalla más limpia y mágica**
- Arriba solo dice "Nivel 1" (y "1 jugador" en solitario). Las tarjetas se envían **solo con el anillo** (Q / L).
- Las tarjetas recibidas y enviadas vuelan sin cajas; la pausa tiene **icono** y un panel translúcido.
- **Esc** abre un **menú de pausa** (seguir jugando, empezar el nivel de nuevo, opciones (teclas y personaje), volver a la sala).

**Nivel 1 más largo: "La puerta que no existe"**
- La puerta pintada es solo un dibujo con la silueta de un círculo. Lumo debe anclarse en el **círculo** para que la magia reconstruya
  el **puente roto** (con vapor). Las puertas de verdad están en una cuarta isla.
- En el **último acertijo** se pueden elegir todas las tarjetas: hay que deducir cuál falta en las dos puertas.

**Narrativa e interfaz**
- La intro tiene magia en cada escena: lluvia, hojas de papel llevadas por el viento con humo, la estrella que late y el destello del cristal;
  al final el humo se abre y aparece la sala. Los efectos se quedan dentro del dibujo.
- Los botones de saltar la historia y salir del juego son solo la tecla **Esc**. Salir abre **¿Cerrar el cuaderno?**, con Numa y Lumo
  despidiéndose y humo al cerrar.
- El diario de sellos se ve durante el nivel con los sellos encontrados, y al terminar el nivel **pasa solo**.

### Teclas que cambiaron
| Antes | Ahora | Para qué |
|---|---|---|
| F4 | **8** | Movimiento suave |
| F5 | **9** | Alto contraste (el fondo se apaga y lo importante resalta) |
| F6 | **0** | Sin peligros |
| F1 / F2 / F3 | **U / I / O** | Vista dividida / solo Numa / solo Lumo |
| Shift derecho | **L** | Lumo abre el anillo de tarjetas |
| — | **Esc** | Saltar la historia · pausa en los niveles · salir del juego en la sala |

### Lo nuevo
- **Acertijo final del Nivel 1** (Francis Pulles): dos pruebas en las puertas, *la coincidencia* y *la ausencia*, resueltas con tarjetas por turnos. Pantalla de pergamino con luces, propuestas y cinta de turno (**¡Tu turno, Numa!**, **Lumo responde…**); el anillo se abre debajo, sin tapar la pregunta.
- **Sellos del Nivel 1:** cambian de sitio cada 10 s; en pantalla hay dos huecos vacíos que se llenan al encontrarlos. El diario pega **solo los sellos encontrados** y cada aventura empieza con el cuaderno vacío.
- **Intro animada:** la narración se escribe letra a letra dentro de las cintas de cada ilustración y avanza sola. **Esc** la salta.
- **Sala de espera como tutorial guiado:** bienvenida → hay que pulsar **H** para seguir → seis páginas de *cómo se juega* → elegir 1 o 2 jugadores → comenzar. La ilustración ocupa toda la pantalla.
- **Nueva página "Las siete tarjetas"** en el tutorial, con cada tarjeta y su nombre.
- **Anillo de tarjetas** que se abre en el centro de la pantalla de cada jugador y vuelve a su sitio al enviar. La tarjeta elegida da un saltito al cambiarla.
- **Respuesta visible al enviar:** la tarjeta salta, brilla, aparece **¡Enviaste _estrella_!** (en negrita) y sale volando. Si hay que esperar, se avisa cuánto falta. La que llega dice **¡Nueva!**.
- **Remolino** con Numa y Lumo dando vueltas hacia el centro (entre niveles y en el final).
- **Final nuevo:** a pantalla completa y automático, el remolino se vuelve negro, aparece **"Fin"** y vuelve al menú. Ya no hay pantalla de créditos.
- **Aviso del fantasmita** más grande y centrado.
- **Estilo mágico en toda la interfaz:** letra de fantasía *Almendra*, paneles de tinta de noche con borde dorado, pergaminos y teclas de papel.
- **Corrección del compañero (modo individual):** después de anclarse en la estrella no respondía a la espiral porque intentaba caminar sin soltarse. Ahora se suelta y va al nuevo interruptor. Además, las tarjetas que llegaban mientras se anclaba o pedía ayuda ya no se pierden.
- **Compañero más fiable** (con Pamela Fernández): lee las tarjetas en 0,5 s y salta bien el hueco y el charco, así que la espiral y el Avanza funcionan **al primer envío**. Si cae o tropieza, recalcula la ruta. También resuelve el acertijo de las puertas. Comprobado con partidas simuladas completas.
- **Audio** (Pamela Fernández): música del cuento en la intro, la sala y el final; música de juego en los niveles; efectos al enviar tarjetas, saltar, recoger sellos, pisar el charco y completar un nivel.

---

## 2. Cómo abrir y ejecutar en Unity

**Requisitos:** Unity **6000.6.11f1** (Unity 6) instalado desde Unity Hub.

1. En Unity Hub: **Add → Add project from disk** y elige esta carpeta (`ElReverso_Proyecto`).
2. Abre la escena `Assets/ElReverso/Scenes/Alfa.unity` (ya está en la lista de escenas del juego).
3. En la ventana **Game**, elige la relación de aspecto **16:9** o **1920×1080** (las ilustraciones están hechas para esa forma).
4. Pulsa **Play**. No hay que crear nada: `Arranque.cs` arma todo el juego por código.

Funciona con el **Input System nuevo** o con el **antiguo**. Las capas `Anverso` (6) y `Reverso` (7) ya vienen configuradas, así
que cada cámara dibuja solo su mundo.

**Para llevarlo a otro proyecto:** crea un proyecto Unity 6 con la plantilla *Universal 2D*, copia la carpeta
`Assets/ElReverso` completa (con `Scripts`, `Resources/Arte`, `Resources/Fuentes` y `Scenes`) y abre `Alfa.unity`.

---

## 3. Cómo sacar el ejecutable (.exe)

El proyecto ya está preparado: soporte de Windows instalado, escena `Alfa.unity` en la lista y resolución 1920×1080 a pantalla completa.

1. Guarda la escena (**Ctrl+S**).
2. Menú **File → Build Profiles** (en Unity 6 se llama así; antes era *Build Settings*).
3. Elige **Windows** a la izquierda y, si hace falta, pulsa **Switch Platform**.
4. Comprueba que en **Scene List** esté marcada `Assets/ElReverso/Scenes/Alfa.unity`.
5. *(Opcional)* En **Player Settings…** pon **Company Name** (el equipo) y **Product Name** (`El Reverso de la Mancha`), que será el nombre del `.exe`.
6. Pulsa **Build** y elige una **carpeta vacía** (por ejemplo `Desktop\ElReverso_Build`).

Se genera:
```
El Reverso de la Mancha.exe        ← se abre con doble clic
El Reverso de la Mancha_Data\      ← imágenes, letra y escena
MonoBleedingEdge\
UnityPlayer.dll
UnityCrashHandler64.exe
```

- **El `.exe` solo no funciona:** necesita todo lo que está a su lado. Para compartirlo, **comprime la carpeta entera en un .zip**.
- **Para salir:** **Esc** en la sala de espera (o su botón, arriba a la izquierda) y **Cerrar el cuaderno**. Guarda y cierra.
- Si Windows dice *"Windows protegió tu PC"*: **Más información → Ejecutar de todas formas** (pasa con cualquier `.exe` sin firma).
- Para probarlo en ventana: en *Player Settings*, cambia *Fullscreen Mode* a **Windowed**.

---

## 4. Recorrido del juego

```
Intro → Sala de espera (tutorial) → Nivel 1 (jugable) → Diario → remolino
      → Nivel 2 → Diario → remolino → Narrativa → Nivel 3 → Diario → Final → Sala de espera
```

| Pantalla | Qué pasa |
|---|---|
| **Intro** | Cuatro viñetas que avanzan solas. La narración se escribe letra a letra **dentro de las cintas** de cada ilustración, con polvo mágico y fundidos, y la magia de cada escena: lluvia que cae, humo y hojas que vuelan desde la puerta, la estrella de Lumo que late y suelta destellos, y la luz del cristal que al final estalla en nubes de humo; la sala de espera aparece cuando el humo se abre. Enter, espacio o clic la aceleran. El botón **Esc** (arriba a la derecha) o la tecla **Esc** la saltan. |
| **Sala de espera** | Ilustración animada: Numa en el **círculo dorado** y Lumo en el **turquesa**. Primero el tutorial: **1)** bienvenida; **2)** *"Pulsa **H** para aprender a jugar"*; **3)** seis páginas de *cómo se juega*; **4)** **¿Cómo quieren jugar?** arriba al centro; abajo a la izquierda, dos botones pequeños: **ajustes** (abre el pergamino de ajustes mágicos 8 / 9 / 0) y **H cómo se juega**. Los nombres de Numa y Lumo van encima de cada uno. **1 jugador:** eliges a Numa o a Lumo en su círculo y el compañero mágico aparece en el otro. **2 jugadores:** botones de la **sala en red** (Código de sala, Ingresar código + Unirse, Crear sala, Invitar amigo), **micrófono** y **chat** arriba a la derecha; el compañero llega en un remolino. Con la sala lista, **Enter ¡Comenzar la aventura!** **Tab** cambia de modo; el botón **Esc** (arriba a la izquierda) sale. |
| **Nivel 1 · La puerta que no existe** | Totalmente jugable (ver [sección 7](#7-cómo-se-juega-el-nivel-1)). Tras cruzar los puentes, ambos personajes llegan a sus puertas y resuelven dos acertijos de tarjetas (coincidencia y ausencia). Al encender las dos luces vuelve el color: **Enter** pega los sellos en el diario, **R** repite. |
| **Nivel 2 · El camino de las manchas** | Jugable: exterior, túnel y Puente de los Dos Mundos (ver [sección 7](#7-cómo-se-juega-el-nivel-1)). |
| **Narrativa** | Entre el Nivel 2 y el 3, seis páginas (8 s cada una): tinta que sube como humo, torbellino de hojas, el eco de tres colores, el Ojo Cósmico con su haz que rebota en el espejo y se parte en el prisma hasta encender tres runas, el Guardián de Origami que despierta y un portal en espiral que se traga la pantalla. Numa y Lumo caminan por separado. Enter avanza, Esc la salta. |
| **Nivel 3 · El eco del color** | Jugable: puentes vivos, eco del color y la cueva del Ojo Cósmico con el Guardián de Origami. |
| **Diario de recuerdos** | Al terminar cada nivel se abre el cuaderno y se pegan **solo los sellos encontrados** (uno del Anverso y otro del Reverso); los que faltan quedan vacíos y dicen *sin encontrar*. Pasa solo a los pocos segundos. Cada aventura empieza con el cuaderno vacío. Durante un nivel se abre con **G** / **K** y muestra las ayudas de los sellos ganados. |
| **Remolino** | Transición entre niveles (3,2 s): la ilustración del torbellino gira y se acerca mientras **Numa y Lumo dan vueltas** hacia el centro. Con *Movimiento suave* es un fundido. |
| **Final** | Avanza solo y a pantalla completa: el jardín con color → *"Eran la misma mancha"* → el diario con los sellos reunidos (dice cuántos de 6 se encontraron) → el **remolino con Numa y Lumo se vuelve negro** → **"Fin"** → vuelve a la sala de espera. |

### Qué hace Esc en cada pantalla
| Pantalla | Esc |
|---|---|
| Intro | Salta la historia y va a la sala de espera |
| Sala de espera | Abre *"¿Cerrar el cuaderno?"* (Cerrar el cuaderno / Seguir jugando) |
| Niveles 1, 2 y 3 | Abre el **menú de pausa** (seguir jugando, empezar el nivel de nuevo, opciones (teclas y personaje), volver a la sala). Los sellos no se pierden. |

---

## 5. Controles

Todo se juega con teclado; el ratón sirve para avanzar pantallas y pulsar los botones. En el juego, cada tecla aparece
**dibujada** junto a lo que hace. Estas son las teclas de siempre: se pueden cambiar en **Esc → Opciones (teclas y personaje)**.

### Numa (Anverso, mitad izquierda)
| Tecla | Qué hace |
|---|---|
| **A / D** | Caminar a la izquierda / derecha |
| **Q** (mantener) | Abre el **anillo de tarjetas** en el centro de su pantalla |
| **A / D** (con el anillo abierto) | Elegir la tarjeta |
| **Q** (soltar) | Enviar la tarjeta elegida a Lumo |
| **F** (mantener) | **ALZAR** (niveles 2 y 3): levanta plataformas y raíces para Lumo, sostiene el nicho del puente y pulsa los pedestales |
| **S** | **Soplar** (niveles 2 y 3): ahuyenta a la polilla o al piojito que Numa tiene delante |
| **C** | Girar 45° el espejo del Anverso que tiene cerca (Nivel 3) |
| **G** | Abrir o cerrar el diario de recuerdos (pausa el juego) |
| — | Numa **no salta**: cruza por los puentes que aparecen. En los niveles 2 y 3 puede caer en un hueco y vuelve al último suelo seguro, sin castigo |

### Lumo (Reverso, mitad derecha)
| Tecla | Qué hace |
|---|---|
| **← / →** | Caminar a la izquierda / derecha |
| **↑** | Saltar (mantener = salto más alto; soltar pronto = salto corto). En los niveles 2 y 3, otra vez en el aire = **doble salto** |
| **Enter** (o E) | Anclarse o soltarse de un interruptor o anillo · girar el prisma (Nivel 3) · **soplar** para ahuyentar al fantasmita o a un bicho cercano |
| **L** (mantener) | Abre el **anillo de tarjetas** en el centro de su pantalla |
| **← / →** (con el anillo abierto) | Elegir la tarjeta |
| **L** (soltar) | Enviar la tarjeta elegida a Numa |
| **K** | Abrir o cerrar el diario de recuerdos (pausa el juego) |

> **Tutorial guiado:** al empezar cada aventura, cada personaje que controla una persona aprende sus teclas paso a paso
> (la tecla aparece flotando sobre el personaje, con destellos, y espera a que se pulse). Al terminarlo la pantalla queda limpia: arriba solo
> el nivel (y "1 jugador" en el modo individual). Sobre un interruptor, a Lumo le aparece flotando la tecla Enter.
> Sale **siempre** al empezar cada aventura, en 1 o 2 jugadores, y es estricto: solo deja usar la tecla que está enseñando (R y Tab esperan a que termine). La primera vez que Lumo pisa un interruptor, la pista **Enter** espera a que se ancle.

### Generales
| Tecla | Qué hace |
|---|---|
| **Esc** | Saltar la historia · salir del juego en la sala · en los niveles abre el **menú de pausa** (seguir jugando, empezar el nivel de nuevo, opciones (teclas y personaje), volver a la sala; se elige con ↑ ↓ o el ratón y Enter) |
| — | **¿Cómo quieren jugar?** se elige en la sala: **1 jugador** (Numa o Lumo) o **2 jugadores** (sala con código; al jugar, pantalla partida en esta misma computadora, cada uno con su tutorial). Aún no hay juego en red: la sala lo simula |
| **Tab** | En la sala: volver a elegir 1 o 2 jugadores. En el nivel: abre la ventana **Elige tu personaje**: Numa o Lumo (con A/D, ← → o el ratón; Enter para jugar, Esc para volver). La IA mueve al otro personaje. Si ya juegas solo, la ventana también ofrece **Jugar en pareja**. En solitario se usan los mismos controles de ese personaje y una **nube de sueño** arriba a la derecha muestra, solo como imagen, al compañero en su mundo (no durante el acertijo de las puertas) |
| **R** | Reiniciar el nivel (atajo; también está en el menú de pausa). Al empezar de nuevo se conserva el modo de 1 jugador |
| **U / I / O** | Vista: pantalla dividida / solo Numa / solo Lumo (lo que vería cada computadora) |
| **8 / 9 / 0** | Ajustes de accesibilidad (ver [sección 8](#8-accesibilidad)) |
| **Enter / Espacio / clic** | Avanzar en la intro, la sala, la narrativa y el diario |
| **H** | Abrir *cómo se juega* en la sala de espera (en las páginas: saltar al final) |
| **← / →** | En las páginas de *cómo se juega*: página anterior / siguiente |
| **Supr** | Partida nueva (en la sala de espera, en los ajustes) |
| **T** | Sala de espera: abrir o cerrar el chat (también con clic en el globo de mensajes) |
| **V** (mantener) | Sala de espera (2 jugadores): hablar por el micrófono; graba tu voz y las ondas siguen el volumen (clic en el micrófono lo deja abierto) |

### Botones que se pulsan con el ratón
| Botón | Dónde | Qué hace |
|---|---|---|
| **Esc** | Intro, arriba a la derecha | Salta la historia y va a la sala de espera |
| **Esc** | Sala de espera, arriba a la izquierda | Abre *¿Cerrar el cuaderno?*; si confirmas, guarda y cierra |
| **Cerrar el cuaderno / Seguir jugando** | Ventana de salir | Confirmar o cancelar |
| **Crear sala** | Sala de espera, arriba al centro | Crea el código de 6 letras de la sala (tú serás el personaje que elegiste) |
| **Copiar** (junto al código) | Panel *Código de sala* | Copia el código para compartirlo |
| **Ingresar código + Unirse** | Sala de espera | Clic en el campo, escribe el código y pulsa Unirse o Enter (entrarás con el personaje que quedó libre) |
| **Invitar amigo** | Sala de espera | Copia una invitación con el código de la sala |
| **Micrófono / globo de mensajes** | Sala de espera, arriba a la derecha | Abrir el micrófono / abrir el chat (Enter o el avión de papel envía) |

> **Sala en red:** la interfaz y la lógica ya funcionan como si hubiera red, pero la conexión todavía no existe: el código, los mensajes y el
> micrófono viven en esta computadora (el micrófono sí graba y mide tu voz) y la llegada del compañero, sus respuestas en el chat y el envío de la voz se simulan en `Scripts/Red/SalaRed.cs`.
> Cuando se agregue la red, solo cambia el interior de `SalaRed`; la sala ya usa esa API.

### Solo para pruebas y presentación
| Tecla | Qué hace |
|---|---|
| **F7** | Hace que el fantasmita ataque ya (para mostrarlo) |
| **F9** | Panel de desarrollo: últimos eventos, transiciones de las máquinas de estados, pools y ruta del guardado |

---

## 6. Las siete tarjetas

| # | Tarjeta |
|---|---|
| 1 | Círculo |
| 2 | Estrella |
| 3 | Espiral |
| 4 | Espera |
| 5 | Avanza |
| 6 | Listo |
| 7 | No entiendo |

Las tarjetas se envían **solo con el anillo** (Numa: Q + A/D · Lumo: L + ← →); no hay atajos directos.

- **Con el anillo:** mantén **Q** (Numa) o **L** (Lumo); el anillo vuela al centro de la pantalla y se oscurece un poco el fondo. Elige con A/D o ← →; la tarjeta elegida da un saltito. Al soltar se envía y el anillo vuelve a su sitio.
- **Al enviar:** la tarjeta salta y brilla en el centro, aparece **¡Enviaste _nombre de la tarjeta_!** (el nombre en negrita) y sale volando hacia el compañero (en solitario, se mete en su nube).
- **Espera entre tarjetas:** 2 segundos. Si se intenta antes, aparece *"Espera X s para enviar otra"*.
- **Al recibir:** la tarjeta llega volando (en solitario, sale de la nube del compañero) y queda flotando con un resplandor y su nombre; las anteriores quedan a su lado en abanico. Caduca a los 4 segundos.
- **Cola:** guarda 3 tarjetas (5 con el sello **Espiral**).
- **En el acertijo de las puertas del Nivel 1:** se envían tarjetas por turnos. Después de enviar una, no se puede enviar otra ni abrir el anillo hasta que responda el compañero.

---

## 7. Cómo se juega el Nivel 1

1. Numa avanza por el Anverso hasta un **hueco** marcado con un símbolo (estrella o espiral).
2. Numa le pide a Lumo ese símbolo **enviándole la tarjeta** correspondiente.
3. Lumo busca en el Reverso el **interruptor** con ese símbolo y se **ancla** en él (**Enter**).
4. Mientras Lumo sigue anclado, **aparece el puente** en el mundo de Numa.
5. En la tercera isla está **"la puerta que no existe"**: al tocarla, Numa descubre que es solo un dibujo. En ella está dibujada la **silueta de un círculo** (se vuelve rosa y late al tocarla): es la pista. Más allá hay un **puente roto**.
6. Numa le pide a Lumo el **círculo**. Lumo se ancla en el interruptor del círculo y, mientras sigue anclado, **la magia del cuaderno reconstruye el puente** pieza por pieza (unos 3 s; si se suelta, lo hecho no se pierde), mientras sube vapor mágico del hueco y del interruptor. Una vez construido **ya no desaparece**, y la niebla del Reverso se abre para que Lumo pueda pasar.
7. El nivel continúa con una **cuarta isla** (el cuaderno sigue, en espejo). Cuando Numa llega a la **puerta de verdad**, le envía **Avanza** a Lumo para que vaya a su propia puerta, en su cuarta isla, al otro lado de la niebla. Cuando ambos están en sus puertas, comienza el acertijo final: cada puerta muestra tres tarjetas diferentes y dos luces apagadas.
8. **Primera prueba (la coincidencia):** hay una sola tarjeta que aparece en ambas puertas. Cada jugador ve únicamente sus tres tarjetas y debe comunicarse con el compañero para encontrar la coincidencia. Al acertar, se enciende la primera luz.
9. **Segunda prueba (la ausencia):** aparecen otras tres tarjetas por puerta, sin ninguna coincidencia entre ellas. De las siete tarjetas del juego, seis están repartidas entre Numa y Lumo; deben descubrir cuál falta en las dos puertas. Al acertar, se enciende la segunda luz.
10. Con las dos luces encendidas, se abren las puertas, la nube se disipa, vuelve el color y se recupera un fragmento de pigmento.

**Cómo resolver las pruebas:** primero, cada jugador propone una tarjeta mediante el anillo. Las siete tarjetas pueden ser respuestas, incluso **Listo** y **No entiendo**. El envío queda bloqueado hasta que el compañero responda. Cuando ambos han propuesto, se pasa a la confirmación: **Listo** confirma y **No entiendo** permite volver a intercambiar propuestas. Los dos deben confirmar la respuesta correcta para encender la luz. Si se equivocan o rechazan una propuesta, se mantienen las pistas y las luces obtenidas; pueden intentarlo de nuevo sin límite de tiempo ni penalización. Las combinaciones se generan al azar con una única solución por prueba. Durante el acertijo los personajes no se desplazan y el fantasmita no interviene.

**La pantalla del acertijo:** un pergamino arriba muestra la prueba y su pregunta, las dos luces (*coincidencia* y *ausencia*), tus tres tarjetas y los huecos de propuesta (**Tú** y el compañero). La cinta de abajo dice de quién es el turno (**¡Tu turno, Numa!**, **Lumo responde…**, **¿Confirmas la respuesta?**) con las teclas que toca usar. El anillo de tarjetas se abre **debajo del pergamino**, sin tapar la pregunta.

**El fantasmita saboteador** vive solo en el Reverso. Si se acerca al interruptor, Lumo ve un aviso grande en el centro de su
pantalla. Se ahuyenta con **Enter** (o E) estando cerca o **enviándole una tarjeta**. No hay vidas: como mucho se pierde un momento de progreso.

**Modo individual (1 jugador):** se elige jugar con Numa o con Lumo y el compañero (BotNuma o CompaneroBot) mueve al otro en su mundo; se le ve en la nube de sueño. Si juegas con Numa, el compañero Lumo solo "oye" las tarjetas que le envías:
- **Estrella / Espiral / Círculo** → va al interruptor de ese símbolo (calcula la ruta con A\*, salta huecos y charcos) y se ancla; al llegar responde **Avanza**. Si estaba anclado en otro interruptor, primero se suelta.
- Durante el recorrido, **Espera / Avanza** → se queda como está · **Listo** → se suelta · **No entiendo** → repite su tarjeta de aviso. Al llegar Numa a la puerta, **Avanza** hace que Lumo se suelte y vaya a su propia puerta mediante A\*.
- Si no encuentra camino responde **No entiendo**; si pasan 20 s sin respuesta, vuelve a enviar **Avanza**.
- También ahuyenta solo al fantasmita si se acerca mientras está anclado.
- En las dos pruebas de las puertas, espera la primera propuesta de Numa, compara las tarjetas recibidas con sus propias pistas, propone alternativas y confirma o rechaza por turnos. No consulta las pistas privadas de Numa ni la solución del acertijo.

**Obstáculos:** una plataforma de luz que se mueve y lleva a Lumo, y un **charco de tinta**: si Lumo lo pisa, tropieza
0,6 segundos y reaparece en un punto seguro, sin perder nada. Cada mundo tiene un **sello coleccionable** (la Hoja en el Anverso
y la Estrella en el Reverso) que luego se pega en el diario. Los dos sellos del Nivel 1 cambian de lugar cada 10 segundos mientras no se hayan recogido, entre tres posiciones predefinidas, con un aviso visual suave antes del cambio. Son opcionales y no desaparecen definitivamente; una vez recogidos, dejan de moverse. Abajo a la derecha de cada pantalla hay dos **huecos de sello vacíos** que se llenan, con un destello, al encontrar cada uno. El cambio de posición se suspende durante el acertijo.


### Niveles 2 y 3
- **Nivel 2 · El camino de las manchas:** Numa ve la **silueta** de cada marca (alta = la levanta Numa con **ALZAR**, baja = la abre Lumo anclándose) y Lumo ve el **orden** 1, 2, 3: tienen que contárselo con tarjetas. En el túnel la cámara se acerca y el techo se aclara; cada marca acertada abre un puente y una raíz. Al final, el **Puente de los Dos Mundos**: Lumo en el anillo y Numa sosteniendo el nicho (**F**), a la vez, despliegan el puente acordeón. Aquí la tarea pesada es de **Numa**: polillas y piojitos (que no hacen daño, te hacen tropezar) y un goteo de tinta están en su mundo, y los hongos **Gigante** le dejan aplastarlos. **Lumo descansa**: sin bichos ni fantasmitas, solo hace su parte de las marcas. Sellos: Gota y Espiral.
- **Nivel 3 · El eco del color:** se recorre la galería y la cueva pintadas. Puentes vivos bajo nubes (Lumo se ancla y Numa mantiene **F**) y, al fondo de la galería, el **eco del color** en tres rondas (la tercera, invertida). Después, la cueva del **Ojo Cósmico**: el Ojo se abre 7 s y se cierra 3 s; su haz rebota en espejos, se parte en el prisma y carga tres runas. Lumo gira el prisma (**Enter**), Numa gira los espejos (**C**) y triplica el haz (**F**). Con las tres runas cargadas despierta el **Guardián de Origami**, que abre la Puerta Rúnica y el Portal del Vórtice. Aquí **los dos** trabajan duro: hay bichos y erizos eléctricos en ambos mundos y dos **fantasmitas** en el Reverso que roban el símbolo de un pedestal del eco: su sitio queda vacío unos segundos en los dos mundos, y Lumo los ahuyenta con **Enter** o con la tarjeta de ese símbolo. Sellos: Flor y Mancha.
- En **1 jugador**, el compañero de estos niveles (**AyudanteNiveles**) te sigue hacia adelante y hacia atrás, y hace su mitad de cada acertijo cuando tú llegas a la tuya; en el eco del color se guía por tus tarjetas. Nunca resuelve el nivel solo.

### Ayudas de los sellos
| Sello | Dónde está | Ayuda desde que se recoge |
|---|---|---|
| Hoja | Nivel 1, Anverso | El diario dice cuál es el siguiente paso |
| Estrella | Nivel 1, Reverso | El diario recuerda el protocolo: pedir, confirmar, esperar y avisar |
| Gota | Nivel 2, Anverso | El diario guarda las siluetas encontradas y quién usa cada una |
| Espiral | Nivel 2, Reverso | La cola guarda 5 tarjetas en vez de 3 |
| Flor | Nivel 3, Anverso | El diario anota los símbolos del eco que ya se vieron |
| Mancha | Nivel 3, Reverso | El eco se repite sin la pausa larga |

---

## 8. Accesibilidad

| Tecla | Ajuste | Qué cambia |
|---|---|---|
| **8** | Movimiento suave | Sin zoom, giros, polvo ni destellos; el remolino es un fundido y las animaciones son casi instantáneas |
| **9** | Alto contraste | Un velo apaga el fondo de cada mundo para que personajes, puentes, marcas y bichos resalten |
| **0** | Sin peligros | Quita los charcos de tinta, los fantasmitas y los tropiezos con los bichos |

Se pueden cambiar en cualquier momento. En la sala de espera aparecen con su estado (*sí / no*), en los niveles un
aviso explica cada cambio, y se guardan con la partida.

---

## 9. Guardado de la partida

- Se guarda **solo**: al completar un nivel, al pegar sellos, al cambiar un ajuste, al salir con el botón y al cerrar el juego.
- Al pulsar **¡Comenzar la aventura!** el cuaderno empieza vacío: los sellos guardados son los de la última aventura.
- Archivo JSON legible: `save.json` (más `save.bak` como copia de seguridad) en la carpeta de datos de Unity. En Windows:
  `%USERPROFILE%\AppData\LocalLow\<Company Name>\<Product Name>\`
  (ahora mismo: `DefaultCompany\ElReverso_Proyecto`; si cambias esos nombres en *Player Settings*, la carpeta cambia).
- **Escritura segura:** primero se escribe `save.tmp` y luego se reemplaza `save.json`; si `save.json` está dañado, se carga `save.bak`.
- **Versión 2** con migración: un archivo de una versión anterior se completa sin perder sellos ni ajustes.
- Se guarda: último nivel completado, los 6 sellos, los 3 ajustes, tiempo jugado, tropiezos, fantasmitas ahuyentados y fecha. Sin datos personales.
- Los errores del juego se anotan en `registro.txt`, en la misma carpeta.

---

## 10. Estructura del proyecto

```
Assets/ElReverso/
├── Scenes/Alfa.unity          Escena única (el juego se arma por código)
├── Resources/
│   ├── Audio/                 Música y efectos de sonido (.mp3)
│   ├── Arte/                  Ilustraciones y fondos (esc_*), tarjetas, sellos, diario; subcarpetas Personajes,
│   │                          Enemigos, Hongo, Nivel3, Objetos, Puente, Trampas, Narrativa, UI, Efectos y Sala
│   └── Fuentes/               Letra de fantasía Almendra (licencia OFL, Almendra-OFL.txt)
└── Scripts/
    ├── Arranque.cs            Punto de entrada: crea el juego al pulsar Play
    ├── PrototipoNivel1.cs     Flujo de pantallas, Nivel 1, sala de espera, tutorial guiado, tarjetas,
    │                          puertas, elección de modo y personaje, nube de sueño, remolino y final
    ├── PuzzlePuertaNivel1.cs  Acertijos de coincidencia y ausencia, turnos y validación
    ├── IntroHistoria.cs       Intro animada (narración en las cintas y efectos de cada viñeta)
    ├── Estilo.cs              Estilo visual: letra, paneles, pergaminos y teclas dibujadas
    ├── Personaje.cs           Movimiento y poses de Numa y Lumo (salto variable, coyote time, buffer)
    ├── Objetos.cs             Interruptores, puentes, puerta y nube
    ├── Diario.cs              Diario de recuerdos y animación de los sellos
    ├── Entrada.cs             Todas las teclas, con el Input System nuevo o el antiguo
    ├── Arte.cs                Paleta de colores y carga de imágenes
    ├── AI/                    BotNuma y CompaneroBot (compañeros del modo individual, FSM + A*)
    │                          y ShadowGhost (fantasmita saboteador, FSM de 5 estados)
    ├── Audio/                 AudioManager (música y efectos de Resources/Audio)
    ├── Gameplay/              ISabotageable, GhostDifficultyConfig, Entorno (plataforma móvil,
    │                          zona de peligro, sellos con posiciones alternativas, parallax)
    ├── Sala/                  Sala de espera: elección de 1 o 2 jugadores, personajes animados en sus círculos,
    │                          ambiente vivo, botones de sala, micrófono y chat
    ├── Red/                   SalaRed: modo, código de sala, compañero, mensajes y micrófono (simulados; punto donde se conectará la red)
    ├── Niveles/               Niveles 2 y 3: partes de PrototipoNivel1 (.Niveles, .Nivel2, .Nivel3,
    │                          .Narrativa, .Pausa, .Opciones, .Ayudas) y sus piezas (ALZAR, marcas, túnel, puente acordeón,
    │                          enemigos, hongo, espejos, prisma, runas, Ojo, Guardián, AyudanteNiveles)
    └── Core/                  Sistemas base reutilizables:
        ├── StateMachine.cs    Máquina de estados con tabla de transiciones (estado, evento) → estado
        ├── EventManager.cs    Eventos desacoplados (publicar / suscribirse)
        ├── Eventos.cs         Catálogo de todos los eventos del juego
        ├── SaveSystem.cs      Guardado y carga en JSON
        ├── GridPathfinder.cs  Búsqueda de rutas A* sobre rejilla
        ├── PoolService.cs     Object pooling de efectos visuales
        └── Registro.cs        Registro de depuración (panel F9 y registro.txt)
```

**Dónde cambiar las cosas más comunes:**
| Quiero cambiar… | Dónde |
|---|---|
| Las frases de la intro | `IntroHistoria.cs`, arreglo `Escenas` |
| La velocidad de la narración | `IntroHistoria.cs`, `LetrasPorSegundo` y `Pausa()` |
| Las páginas de *cómo se juega* | `PrototipoNivel1.cs`, arreglo `Ayuda` |
| Las teclas | `Entrada.cs` |
| Las reglas y turnos del acertijo de las puertas | `PuzzlePuertaNivel1.cs` |
| Las posiciones de los sellos del Nivel 1 | `PrototipoNivel1.cs`, `CrearSello()` |
| Colores y letra de la interfaz | `Estilo.cs` |
| Duración de cada parte del final | `PrototipoNivel1.cs`, `DuracionFinal` |
| El tamaño de Numa y Lumo | `PrototipoNivel1.cs`, `AltoNuma` y `AltoLumo` |
| Los niveles 2 y 3 | `Scripts/Niveles/PrototipoNivel1.Nivel2.cs` y `.Nivel3.cs` |

---

## 11. Sistemas técnicos

- **Movimiento:** salto variable, *coyote time* (0,1 s), *buffer* de salto (0,15 s), gravedad propia y detección de suelo con `OverlapCircle`.
- **Cámara** con suavizado (lerp, k = 8) y **parallax de 3 capas** (bruma 0,2 · plano de juego 1,0 · raíces cercanas 1,3).
- **Máquinas de estados (FSM):** el fantasmita (*Patrullar → Acechar → Sabotear → Aturdido → Retirarse*) y el compañero (6 estados: *Siguiendo, Leyendo, Buscando, Anclado, Esperando, Ayudando*). Cada transición queda en el registro (F9).
- **A\*** del compañero sobre una rejilla de 0,25 unidades: caminar cuesta 1; saltar cuesta distancia + 2 y solo desde un borde. También permite que Lumo llegue a su puerta al final del Nivel 1.
- **Acertijos del Nivel 1:** `PuzzlePuertaNivel1.cs` genera las pistas, controla los turnos y las fases de propuesta y confirmación, valida las respuestas y registra las dos luces. `PrototipoNivel1.cs` integra las puertas, las tarjetas y la victoria; `CompaneroBot.cs` resuelve las pruebas con sus propias pistas y las propuestas de Numa. Se reutilizan las imágenes de las siete tarjetas y el sistema de comunicación existente.
- **EventManager** estático y genérico: los eventos son `struct` (sin basura de memoria); se suscribe en `OnEnable` y se desuscribe en `OnDisable`.
- **Object pooling** con `UnityEngine.Pool`: destellos, salpicaduras, tinta y fantasmitas se reutilizan, nunca se crean ni destruyen durante el nivel.
- **Guardado** en JSON con escritura segura, copia de respaldo y migración de versiones.
- **Audio:** `AudioManager` se crea al arrancar; cambia la música según la pantalla y reproduce efectos con `AudioManager.Efecto("nombre")`.
- **Interfaz** dibujada con IMGUI: letra *Almendra*, paneles de tinta de noche con borde dorado, pergaminos crema y teclas de papel (`Estilo.cs`). Las animaciones de la interfaz usan tiempo real, así que funcionan también con el juego en pausa.

---

## 12. Git: ramas y etiqueta

El repositorio usa `main` (versión estable), `develop` (integración) y ramas `feature/*` para cada parte. La alfa
está marcada con la etiqueta `v0.9-alpha`.

```
git clone <url-del-repositorio>
git checkout -b feature/<nombre> develop
```

## INTEGRANTES
- Marielena González
- Francis Pulles
- Pamela Fernández

---

## 13. Qué falta (límites de la alfa)

- **Red (Lobby + Relay):** falta que cada persona juegue en su computadora viendo solo su mundo. Hoy todo es una sola computadora con pantalla dividida.
- **Pruebas de los niveles 2 y 3:** falta probarlos con jugadores y ajustar la dificultad.
- **Animación:** Numa y Lumo son dibujos por pose, sin esqueleto (rig) de huesos. Faltan más animaciones de personajes.

---

## 14. Problemas frecuentes

| Problema | Solución |
|---|---|
| Errores rojos en la consola al abrir | Copia el mensaje exacto. El proyecto compila sin errores en Unity 6000.6.11. |
| Las ilustraciones se ven estiradas | En la ventana **Game**, elige **16:9** o **1920×1080** en lugar de *Free Aspect*. |
| La letra se ve normal, no de fantasía | Comprueba que exista `Assets/ElReverso/Resources/Fuentes/Almendra-Regular.ttf`. |
| Esc o las teclas no responden en el editor | Haz clic dentro de la ventana Game para que tenga el foco del teclado. |
| "Salir del juego" no cierra Unity | Es normal: en el editor solo detiene el modo Play. En el `.exe` sí cierra el juego. |
| El `.exe` no abre en otra computadora | Hay que copiar **toda la carpeta** del build (mejor en un .zip), no solo el `.exe`. |
| El compañero no responde a una tarjeta | Comprueba que esté activo el modo individual (**Tab**). Durante el recorrido envía Estrella, Espiral o Círculo para pedir un interruptor; al llegar a la puerta, envía **Avanza**. En el acertijo comprueba de quién es el turno y si estás en la fase de propuesta o confirmación. El compañero tarda un momento en responder. |
| Quiero empezar de cero | En la sala de espera, en los ajustes, pulsa **Supr**; o borra `save.json` y `save.bak` de la carpeta del guardado. |
