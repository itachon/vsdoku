# Rediseño de la interfaz de VSDoku — diseño

Fecha: 2026-11-27 · Boceto de referencia: https://claude.ai/artifact/SEjsLkDnr7Sqh2MrSkkv8a (artboard «A + C · Papel con selector de juego», archivo `Mezcla.dc.html`).

## Intención

El juego (sudoku clásico para Android, Unity 6000.6.7f1, toda la UI hecha por código en `Assets/Scripts/SudokuGame.cs`) se ve plano y anticuado: rectángulos de color sólido, fuente Arial integrada, fondo gris liso. El usuario quiere una interfaz **moderna y clara (no oscura)** cuyo fondo evoque **la familia de sudokus del mundo** (clásico, Killer, Murdoku, Kakuro, Samurai…), y que el menú **muestre varios juegos para elegir**, aunque por ahora solo se juegue el clásico.

## Objetivos

- Menú como el boceto A + C: cabecera «SUDOKU» + botón de tiempos, botón Continuar, cuadrícula 3×3 «Elige el juego» y cuadrícula 3×2 «Dificultad» con barritas de nivel.
- Selector de juego con 9 fichas: Clásico, Killer, Murdoku, Kakuro, Samurai, Futoshiki, Thermo, Jigsaw, Sudoku X. **Solo Clásico está habilitado**; las otras 8 se ven al ~50 % de opacidad, con etiqueta «PRONTO» y no responden al toque.
- Fondo claro (`#F7F7FB`) con fichas pastel de variantes giradas asomando por los bordes, presente en todas las pantallas.
- El mismo lenguaje visual (esquinas redondeadas, tarjetas blancas con borde fino, acento índigo, fuentes Inter + Space Grotesk) en **todas** las pantallas: partida, selección de castigos, mejores tiempos, victoria y carga.

## No objetivos

- Hacer jugables las variantes (Killer, Murdoku, etc.). Es un proyecto aparte.
- Cambiar reglas, castigos, pistas, guardado, generador o tiempos.
- Animaciones nuevas aparte de las existentes (rayos, estrellas, destello de líneas).

## Anti-objetivos (fallaría aunque «funcione»)

- Romper partidas guardadas, el flujo menú → castigos → partida, o cualquier castigo (incl. tablero oculto, letras, bloqueo de teclado, rayos).
- Que el fondo decorativo reste legibilidad al tablero durante la partida.
- Que la UI se descuadre en pantallas de otra proporción o con notch (hoy se respeta `Screen.safeArea`).
- Engordar el APK de forma notable (presupuesto: < 1 MB extra).

## Restricciones

- UGUI por código (sin UXML/prefabs): se mantiene la estructura `Build*` / `Show*` / `Refresh*` y los helpers `NewRect`, `NewImage`, `NewText`, `NewButton`, `Set`, `Stretch`.
- Resolución de referencia 1080×1750 con `CanvasScaler` en `ConstantPixelSize` y `scaleFactor` calculado. El boceto mide 390 px de ancho: **1 px del boceto ≈ 2,77 unidades de UI**.
- Texto con `UnityEngine.UI.Text` (legacy); no se introduce TextMeshPro.

## Enfoques considerados

1. **Todo por código** (esquinas e iconos dibujados con primitivas). Sin archivos nuevos, pero iconos toscos y fuente Arial.
2. **Código + imágenes PNG para iconos/fichas + fuentes Inter y Space Grotesk.** ← **Elegido por el usuario.** Fiel al boceto con poco código nuevo; añade ~15 archivos pequeños.
3. **Reescribir en UI Toolkit.** Lo más fiel, pero reescribe ~1.600 líneas con riesgo para lo que ya funciona.

## Cómo se construye (lo decidido)

