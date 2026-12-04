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
1. [Cómo abrir y ejecutar](#1-cómo-abrir-y-ejecutar)
2. [Recorrido del juego](#2-recorrido-del-juego)
3. [Controles](#3-controles)
4. [Las siete tarjetas](#4-las-siete-tarjetas)
5. [Cómo se juega el Nivel 1](#5-cómo-se-juega-el-nivel-1)
6. [Accesibilidad](#6-accesibilidad)
7. [Guardado de la partida](#7-guardado-de-la-partida)
8. [Estructura del proyecto](#8-estructura-del-proyecto)
9. [Sistemas técnicos](#9-sistemas-técnicos)
10. [Git: ramas y etiqueta](#10-git-ramas-y-etiqueta)
11. [Qué falta (límites de la alfa)](#11-qué-falta-límites-de-la-alfa)
12. [Problemas frecuentes](#12-problemas-frecuentes)

---

## 1. Cómo abrir y ejecutar

**Requisitos:** Unity **6000.6.11f1** (Unity 6) instalado desde Unity Hub.

1. En Unity Hub: **Add → Add project from disk** y elige esta carpeta (`ElReverso_Proyecto`).
2. Abre la escena `Assets/ElReverso/Scenes/Alfa.unity` (ya está en *Build Settings*).
3. En la ventana **Game**, elige la relación de aspecto **16:9** o **1920×1080** (las ilustraciones están hechas para esa forma).
4. Pulsa **Play**. No hay que crear nada: `Arranque.cs` arma todo el juego por código.

Funciona con el **Input System nuevo** o con el **antiguo**. Las capas `Anverso` (6) y `Reverso` (7) ya vienen configuradas, así
que cada cámara dibuja solo su mundo.

**Para llevarlo a otro proyecto:** crea un proyecto Unity 6 con la plantilla *Universal 2D*, copia la carpeta
`Assets/ElReverso` completa (con `Scripts`, `Resources/Arte`, `Resources/Fuentes` y `Scenes`) y abre `Alfa.unity`.

---

## 2. Recorrido del juego

```
Intro → Sala de espera (tutorial) → Nivel 1 (jugable) → Diario → remolino
      → Nivel 2 (vista) → Diario → remolino → Nivel 3 (vista) → Diario → Final → Sala de espera
```

| Pantalla | Qué pasa |
|---|---|
| **Intro** | Cuatro viñetas animadas que avanzan solas. La narración se escribe letra a letra **dentro de las cintas** de cada ilustración, con cámara lenta, polvo mágico y fundidos. Enter, espacio o clic solo la aceleran. El botón **Saltar historia** (arriba a la derecha) o **Esc** la saltan y llevan a la sala. |
| **Sala de espera** | Tutorial guiado, paso a paso: **1)** bienvenida; **2)** "Pulsa **H** para aprender a jugar" (no se puede seguir sin pulsarla); **3)** cinco páginas de *cómo se juega* (dos mundos, Numa, Lumo, las siete tarjetas, la misión); **4)** ajustes mágicos y botón **Enter ¡Comenzar la aventura!** |
| **Nivel 1 · La puerta que no existe** | Totalmente jugable (ver [sección 5](#5-cómo-se-juega-el-nivel-1)). Al llegar a la puerta vuelve el color: **Enter** pega los sellos en el diario, **R** repite. |
| **Diario de recuerdos** | Al terminar cada nivel se abre el cuaderno y se pegan dos sellos (uno del Anverso y otro del Reverso) con animación. Al terminar el Nivel 2, la cola de mensajes pasa de 3 a 5 tarjetas. |
| **Remolino** | Transición entre niveles: el cuaderno gira y **Numa y Lumo dan vueltas** hacia el centro. |
| **Niveles 2 y 3** | Vistas del escenario: el Anverso sin color, que se llena de color al marcar el desafío como resuelto (**Enter**). **D** muestra el boceto del desafío y **F** los fantasmitas del nivel. Su mecánica está *por implementar*. |
| **Final** | Avanza solo y a pantalla completa: el jardín con color → "Eran la misma mancha" → el diario completo (6 de 6 sellos) → el **remolino se vuelve negro** → **"Fin"** → vuelve a la sala de espera. |

En **cualquier nivel**, **Esc** pregunta *"¿Volver al menú?"*: **Enter** vuelve a la sala de espera y **Esc** sigue jugando.
Los sellos guardados no se pierden.

---

## 3. Controles

Todo se juega con teclado (y clic para avanzar pantallas). En el juego, cada tecla aparece **dibujada** junto a lo que hace.

### Numa (Anverso, mitad izquierda)
| Tecla | Qué hace |
|---|---|
| **A / D** | Caminar a la izquierda / derecha |
| **Q** (mantener) | Abre el **anillo de tarjetas** en el centro de su pantalla |
| **A / D** (con el anillo abierto) | Elegir la tarjeta |
| **Q** (soltar) | Enviar la tarjeta elegida a Lumo |
| **1 2 3 4 5 6 7** | Enviar directamente una tarjeta (ver [sección 4](#4-las-siete-tarjetas)) |
| **G** | Abrir o cerrar el diario de recuerdos (pausa el juego) |
| — | Numa **no salta**: cruza por los puentes que aparecen |

### Lumo (Reverso, mitad derecha)
| Tecla | Qué hace |
|---|---|
| **← / →** | Caminar a la izquierda / derecha |
| **↑** | Saltar (mantener = salto más alto; soltar pronto = salto corto) |
| **E** (o Enter) | Anclarse o soltarse de un interruptor · **ahuyentar al fantasmita** si está cerca |
| **L** (mantener) | Abre el **anillo de tarjetas** en el centro de su pantalla |
| **← / →** (con el anillo abierto) | Elegir la tarjeta |
| **L** (soltar) | Enviar la tarjeta elegida a Numa |
| **Z X C V B N M** | Enviar directamente una tarjeta |
| **K** | Abrir o cerrar el diario de recuerdos (pausa el juego) |

### Generales
| Tecla | Qué hace |
|---|---|
| **Esc** | En un nivel: volver al menú · en la sala de espera: **salir del juego** (siempre con confirmación) |
| **Tab** | Modo individual: un compañero controlado por la IA mueve a Lumo (ver abajo) |
| **R** | Reiniciar el nivel |
| **U / I / O** | Vista: pantalla dividida / solo Numa / solo Lumo (lo que vería cada computadora) |
| **8 / 9 / 0** | Ajustes de accesibilidad (ver [sección 6](#6-accesibilidad)) |
| **Enter / Espacio / clic** | Avanzar en intro, sala, diario y vistas |
| **H** | Abrir *cómo se juega* en la sala de espera |
| **Supr** | Partida nueva (solo en la sala de espera, en los ajustes) |
| **Botón "Salir del juego"** | Arriba a la izquierda de la sala de espera (también con el ratón). Guarda y cierra el juego. |

### Solo para pruebas y presentación
| Tecla | Qué hace |
|---|---|
| **F7** | Hace que el fantasmita ataque ya (para mostrarlo) |
| **F9** | Panel de desarrollo: últimos eventos, transiciones de las máquinas de estados, pools y ruta del guardado |
| **D / F** | En los niveles 2 y 3: boceto del desafío / fantasmitas del nivel |

---

## 4. Las siete tarjetas

| # | Tarjeta | Tecla de Numa | Tecla de Lumo |
|---|---|---|---|
| 1 | Círculo | 1 | Z |
| 2 | Estrella | 2 | X |
| 3 | Espiral | 3 | C |
| 4 | Espera | 4 | V |
| 5 | Avanza | 5 | B |
| 6 | Listo | 6 | N |
| 7 | No entiendo | 7 | M |

- **Al enviar**, la tarjeta salta y brilla en el centro, aparece **¡Enviaste _nombre de la tarjeta_!** (el nombre en negrita) y sale volando hacia el compañero.
- Después de enviar hay que **esperar 2 segundos** para la siguiente; si se intenta antes, aparece cuánto falta.
- **Al recibir**, la tarjeta llega arriba a la derecha con un salto y el aviso **"¡Nueva!"**. Las tarjetas recibidas caducan a los 15 segundos.
- La cola guarda 3 tarjetas (5 después de completar el Nivel 2).

---

## 5. Cómo se juega el Nivel 1

1. Numa avanza por el Anverso hasta un **hueco** marcado con un símbolo (estrella o espiral).
2. Numa le pide a Lumo ese símbolo **enviándole la tarjeta** correspondiente.
3. Lumo busca en el Reverso el **interruptor** con ese símbolo y se **ancla** en él (**E**).
4. Mientras Lumo sigue anclado, **aparece el puente** en el mundo de Numa.
5. Cuidado con el **señuelo del círculo**: es un interruptor que no abre ningún camino.
6. Cuando Numa llega a la **puerta**, la nube se disipa, vuelve el color y se recupera un fragmento de pigmento.

**El fantasmita saboteador** vive solo en el Reverso: si se acerca al interruptor, Lumo ve un aviso grande en el centro de su
pantalla. Se ahuyenta con **E** estando cerca o **enviándole una tarjeta**. No hay vidas: como mucho se pierde un momento de progreso.

**Modo individual (Tab):** el compañero hace de Lumo. Solo "oye" las tarjetas que Numa le envía:
- **Estrella / Espiral / Círculo** → va al interruptor de ese símbolo (calcula la ruta con A\*, salta huecos y charcos) y se ancla; al llegar responde **Avanza**. Si estaba anclado en otro interruptor, primero se suelta.
- **Espera / Avanza** → se queda como está · **Listo** → se suelta · **No entiendo** → repite su última tarjeta.
- Si no encuentra camino responde **No entiendo**; si pasan 20 s sin respuesta, vuelve a enviar **Avanza**.

**Obstáculos:** una plataforma de luz que se mueve y lleva a Lumo, y un **charco de tinta**: si Lumo lo pisa, tropieza
0,6 segundos y reaparece en un punto seguro, sin perder nada. Cada mundo tiene un **sello coleccionable** (la Hoja en el Anverso
y la Estrella en el Reverso) que luego se pega en el diario.

---

## 6. Accesibilidad

| Tecla | Ajuste | Qué cambia |
|---|---|---|
| **8** | Movimiento suave | Sin zoom, giros, polvo ni destellos; el remolino es un fundido y las animaciones son casi instantáneas |
| **9** | Alto contraste | Tarjetas con más contraste |
| **0** | Sin peligros | Quita los charcos de tinta y los fantasmitas |

Se pueden cambiar en cualquier momento. En la sala de espera aparecen con su estado (*sí / no*) y se guardan con la partida.

---

## 7. Guardado de la partida

- Se guarda **solo**: al completar un nivel, al pegar sellos, al cambiar un ajuste y al cerrar el juego.
- Archivo JSON legible: `save.json` (más `save.bak` como copia de seguridad), en la carpeta de datos de Unity. En Windows:
  `%USERPROFILE%\AppData\LocalLow\DefaultCompany\ElReverso_Proyecto\`
- **Escritura segura:** primero se escribe `save.tmp` y luego se reemplaza `save.json`; si `save.json` está dañado, se carga `save.bak`.
- **Versión 2** con migración: un archivo de una versión anterior se completa sin perder sellos ni ajustes.
- Se guarda: último nivel completado, los 6 sellos, los 3 ajustes, tiempo jugado, tropiezos, fantasmitas ahuyentados y fecha. Sin datos personales.
- Los errores del juego se anotan en `registro.txt`, en la misma carpeta.

---

## 8. Estructura del proyecto

```
Assets/ElReverso/
├── Scenes/Alfa.unity          Escena única (el juego se arma por código)
├── Resources/
│   ├── Arte/                  Ilustraciones, tarjetas, poses de Numa y Lumo, fantasmitas, diario
│   └── Fuentes/               Letra de fantasía Almendra (licencia OFL, Almendra-OFL.txt)
└── Scripts/
    ├── Arranque.cs            Punto de entrada: crea el juego al pulsar Play
    ├── PrototipoNivel1.cs     Flujo de pantallas, Nivel 1, sala de espera, final e interfaz
    ├── IntroHistoria.cs       Intro animada (narración en las cintas)
    ├── Estilo.cs              Estilo visual: letra, paneles, pergaminos y teclas dibujadas
    ├── Personaje.cs           Movimiento de Numa y Lumo (salto variable, coyote time, buffer)
    ├── Objetos.cs             Interruptores, puentes, puerta y nube
    ├── CompaneroBot.cs        Compañero del modo individual (FSM + A*)
    ├── Diario.cs              Diario de recuerdos y animación de los sellos
    ├── Entrada.cs             Todas las teclas, con el Input System nuevo o el antiguo
    ├── Arte.cs                Paleta de colores y carga de imágenes
    ├── AI/ShadowGhost.cs      Fantasmita saboteador (FSM de 5 estados)
    ├── Gameplay/              ISabotageable, GhostDifficultyConfig, Entorno (plataforma móvil,
    │                          zona de peligro, sello, parallax)
    └── Core/                  Sistemas base reutilizables:
        ├── StateMachine.cs    Máquina de estados con tabla de transiciones (estado, evento) → estado
        ├── EventManager.cs    Eventos desacoplados (publicar / suscribirse)
        ├── Eventos.cs         Catálogo de todos los eventos del juego
        ├── SaveSystem.cs      Guardado y carga en JSON
        ├── GridPathfinder.cs  Búsqueda de rutas A* sobre rejilla
        ├── PoolService.cs     Object pooling de efectos visuales
        └── Registro.cs        Registro de depuración (panel F9 y registro.txt)
```

---

## 9. Sistemas técnicos

- **Movimiento:** salto variable, *coyote time* (0,1 s), *buffer* de salto (0,15 s), gravedad propia y detección de suelo con `OverlapCircle`.
- **Cámara** con suavizado (lerp, k = 8) y **parallax de 4 capas** (bruma 0,2 · nubes 0,5 · plano de juego 1,0 · raíces cercanas 1,3).
- **Máquinas de estados (FSM):** el fantasmita (*Patrullar → Acechar → Sabotear → Aturdido → Retirarse*) y el compañero (6 estados). Cada transición queda en el registro (F9).
- **A\*** del compañero sobre una rejilla de 0,25 unidades: caminar cuesta 1; saltar cuesta distancia + 2 y solo desde un borde.
- **EventManager** estático y genérico: los eventos son `struct` (sin basura de memoria); se suscribe en `OnEnable` y se desuscribe en `OnDisable`.
- **Object pooling** con `UnityEngine.Pool`: destellos, salpicaduras, tinta y fantasmitas se reutilizan, nunca se crean ni destruyen durante el nivel.
- **Guardado** en JSON con escritura segura, copia de respaldo y migración de versiones.
- **Interfaz** dibujada con IMGUI: letra *Almendra*, paneles de tinta de noche con borde dorado, pergaminos crema y teclas de papel (`Estilo.cs`).

---

## 10. Git: ramas y etiqueta

Ejecuta **una sola vez**, con tu propia identidad de git, `crear_repositorio.bat` (Windows) o `./crear_repositorio.sh`
(Linux/Mac). Crea las ramas `main`, `develop` y `feature/*`, y la etiqueta anotada `v0.9-alpha`.

Después, cada integrante:
```
git remote add origin <url-del-repositorio>
git push --all
git push --tags
```
## INTEGRANTES
- Pamela Fernández 

---

## 11. Qué falta (límites de la alfa)

- **Red (Lobby + Relay):** falta que cada persona juegue en su computadora viendo solo su mundo. Hoy todo es una sola computadora con pantalla dividida.
- **Audio:** pendiente.
- **Niveles 2 y 3:** se muestran sus escenarios y sus fantasmitas (**F**), pero su mecánica está por implementar.
- **Animación:** Numa y Lumo son dibujos por pose, sin esqueleto (rig) de huesos.

---

## 12. Problemas frecuentes

| Problema | Solución |
|---|---|
| Errores rojos en la consola al abrir | Copia el mensaje exacto. El código se comprobó con el compilador de Unity 6000.6.11 fuera del editor, pero no se pudo probar dentro. |
| Las ilustraciones se ven estiradas | En la ventana **Game**, elige **16:9** o **1920×1080** en lugar de *Free Aspect*. |
| La letra se ve normal, no de fantasía | Comprueba que exista `Assets/ElReverso/Resources/Fuentes/Almendra-Regular.ttf`. |
| Esc no responde en el editor | Haz clic dentro de la ventana Game para que tenga el foco del teclado. |
| Quiero empezar de cero | En la sala de espera, en los ajustes, pulsa **Supr**; o borra `save.json` y `save.bak` de la carpeta del guardado. |
