# Temas y animaciones de castigo — diseño

Fecha: 2026-11-27 · Boceto: https://claude.ai/artifact/SEjsLkDnr7Sqh2MrSkkv8a (fila «Tema Halloween»: `HalloweenMenu.dc.html`, `HalloweenParca.dc.html`).

## Intención

Hoy todos los castigos muestran el mismo efecto de rayos. El usuario quiere que **cada tipo de castigo tenga su propia animación**, y que esas animaciones —junto con el aspecto del tablero y la **fuente de los números**— pertenezcan a un **tema** elegible por el jugador. Ahora se construye el tema **Halloween** (macabro pero simpático, colores claros); más adelante llegarán **Playa**, **Parque de diversiones**, etc., y deben poder añadirse sin tocar la lógica de los castigos.

## Objetivos

- Un sistema de temas: cada tema define paleta, fuente de los números (tablero y teclado), fichas decorativas de fondo y una animación + sonido por tipo de castigo.
- Dos temas reales: **Clásico** (el aspecto actual; rayos para todos los castigos, como hoy) y **Halloween**.
- Selector **TEMA** en el menú (fila de 4 tarjetas: Clásico, Halloween, Playa «PRONTO», Parque «PRONTO»; las «PRONTO» al 50 % y sin respuesta al toque). La elección se guarda y se recuerda al volver a abrir el juego.
- Animaciones de Halloween:

| Tipo de castigo (`PunishmentKind`) | Animación | Sonido |
|---|---|---|
| `RemoveGivens`, `RemoveNumbers` | La **Parca** entra por la derecha, echa la guadaña atrás y da un tajo diagonal; estela blanca sobre las casillas borradas; los números se parten en dos mitades que salen volando y se desvanecen; destello rojo breve | *swish* |
| `BlindRemove` | Bandada de **murciélagos** cruza y se posa sobre el tablero formando la tapa (con la cuenta atrás); al terminar se dispersan. No delatan qué casillas se borraron | aleteo |
| `LockInput` | **Cadenas** caen sobre el teclado y un **candado** se cierra; al acabar el bloqueo el candado se abre y las cadenas caen | *clac* / cadena |
| `ClearNotes` | Un **fantasmita** cruza el tablero y las notas se van con él como humo | *whoosh* |
| `Letters` | Una **calavera hechicera** lanza un hechizo: chispas moradas recorren tus números y se convierten en letras; al terminar el efecto, otro destello los devuelve | brillo mágico |
| `NewPuzzle` | **Remolino**: las casillas giran como cartas (escala horizontal 1→0→1, escalonado) y aparecen con el sudoku nuevo | barajar |
| `ResetBoard` | **Tormenta de rayos**: los rayos actuales, uno por cada número que se pierde, cada número estalla en chispas | trueno (el actual) |
| `AddTime` | **Reloj de arena** junto al cronómetro que gira; «+N s» vuela hasta el cronómetro, que tiembla en rojo | tic-tac |

- Paleta Halloween (del boceto): fondo `#FFF7EE`, tinta `#2A1B3D`, secundario `#6B5A7E`, acento `#7C3AED`, acento 2 (naranja) `#F97316` / `#EA580C`, rótulos `#C2410C`, borde `#F1DCC8`, tarjeta `#FFFFFF`, líneas finas del tablero `#EADBC8`, gruesas `#2A1B3D`, número del jugador `#7C3AED`, números del teclado `#EA580C`, botón Continuar `#7C3AED`, Imposible `#2A1B3D` con texto `#FDBA74`, aviso de castigo `#2A1B3D` con texto `#FDBA74`.
- Fuente de números Halloween: **Creepster** (Google Fonts, OFL), con dígitos y letras A–I (las usa el castigo «letras»). Clásico mantiene Space Grotesk.

## No objetivos

- Temas Playa / Parque (solo aparecen como «PRONTO»).
- Desbloqueo de temas, compras o activación por fecha.
- Cambiar reglas, selección o efectos de los castigos (solo cómo se ven).
- Que las variantes de juego (Killer, Murdoku…) sean jugables.

## Anti-objetivos

- Que una animación delate las casillas borradas en «tablero oculto».
- Que el jugador pueda tocar el tablero o el teclado mientras dura una animación (se pisaría con lo que pasa).
- Romper partidas guardadas, el flujo menú → castigos → partida, o el tema Clásico (debe verse y comportarse como hoy).
- Que añadir un tema nuevo obligue a tocar `ApplyPunishment` o la lógica de castigos.
- APK notablemente más pesado (presupuesto: < 1,5 MB extra por tema).

