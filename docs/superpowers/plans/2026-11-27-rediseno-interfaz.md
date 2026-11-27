# Rediseño de la interfaz — Plan de implementación

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Pasar toda la UI de VSDoku al estilo del boceto «A + C» (claro, pastel, esquinas redondeadas, selector de 9 juegos con solo Clásico habilitado), sin tocar la lógica del juego.

**Architecture:** La UI sigue construyéndose por código en `SudokuGame.cs` (UGUI). Un nuevo `UiKit.cs` aporta paleta, fuentes, sprite redondeado 9-slice generado en runtime y carga de PNG desde `Resources/UI`. Un nuevo `GameVariants.cs` describe las 9 variantes del selector.

**Tech Stack:** Unity 6000.6.7f1, UGUI 2.6.0 (`UnityEngine.UI.Text` legacy), Unity Test Framework 1.8.0 (EditMode), Edge headless para rasterizar SVG, adb.

**Spec:** `docs/superpowers/specs/2026-11-27-rediseno-interfaz-design.md` · Boceto: https://claude.ai/artifact/SEjsLkDnr7Sqh2MrSkkv8a (`project/Mezcla.dc.html`).

## Global Constraints

- No cambiar reglas, castigos, pistas, guardado (`SavedGame`, `SaveKey`), `TimeStore` ni generador.
- UI por código; mantener helpers `NewRect/NewImage/NewText/NewButton/Set/Stretch/Fixed` y la estructura `Build*/Show*/Refresh*`.
- Referencia 1080×1750; 1 px del boceto = 2,77 unidades (redondear).
- Paleta: fondo `#F7F7FB`, tinta `#1B1F3B`, secundario `#4B5070`, acento `#4F46E5`, acento oscuro `#4338CA`, borde `#E4E6F2`, tarjeta `#FFFFFF`, continuar `#16A34A`, imposible `#B91C1C`.
- Pasteles: Clásico `#E3E7FF`, Killer `#FFE3D3`, Murdoku `#FCE7F3`, Kakuro `#DDF3E4`, Samurai `#DFF1FB`, Futoshiki `#FFF1C2`, Thermo `#EDE9FE`, Jigsaw `#DCF5F1`, Sudoku X `#FFE4E9`.
- Variantes bloqueadas: `CanvasGroup.alpha = 0.5`, `interactable = false`, etiqueta «PRONTO».
- Recursos nuevos < 1 MB en total.
- Sin TextMeshPro, sin prefabs, sin UXML.

## Review Focus

- Partida guardada existente → «Continuar» la reanuda y muestra `Clásico · <nivel> · <tiempo>` (test en Task 3).
- Castigo «tablero oculto» → la tapa sigue cubriendo el tablero redondeado completo y muestra la cuenta atrás (verificación en Task 4).
- Rayos/temblor → siguen cayendo sobre las casillas correctas con el tablero dentro de la nueva tarjeta (verificación en Task 4).
- Pantalla con notch o proporción 20:9 → nada queda bajo el notch ni recortado (verificación en Task 6, Game view 1080×2400).
- Tocar una variante bloqueada → no pasa nada y no cambia la selección (test en Task 3).

---

### Task 1: Recursos (iconos, fichas de fondo y fuentes)

**Files:**
- Create: `Assets/Resources/UI/Icons/{clasico,killer,murdoku,kakuro,samurai,futoshiki,thermo,jigsaw,sudokux}.png` (192×192, transparente)
- Create: `Assets/Resources/UI/Tiles/{killer,clasico,samurai,kakuro,murdoku,thermo}.png` (~300×300, transparente, ficha pastel girada 0°; el giro se aplica en Unity)
- Create: `Assets/Resources/UI/Fonts/{Inter-Regular,Inter-SemiBold,Inter-Bold,SpaceGrotesk-Bold}.ttf` + `OFL-Inter.txt`, `OFL-SpaceGrotesk.txt`
- Temporal (fuera del proyecto, en el scratchpad): un HTML por SVG para rasterizar.

**Interfaces:**
- Produces: rutas de `Resources.Load` → `"UI/Icons/<id>"` (Sprite), `"UI/Tiles/<id>"` (Sprite), `"UI/Fonts/<nombre>"` (Font).