### Recursos nuevos (`Assets/Resources/UI/`)
- `Icons/<variante>.png` — los 9 iconos del selector, rasterizados desde el SVG del boceto, fondo transparente, 192×192.
- `Tiles/<n>.png` — 4–6 fichas pastel decorativas del fondo (Killer, Clásico, Samurai, Kakuro, Murdoku, Thermo), rasterizadas desde el boceto, ~300×300.
- `Fonts/Inter-Regular|SemiBold|Bold.ttf` y `Fonts/SpaceGrotesk-Bold.ttf` — fuentes OFL de Google Fonts, con su `OFL.txt`.
- Rasterizado *(decisión del implementador)*: Edge/Chrome headless (`--screenshot`, fondo transparente) sobre un HTML que contenga solo el SVG; nada de esto entra en el build.

### Esquinas redondeadas
Un sprite blanco de esquina redondeada generado en tiempo de ejecución (`Texture2D` + `Sprite.Create` con borde para 9-slice). Las `Image` de tarjetas/botones usan `Image.Type.Sliced`; el radio se ajusta con `pixelsPerUnitMultiplier`. Un helper `Round(Image img, float radius)`.

### Paleta (sustituye a la actual)
Fondo `#F7F7FB` · tinta `#1B1F3B` · texto secundario `#4B5070` · acento `#4F46E5` / oscuro `#4338CA` · borde `#E4E6F2` · tarjeta `#FFFFFF` · continuar `#16A34A` · imposible `#B91C1C`. Pasteles por variante: Clásico `#E3E7FF`, Killer `#FFE3D3`, Murdoku `#FCE7F3`, Kakuro `#DDF3E4`, Samurai `#DFF1FB`, Futoshiki `#FFF1C2`, Thermo `#EDE9FE`, Jigsaw `#DCF5F1`, Sudoku X `#FFE4E9`. Los colores de estado del tablero (seleccionada, relacionada, mismo número, error) se reajustan a la nueva paleta índigo.

### Pantallas
- **Fondo global**: capa bajo todas las pantallas (en `BuildCanvas`, tras el fondo liso) con las fichas `Tiles/*` en los bordes, giradas, opacidad ~0,8; en la partida no tocan el tablero.
- **Menú**: según el boceto A + C. Continuar muestra `Clásico · <nivel> · <tiempo>` y se oculta si no hay partida guardada (como hoy). La ficha Clásico seleccionada (borde acento + ✓). Las 8 bloqueadas: `CanvasGroup.alpha = 0.5`, `interactable = false`, etiqueta «PRONTO». Pulsar una dificultad → `ShowSetup(d)` (sin cambios). El icono ⏱ → `ShowTimes`.
- **Partida**: cabecera con botón «‹ Menú» en píldora blanca, nivel y errores al centro, cronómetro a la derecha en Space Grotesk. Tablero sobre tarjeta blanca redondeada con sombra suave; líneas finas `#C7CCE8`, gruesas `#1B1F3B`. Herramientas (Deshacer, Notas, Borrar, Pista) como tarjetas blancas redondeadas; teclado 1–9 como tarjetas blancas con número índigo grande. Toast de castigo rojo redondeado. Rayos y temblor siguen funcionando (`boardRect`/`BoardPos`).
- **Castigos**: filas como tarjetas redondeadas; casilla de verificación redondeada en acento; etiqueta «en este nivel» como chip; botón Empezar en acento.
- **Mejores tiempos**: pestañas de nivel como chips redondeados (activa en acento), filas en tarjetas; la mejor en verde claro.
- **Victoria y carga**: tarjeta blanca redondeada sobre velo; botones con el mismo estilo.

## Lo que queda al implementador

- Medidas exactas de pantallas distintas del menú (siguiendo el estilo descrito).
- Elección de qué fichas decorativas van en cada borde y su opacidad en la partida.
- Si los iconos de herramientas llevan icono además de texto (opcional; si se añaden, también como PNG).

## Verificación

Compilar sin errores en Unity, probar en el Editor (Game view vertical) el flujo completo y los castigos más visuales (tablero oculto, letras, rayos), generar el APK e instalarlo en el S22 por `adb`.