## Restricciones

- Todo por código (UGUI, sin prefabs, sin Animator, sin TextMeshPro), igual que el resto del juego.
- Las animaciones se hacen con corrutinas que mueven/rotan/escalan/desvanecen `Image`/`Text`, como hoy los rayos y las estrellas.
- Dibujos como PNG en `Resources`, rasterizados desde SVG (mismo proceso que los iconos del menú).
- Sonidos sintetizados por código (como el trueno y la campanita actuales), sin archivos de audio.

## Enfoques considerados

1. **Todo por código: tema = clase C#, animaciones con corrutinas sobre PNG.** ← **Elegido por el usuario.** Coherente con el proyecto; un tema nuevo = una clase + sus dibujos.
2. Animator + prefabs + temas como ScriptableObject. Cómodo para un artista, pero mezcla paradigmas y no se puede trabajar con precisión desde aquí.
3. Secuencias de fotogramas pregrabadas. Fieles al boceto, pero pesadas y no pueden apuntar a las casillas concretas.

## Cómo se construye (lo decidido)

### Modelo de tema
- `Theme` (clase abstracta, `Assets/Scripts/Themes/Theme.cs`): `Id`, `Name`, paleta (los mismos nombres de color que `UiKit` + los colores de tablero), `Font Digits`, ids de fichas de fondo, y `IEnumerator Play(PunishmentFx fx)`.
- `PunishmentFx`: contexto que el juego entrega al tema: tipo de castigo, casillas afectadas y **sus valores antes del castigo** (para poder dibujar los números que se cortan aunque ya estén borrados del tablero), rectángulo del tablero, posiciones de casillas, teclado, cronómetro, capa de efectos, reproductor de sonido, segundos añadidos (para `AddTime`).
- `Themes` (registro): `All` (Clásico, Halloween, Playa y Parque —estos dos como «próximamente», sin implementación), `Current`, `Set(id)` persistido en `PlayerPrefs` (`"theme_id"`, por defecto `"clasico"`).
- `ClassicTheme.Play` = los rayos actuales para todo (comportamiento de hoy).
- `HalloweenTheme.Play` = la tabla de arriba, cada animación en su propio método.

### Integración
- `UiKit`: los colores pasan de `static readonly` a valores que se leen del tema actual; los `Col*` de `SudokuGame` pasan a propiedades que delegan en el tema. La fuente de los números del tablero y del teclado sale de `Themes.Current.Digits`.
- Cambiar de tema en el menú **reconstruye la interfaz** (se destruye y se vuelve a construir el canvas, como al arrancar) y vuelve al menú. Solo se puede cambiar desde el menú, nunca a mitad de partida.
- `RegisterMistake`: en lugar de `StartCoroutine(LightningRoutine())`, construye el `PunishmentFx` (capturando las casillas y sus valores antes de aplicar el castigo) y lanza `Themes.Current.Play(fx)`.
- `ResetBoard` también registra las casillas que pierde (hoy no lo hace) para que la tormenta sepa dónde caer.
- Mientras dura una animación, el juego queda bloqueado (nuevo estado incluido en `IsLocked`); el cronómetro sigue corriendo.
- Animaciones que duran lo que el castigo (candado del teclado, murciélagos del tablero oculto) se mantienen hasta que termina el bloqueo/ocultación y entonces hacen su salida.

### Recursos Halloween (`Assets/Resources/Themes/halloween/`)
PNG: parca (cuerpo), guadaña (separada para girarla), murciélago, fantasma, calavera hechicera, cadena, candado cerrado y abierto, reloj de arena, chispa, y 4 fichas de fondo (calabaza, fantasma, luna con murciélagos, murciélagos). Fuente: `Creepster-Regular.ttf` + OFL. Rasterizados desde SVG con el mismo estilo del boceto.

## Lo que queda al implementador

- Curvas de aceleración, tiempos exactos (dentro de 1–1,5 s por animación) y tamaños de cada personaje.
- Diseño concreto de los dibujos que no están en el boceto (murciélago, fantasma, calavera hechicera, cadenas, candado, reloj de arena), siguiendo el estilo de la Parca del boceto.
- Timbre concreto de cada sonido sintetizado.

## Verificación

Tests EditMode del registro de temas (persistencia, tema por defecto, temas «próximamente» no seleccionables) y de que cada `PunishmentKind` tiene animación en Halloween. En Play: disparar cada tipo de castigo en cada tema y capturar fotogramas. APK instalado en el S22 y revisado por el usuario.