- [ ] **Step 1:** Copiar el SVG de cada icono y ficha desde `Mezcla.dc.html`/`Main.dc.html` (leer el artifact) a HTMLs con `body{margin:0;background:transparent}` y el SVG escalado al tamaño destino.
- [ ] **Step 2:** Rasterizar cada uno: `msedge --headless --disable-gpu --hide-scrollbars --default-background-color=00000000 --window-size=192,192 --screenshot=<out.png> file:///<html>`. Comprobar visualmente 2 de ellos con Read.
- [ ] **Step 3:** Descargar los TTF estáticos y las licencias OFL del repositorio `google/fonts` (`ofl/inter`, `ofl/spacegrotesk`); si solo existe la variable, usar `static/` o instanciar pesos con `fonttools varLib.instancer`.
- [ ] **Step 4:** Refrescar Unity y fijar importación: PNG → Texture Type `Sprite (2D and UI)`, sin mipmaps, compresión `None`/alta calidad; TTF → `Dynamic`.
- [ ] **Step 5:** Verificar: `du -ch Assets/Resources/UI` < 1 MB y `read_console` sin errores.
- [ ] **Step 6: Commit** `feat(ui): add variant icons, background tiles and fonts`

### Task 2: UiKit — paleta, fuentes y sprite redondeado

**Files:**
- Create: `Assets/Scripts/UiKit.cs`
- Create: `Assets/Editor/Tests/UiKitTests.cs` (EditMode, compila en Assembly-CSharp-Editor)
- Modify: `Assets/Scripts/SudokuGame.cs` (bloque `// ---------- Paleta ----------`, `NewText`, `NewButton`)

**Interfaces:**
- Produces (namespace `VSDoku`, `public static class UiKit`):
  - Colores `static readonly Color Bg, Ink, Muted, Accent, AccentDark, Border, Card, Good, Danger` (valores de Global Constraints).
  - `static Font Body`, `SemiBold`, `Bold`, `Display` (Inter Regular/SemiBold/Bold, Space Grotesk Bold; *fallback* `LegacyRuntime.ttf` si `Resources.Load` devuelve null).
  - `static Sprite RoundedSprite` — textura blanca 64×64, radio 24 px, `Sprite.Create(..., border: new Vector4(28,28,28,28))`, se crea una vez.
  - `static void Round(Image img, float radius)` — `sprite = RoundedSprite`, `type = Sliced`, `pixelsPerUnitMultiplier = 24f / radius`.
  - `static Sprite Icon(string id)` → `Resources.Load<Sprite>("UI/Icons/" + id)`; `static Sprite Tile(string id)` análogo.
- En `SudokuGame`: `NewText(..., Font f = null)` (null → `UiKit.Body`, `FontStyle.Bold` → `UiKit.Bold`); `NewButton` aplica `UiKit.Round(img, 16 * 2.77f)` y la fuente SemiBold. Los `Col*` existentes pasan a apuntar a los de `UiKit` (mismo nombre, nuevos valores) para no tocar sus usos.

- [ ] **Step 1: Write the failing tests** en `UiKitTests.cs`:
  - `RoundedSprite_HasNineSliceBorder`: `Assert.AreEqual(new Vector4(28,28,28,28), UiKit.RoundedSprite.border)`.
  - `RoundedSprite_CornerTransparentCenterOpaque`: `tex.GetPixel(0,0).a < 0.05f` y `tex.GetPixel(32,32).a == 1f`.
  - `Round_SetsSlicedAndMultiplier`: tras `UiKit.Round(img, 48f)` → `img.type == Image.Type.Sliced` y `img.pixelsPerUnitMultiplier == 0.5f`.
  - `Fonts_NeverNull`: `Body`, `Bold`, `Display` no son null.
