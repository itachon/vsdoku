# Temas y animaciones de castigo — Plan de implementación

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Sistema de temas elegible desde el menú (Clásico + Halloween) donde cada tema define paleta, fuente de números, fondo y una animación + sonido por tipo de castigo.

**Architecture:** `Theme` abstracta + `Themes` (registro persistido en PlayerPrefs). `SudokuGame` lee colores/fuente del tema actual y, al registrar un error, entrega un `PunishmentFx` (castigo, casillas y valores previos, referencias de UI) a `Themes.Current.Play(fx)`. Cambiar de tema reconstruye la UI. Halloween implementa 8 animaciones con corrutinas sobre PNG de `Resources/Themes/halloween/`.

**Tech Stack:** Unity 6000.6.7f1, UGUI (`UnityEngine.UI.Text`), Unity Test Framework (EditMode, tests en `Assets/Editor/Tests/`, sin asmdef), UnityMCP, Edge headless (rasterizar SVG), fontTools (venv en scratchpad), adb.

**Spec:** `docs/superpowers/specs/2026-11-27-temas-y-animaciones-design.md` · Boceto: `project/HalloweenMenu.dc.html`, `project/HalloweenParca.dc.html` (copia local: `C:\Users\Ph.longeri\AppData\Local\Temp\claude\16e232cc6a4561a8\2111aa78-fc0f-4f77-a370-72b6be72aeb7\scratchpad\vsdoku-design\project\`).

## Global Constraints

- No cambiar reglas, selección ni efectos de castigos; `SavedGame`/`SaveKey`, `TimeStore` y generador intactos.
- Todo por código: UGUI, sin prefabs, sin Animator, sin TextMeshPro; animaciones con corrutinas; sonidos sintetizados (sin archivos de audio).
- Tema Clásico = aspecto y comportamiento actuales (rayos para todos los castigos).
- Persistencia del tema: `PlayerPrefs` clave `"theme_id"`, por defecto `"clasico"`.
- Temas «próximamente» (Playa `"playa"`, Parque `"parque"`): tarjeta al 50 % (`CanvasGroup.alpha = 0.5`), `interactable = false`, chip «PRONTO»; nunca seleccionables.
- El cambio de tema solo desde el menú; reconstruye la UI y vuelve al menú.
- Durante una animación el juego está bloqueado (incluido en `IsLocked`); el cronómetro sigue.
- Cada animación de castigo dura 1–1,5 s (las ligadas a un estado —candado, murciélagos— duran lo que dure el bloqueo/ocultación más su salida).
- En «tablero oculto» ninguna animación revela las casillas borradas.
- Paleta Halloween: fondo `#FFF7EE`, tinta `#2A1B3D`, secundario `#6B5A7E`, acento `#7C3AED`, naranja `#F97316`/`#EA580C`, rótulos `#C2410C`, borde `#F1DCC8`, tarjeta `#FFFFFF`, línea fina `#EADBC8`, línea gruesa `#2A1B3D`, número del jugador `#7C3AED`, teclado `#EA580C`, Continuar `#7C3AED`, Imposible `#2A1B3D` texto `#FDBA74`, aviso de castigo `#2A1B3D` texto `#FDBA74`.
- Fuente de números Halloween: Creepster (OFL), con dígitos 0–9 y letras A–I; Clásico: Space Grotesk Bold.
- Recursos nuevos de Halloween < 1,5 MB.
- Commits terminan con `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`; añadir solo los archivos de la tarea.

## Review Focus

- Cambiar de tema con una partida guardada → «Continuar» sigue apareciendo y la reanuda con el tema nuevo (test manual en Task 2).
- Error durante una animación en curso → no se puede (bloqueo); al terminar se puede seguir jugando (Task 1).
- Castigo «tablero oculto» en Halloween → murciélagos tapan todo el tablero, sin pistas de qué se borró (Task 4).
- Reiniciar la app tras elegir Halloween → arranca en Halloween; `theme_id` con valor desconocido → cae a Clásico (test en Task 1).
- Castigo «letras» en Halloween → letras A–I se ven en Creepster, no como cuadros vacíos (Task 2 verifica glifos).

---

### Task 1: Modelo de temas, tema Clásico e integración del castigo

**Files:**
- Create: `Assets/Scripts/Themes/Theme.cs`, `Assets/Scripts/Themes/Themes.cs`, `Assets/Scripts/Themes/PunishmentFx.cs`, `Assets/Scripts/Themes/ClassicTheme.cs`
- Create: `Assets/Editor/Tests/ThemesTests.cs`
- Modify: `Assets/Scripts/UiKit.cs` (colores leídos del tema), `Assets/Scripts/SudokuGame.cs` (`Col*`, `RegisterMistake`, `ApplyPunishment` caso `ResetBoard`, `IsLocked`, `LightningRoutine` movida/reutilizada)

**Interfaces:**
- Produces (namespace `VSDoku`):
  - `public abstract class Theme { public abstract string Id {get;} public abstract string Name {get;} public virtual bool Available => true; public ThemePalette Palette; public abstract Font Digits {get;} public abstract string[] BackgroundTiles {get;} public abstract Sprite Tile(string id); public abstract IEnumerator Play(PunishmentFx fx); }`
  - `public class ThemePalette` con campos `Color Bg, Ink, Muted, Accent, AccentDark, Border, Card, Good, Danger, DangerText, Label, GridThick, GridThin, Cell, Related, Same, Selected, WrongBg, Wrong, User, KeypadDigit, Toast, ToastText`.
  - `public class PunishmentFx { public PunishmentKind Kind; public Punishment Punishment; public List<int> Cells; public List<int> PrevValues; public bool Blind; public float AddedSeconds; public RectTransform Board, FxLayer, Keypad, Timer; public Func<int, Vector2> CellPos; public Action<AudioClip> Play; public MonoBehaviour Host; public Func<bool> StillLocked; public Func<bool> StillBlind; }`
  - `public static class Themes { public static IReadOnlyList<Theme> All; public static Theme Current {get;} public static bool Set(string id); public const string PrefKey = "theme_id"; }` — `Set` devuelve false y no cambia nada si el id no existe o `!Available`; `Current` se carga de PlayerPrefs y cae a `"clasico"` si el valor es desconocido.
  - `ClassicTheme : Theme` (`Id = "clasico"`, `Name = "Clásico"`, paleta = colores actuales del rediseño, `Digits = UiKit.Display`, fichas `killer, clasico, samurai, kakuro`, `Play` = la animación de rayos actual para todos los tipos).
  - Temas placeholder `ComingSoonTheme("playa","Playa")`, `ComingSoonTheme("parque","Parque")` con `Available = false`.
  - `UiKit.Bg/Ink/...` pasan a propiedades que devuelven `Themes.Current.Palette.*`.

- [ ] **Step 1: Write the failing tests** (`ThemesTests.cs`; guardar y restaurar `PlayerPrefs` `theme_id` en SetUp/TearDown):
  - `DefaultIsClassic`: borrar la clave → `Themes.Current.Id == "clasico"`.
  - `UnknownIdFallsBackToClassic`: `PlayerPrefs.SetString("theme_id","zzz")` + recargar → `"clasico"`.
  - `SetPersists`: `Themes.Set("clasico")` → `true` y `PlayerPrefs.GetString("theme_id") == "clasico"`.
  - `ComingSoonNotSelectable`: `Themes.Set("playa") == false` y `Current.Id` no cambia.
  - `AllHasExpectedOrder`: ids `["clasico","playa","parque"]` (Task 2 lo amplía a `["clasico","halloween","playa","parque"]`).
  - (Exponer `internal static void Reload()` en `Themes` para los tests.)
- [ ] **Step 2:** Ejecutar (run_tests EditMode). Esperado: FAIL (tipos inexistentes).
- [ ] **Step 3:** Implementar `Theme`, `ThemePalette`, `PunishmentFx`, `Themes`, `ClassicTheme`, `ComingSoonTheme`.
- [ ] **Step 4:** Tests en verde (los 8 previos + los nuevos).
- [ ] **Step 5:** Integrar en `SudokuGame`: `Col*` → propiedades sobre `Themes.Current.Palette`; dígitos del tablero y del teclado con `Themes.Current.Digits` (los dados en tinta, los del jugador en `Palette.User`, conservando la diferencia de peso actual donde la fuente lo permita); `RegisterMistake` captura `Cells`/`PrevValues` (valor de cada casilla afectada antes de borrarse) y lanza `StartCoroutine(Themes.Current.Play(fx))` con `fxRemaining` cubriendo la duración; `ResetBoard` registra las casillas que pierde; `IsLocked` incluye `fxRemaining > 0`. La lógica de rayos pasa a `ClassicTheme` (o a un helper compartido `LightningFx` que ambos temas usen).
- [ ] **Step 6:** Verificar en Play que el tema Clásico se ve y se comporta como antes (capturas de menú y de un castigo con rayos). Consola limpia.
- [ ] **Step 7: Commit** `feat(themes): theme model, classic theme and punishment fx hook`

### Task 2: Selector de tema, reconstrucción de UI y aspecto Halloween

**Files:**
- Create: `Assets/Scripts/Themes/HalloweenTheme.cs`
- Create: `Assets/Resources/Themes/halloween/Fonts/Creepster-Regular.ttf` + `OFL-Creepster.txt`
- Create: `Assets/Resources/Themes/halloween/Tiles/{pumpkin,ghost,moon,bats}.png` (~300×300, desde los SVG de fondo de `HalloweenMenu.dc.html`)
- Create: `Assets/Resources/Themes/halloween/Icons/theme.png`, `Assets/Resources/UI/Icons/theme-{clasico,playa,parque}.png` (iconos de las tarjetas TEMA, desde `HalloweenMenu.dc.html`)
- Modify: `Assets/Scripts/SudokuGame.cs` (`BuildMenu` fila TEMA, `RebuildUI`, `BuildBackground` desde el tema), `Assets/Scripts/Themes/Themes.cs` (registrar Halloween), `Assets/Editor/Tests/ThemesTests.cs`

**Interfaces:**
- Consumes: Task 1 completo.
- Produces: `HalloweenTheme : Theme` (`Id = "halloween"`, `Name = "Halloween"`, paleta de Global Constraints, `Digits` = Creepster, fichas `pumpkin, ghost, moon, bats`; `Play` en esta tarea = rayos del tema Clásico como provisional). `void RebuildUI()` en `SudokuGame` (destruye el Canvas, limpia listas/arrays de UI —`stars`, `cells`, botones, etc.— y repite la secuencia de `Awake` desde `BuildCanvas` hasta `ShowMenu`).

- [ ] **Step 1: Write the failing tests:** `AllHasExpectedOrder` actualizado a `["clasico","halloween","playa","parque"]`; `HalloweenSelectable`: `Themes.Set("halloween") == true`; `HalloweenFontHasDigitsAndLetters`: `Themes.All[1].Digits` no es null y `Digits.HasCharacter(c)` para `"0123456789ABCDEFGHI"` (si `HasCharacter` no es fiable con fuentes dinámicas, `RequestCharactersInTexture` + `GetCharacterInfo`).
- [ ] **Step 2:** Ejecutar → FAIL.
- [ ] **Step 3:** Descargar Creepster de `github.com/google/fonts` (`ofl/creepster`) con su OFL (sin subsetting o subset que conserve ASCII imprimible + Latin-1). Rasterizar fichas e iconos de tema desde el boceto con Edge headless (mismo proceso que la tarea de iconos del rediseño). Importar: PNG → Sprite sin mipmaps, sin compresión; TTF → Dynamic.
- [ ] **Step 4:** Implementar `HalloweenTheme` (aspecto) y registrarlo.
- [ ] **Step 5:** Tests en verde.
- [ ] **Step 6:** Menú: fila «TEMA» entre la cabecera y Continuar, 4 tarjetas de 70 px de boceto (×U) con icono y nombre; seleccionada con borde de acento 2,5 px + ✓ (fuente Inter); Playa/Parque bloqueadas según Global Constraints. Tocar un tema disponible distinto del actual → `Themes.Set(id)` y `RebuildUI()`. Fondo decorativo (`BuildBackground`) con `Themes.Current.BackgroundTiles`. Rótulos de sección en `Palette.Label`, Imposible con `Danger`/`DangerText`, aviso de castigo con `Toast`/`ToastText`.
- [ ] **Step 7:** Verificar en Play: cambiar a Halloween y volver a Clásico (capturas de menú y partida en ambos); con partida guardada, «Continuar» aparece y reanuda; castigo «letras» en Halloween muestra letras en Creepster. Restaurar `saved_game` y `theme_id` al terminar.
- [ ] **Step 8: Commit** `feat(themes): theme selector, UI rebuild and Halloween look`

### Task 3: Dibujos de los personajes de Halloween

**Files:**
- Create: `Assets/Resources/Themes/halloween/Fx/{reaper,scythe,bat,ghost,witch,chain,padlock-closed,padlock-open,hourglass,spark}.png`
- Temporal (scratchpad): un SVG/HTML por dibujo.

**Interfaces:**
- Produces: sprites cargables con `Resources.Load<Sprite>("Themes/halloween/Fx/<id>")`. `reaper` = cuerpo sin guadaña (mano visible); `scythe` = mango + hoja con el pivote previsto en la base del mango (documentar en el informe el punto de agarre en píxeles relativos para alinearlo con la mano).

- [ ] **Step 1:** Parca y guadaña: extraer del SVG de `HalloweenParca.dc.html` (grupo `.reaper`, guadaña separada). Resto: diseñar en el mismo estilo (planos, contorno `#2A1B3D`, colores de la paleta Halloween).
- [ ] **Step 2:** Rasterizar (fondo transparente; personajes ~256 px de alto; chispa 64 px) e importar como Sprite.
- [ ] **Step 3:** Verificar viendo cada PNG; tamaño total de `Themes/halloween` < 1,5 MB.
- [ ] **Step 4: Commit** `feat(themes): Halloween character sprites`

### Task 4: Animaciones Halloween — Parca, murciélagos, cadenas

**Files:**
- Create: `Assets/Scripts/Themes/HalloweenFx.cs` (corrutinas y sonidos de Halloween)
- Modify: `Assets/Scripts/Themes/HalloweenTheme.cs` (`Play` despacha por `fx.Kind`)
- Modify: `Assets/Editor/Tests/ThemesTests.cs`

**Interfaces:**
- Consumes: `PunishmentFx` (Task 1), sprites `Fx/*` (Task 3).
- Produces: `public bool HalloweenTheme.Handles(PunishmentKind k)` (true para los tipos con animación propia); en esta tarea: `RemoveGivens`, `RemoveNumbers`, `BlindRemove`, `LockInput`. El resto sigue con rayos provisionales.

- [ ] **Step 1: Write the failing test:** `HalloweenHandlesRemoveBlindLock`: `Handles` true para esos 4 tipos.
- [ ] **Step 2:** Ejecutar → FAIL.
- [ ] **Step 3:** `Reaper(fx)`: la Parca entra desde la derecha junto al tablero, guadaña atrás (~+28°) y tajo (~−75°); estela blanca diagonal sobre `fx.Cells`; por cada casilla, dos mitades de su `PrevValues` en `Digits` (máscara superior/inferior con `RectMask2D`) que salen despedidas y se desvanecen; destello rojo breve; sonido *swish*. Con `fx.Cells` vacío (se compensó con tiempo) el tajo cruza el tablero igualmente.
- [ ] **Step 4:** `Bats(fx)`: bandada (8–12 murciélagos) cruza y se reparte sobre la tapa del tablero mientras `fx.StillBlind()`; al terminar se dispersan. Sin dibujar nada en las casillas afectadas. Sonido aleteo.
- [ ] **Step 5:** `Chains(fx)`: cadenas caen sobre `fx.Keypad` y candado cerrado encima mientras `fx.StillLocked()`; al terminar, candado abierto y caída. Sonidos *clac* y cadena.
- [ ] **Step 6:** Tests en verde; verificar en Play disparando cada castigo (vía reflexión) y capturando fotogramas a mitad de animación. Consola limpia.
- [ ] **Step 7: Commit** `feat(themes): Halloween reaper, bats and chains animations`

### Task 5: Animaciones Halloween — fantasma, hechizo, remolino, tormenta, reloj de arena

**Files:**
- Modify: `Assets/Scripts/Themes/HalloweenFx.cs`, `Assets/Scripts/Themes/HalloweenTheme.cs`, `Assets/Editor/Tests/ThemesTests.cs`

**Interfaces:**
- Consumes: Task 4.
- Produces: `Handles` true para los 9 `PunishmentKind`.

- [ ] **Step 1: Write the failing test:** `HalloweenHandlesEveryKind`: para cada valor de `Enum.GetValues(typeof(PunishmentKind))`, `Handles` es true.
- [ ] **Step 2:** Ejecutar → FAIL.
- [ ] **Step 3:** `Ghost` (ClearNotes): fantasma cruza el tablero, estela de humo; *whoosh*.
- [ ] **Step 4:** `Witch` (Letters): calavera hechicera junto al tablero, chispas moradas (`spark`) recorren las casillas del jugador; destello al convertirse; brillo mágico. Al acabar el efecto de letras (hoy `EndLetters`), destello de vuelta (gancho desde `EndLetters` al tema actual: `Theme.OnLettersEnd(fx)` virtual vacío en `Theme`, implementado en Halloween).
- [ ] **Step 5:** `Whirl` (NewPuzzle): casillas giran (escala X 1→0→1) en espiral desde el centro; barajar.
- [ ] **Step 6:** `Storm` (ResetBoard): un rayo por cada casilla de `fx.Cells` (reutilizando el rayo compartido) y chispas en cada una; trueno.
- [ ] **Step 7:** `Hourglass` (AddTime y compensaciones por tiempo de otros castigos): reloj de arena junto a `fx.Timer` gira 180°, «+N s» (con `fx.AddedSeconds`) vuela al cronómetro, que tiembla y se tiñe de rojo un instante; tic-tac.
- [ ] **Step 8:** Tests en verde; verificar en Play cada castigo con capturas; consola limpia.
- [ ] **Step 9: Commit** `feat(themes): Halloween ghost, spell, whirl, storm and hourglass animations`

### Task 6: APK y prueba en el teléfono

- [ ] **Step 1:** EditMode completo en verde.
- [ ] **Step 2:** Game view 1080×2400 y 1080×1920: menú (ambos temas) y partida Halloween sin recortes; la Parca no queda fuera de pantalla.
- [ ] **Step 3:** `manage_build` Android → `Builds/VSDoku.apk` («Build Succeeded»).
- [ ] **Step 4:** `adb install -r` en el S22 si está conectado; lanzar y comprobar PID. Si no hay dispositivo, informarlo.
- [ ] **Step 5:** Pedir al usuario que pruebe en el S22 el selector de tema y varios castigos en Halloween.