- [ ] **Step 2:** Ejecutar con `run_tests` (EditMode). Esperado: FAIL (UiKit no existe).
- [ ] **Step 3:** Implementar `UiKit.cs` según Interfaces (textura con `TextureFormat.RGBA32`, alfa por distancia a la esquina con 1 px de antialias, `tex.Apply()` y readable).
- [ ] **Step 4:** Ejecutar tests. Esperado: 4/4 PASS. `read_console` sin errores.
- [ ] **Step 5:** Adaptar `NewText`/`NewButton` y la paleta. Entrar en Play y comprobar que todas las pantallas actuales siguen abriendo (menú → castigos → partida → menú → tiempos) sin errores en consola.
- [ ] **Step 6: Commit** `feat(ui): add UiKit with palette, fonts and rounded sprite`

### Task 3: Fondo global y menú con selector de juego

**Files:**
- Create: `Assets/Scripts/GameVariants.cs`
- Create: `Assets/Editor/Tests/GameVariantsTests.cs`
- Modify: `Assets/Scripts/SudokuGame.cs` (`BuildCanvas`, `BuildMenu`, `ShowMenu`)

**Interfaces:**
- Consumes: `UiKit.*` (Task 2), `UiKit.Icon(id)`, `UiKit.Tile(id)` (Task 1).
- Produces: `public struct GameVariant { public string Id, Name; public Color Pastel, Ink; public bool Enabled; }` y `public static class GameVariants { public static readonly GameVariant[] All; }` en el orden: clasico, killer, murdoku, kakuro, samurai, futoshiki, thermo, jigsaw, sudokux. Solo `clasico` con `Enabled = true`.
- En `SudokuGame`: `void BuildBackground()` (llamado en `BuildCanvas` tras el fondo liso, antes de `safeRoot`), campo `int selectedVariant = 0`, `void SelectVariant(int i)` (ignora variantes no habilitadas).

- [ ] **Step 1: Write the failing tests** en `GameVariantsTests.cs`:
  - `HasNineVariantsInOrder`: `All.Length == 9`, `All[0].Id == "clasico"`, `All[2].Id == "murdoku"`, `All[8].Id == "sudokux"`.
  - `OnlyClassicEnabled`: `All.Count(v => v.Enabled) == 1 && All[0].Enabled`.
  - `EveryVariantHasIcon`: para cada `v`, `UiKit.Icon(v.Id) != null`.
- [ ] **Step 2:** Ejecutar. Esperado: FAIL (tipo no existe).
- [ ] **Step 3:** Implementar `GameVariants.cs` con los nombres y pasteles de Global Constraints (`Ink` = tono oscuro del icono en el boceto).
- [ ] **Step 4:** Ejecutar. Esperado: 3/3 PASS.
- [ ] **Step 5:** `BuildBackground`: 4 fichas (`killer` arriba-dcha rot 12°, `clasico` izq-centro rot −14°, `samurai` dcha-abajo rot −8°, `kakuro` abajo-izq rot 10°), ~290 u, sobresaliendo ~40 % del borde, `CanvasGroup.alpha = 0.8`, `raycastTarget = false`.
- [ ] **Step 6:** Reescribir `BuildMenu` según el boceto (cabecera SUDOKU 40px×2.77 en `Display` + subtítulo «Todos los dokus del mundo» + botón ⏱ 48px; Continuar verde; rótulo «ELIGE EL JUEGO»; `GridLayoutGroup` 3×3 de fichas 92px alto con icono 40px y nombre; ficha seleccionada con borde acento 2,5px y ✓; bloqueadas con `CanvasGroup` 0,5 + `interactable=false` + chip «PRONTO»; rótulo «DIFICULTAD»; `GridLayoutGroup` 3×2 de tarjetas 58px con nombre + 6 barritas, Imposible en `Danger` con barritas blancas). Pulsar dificultad → `ShowSetup(d)`; ⏱ → `ShowTimes(difficulty)`.
- [ ] **Step 7:** `ShowMenu`: texto de Continuar = `"Clásico · " + DifficultyInfo.Name(d) + " · " + TimeStore.Format(elapsed)`.
- [ ] **Step 8:** Verificar en Play (Game view 1080×1920 y 1080×2400): captura con `manage_camera`/screenshot comparada con el boceto; tocar Killer no cambia nada; con partida guardada aparece Continuar y la reanuda.
- [ ] **Step 9: Commit** `feat(ui): new menu with variant selector and decorative background`

### Task 4: Pantalla de partida

**Files:**
- Modify: `Assets/Scripts/SudokuGame.cs` (`BuildGame`, colores de estado del tablero, `ShowToast`)

**Interfaces:**
- Consumes: `UiKit.*`, `NewButton` redondeado (Task 2).
- Mantiene: `BoardPos`, `boardRect`, `cells[i].rect`, `boardCover`, `toastImage` (los usan rayos, tablero oculto y toasts).

- [ ] **Step 1:** Cabecera: «‹ Menú» como píldora blanca con borde; nivel (`Bold`) y errores (`Muted`) centrados; cronómetro en `Display` a la derecha.
- [ ] **Step 2:** Tablero: tarjeta blanca redondeada (radio 20 px boceto) con sombra (`Shadow` component, `#1B1F3B` α 0.08, distancia (0,−8)) detrás de `board`; `ColGrid` = `#1B1F3B` para cajas, huecos finos con `#C7CCE8` (pintar una `Image` por bloque 3×3 o ajustar fondo + celdas, a elección), casillas blancas; estados: seleccionada `#C7D0FF`, relacionada `#EEF0FF`, mismo número `#DDE2FF`, error fondo `#FDE2E2` texto `#D12F2F`, número del jugador `Accent`. `boardCover` redondeado en `Ink`.
- [ ] **Step 3:** Herramientas (Deshacer, Notas, Borrar, Pista) y teclado 1–9: tarjetas blancas con borde `Border`, número en `Display` color `Accent`; deshabilitado con α 0.4. Toast redondeado en `#B91C1C`.
- [ ] **Step 4:** Verificar en Play: jugar, provocar errores hasta ver «tablero oculto», «letras», «teclado bloqueado» y los rayos sobre las casillas borradas; consola sin errores.
- [ ] **Step 5: Commit** `feat(ui): restyle game screen`

### Task 5: Castigos, tiempos, victoria y carga

**Files:**
- Modify: `Assets/Scripts/SudokuGame.cs` (`BuildSetup`, `RefreshSetup`, `BuildTimes`, `RefreshTimes`, `BuildWinOverlay`, `BuildLoading`)

- [ ] **Step 1:** Castigos: filas = tarjetas redondeadas blancas (desactivadas `#EEF0F5`, texto `Muted`); casilla redondeada con check en `Accent`; «en este nivel» como chip `#E3E7FF`/`AccentDark`; «Marcar/Desmarcar todos» como píldoras; Empezar en `Accent`.
- [ ] **Step 2:** Tiempos: pestañas como chips redondeados (activa `Accent` texto blanco, resto blanco texto `AccentDark`); filas en tarjetas, la mejor `#E3F5EA` con rango en `Good`.
- [ ] **Step 3:** Victoria: velo `#1B1F3B` α 0.45, tarjeta blanca redondeada; título en `Good` con `Display`; botones Jugar de nuevo (`Accent`), Ver tiempos y Menú principal (`#EEF0FF`). Carga: fondo `Bg` α 0.95, texto `Display`.
- [ ] **Step 4:** Verificar en Play cada pantalla (completar un sudoku Muy fácil con pistas para ver victoria y tiempos); consola sin errores.
- [ ] **Step 5: Commit** `feat(ui): restyle setup, times, win and loading screens`

### Task 6: APK y prueba en el teléfono

- [ ] **Step 1:** `run_tests` EditMode: todos PASS.
- [ ] **Step 2:** Game view 1080×2400 y 1080×1920: menú, partida y castigos sin recortes.
- [ ] **Step 3:** `manage_build` Android → `Builds/VSDoku.apk`; esperado «Build Succeeded».
- [ ] **Step 4:** `adb install -r Builds/VSDoku.apk` → `Success`; lanzar con `adb shell monkey -p com.vsdoku.sudoku -c android.intent.category.LAUNCHER 1` y `adb shell pidof com.vsdoku.sudoku` devuelve un PID.
- [ ] **Step 5:** Pedir al usuario que revise en el S22 el menú, una partida y un castigo con rayos.
