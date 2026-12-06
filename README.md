# Sudoku (Unity 2D, Android)

Juego de sudoku 2D para Android hecho en Unity 6 (6000.6.7f1). Toda la interfaz se construye por código al arrancar (`Assets/Scripts`).

## Características

- 6 niveles: Muy fácil, Fácil, Medio, Difícil, Experto e Imposible (sudoku mínimo de ~22 pistas, solución única y que no se resuelve solo con jugadas obvias).
- Tiempos guardados al terminar, en una lista por nivel.
- Notas, deshacer, borrar y pistas.
- Sonido al completar una fila, columna o caja, y lluvia de estrellas al ganar.
- Castigos: cada error aplica un castigo, más severo según el nivel. Antes de empezar se eligen los castigos activos; con los 12 activos hay 10 pistas, y las pistas bajan en proporción a los castigos desactivados.

## Murdoku

Segundo juego disponible del selector, desbloqueado desde el principio. Un plano con habitaciones, objetos y ventanas: hay que colocar a cada persona, una por fila y por columna, siguiendo las pistas; el asesino es quien quedó a solas con la víctima.

- 30 casos por cada uno de los 6 niveles (3 rondas por las 10 ambientaciones): 180 en total, siempre los mismos y con solución única.
- Tamaño del plano: 5×5, 6×6, 7×7, 8×8, 9×9 y 9×9 (Imposible usa pistas más indirectas).
- Los iconos de los objetos (`Assets/Resources/Murdoku/Objects`) se generan con Blender: `blender -b -P tools/murdoku_icons.py`.
- Todos los casos tienen ventanas en las paredes exteriores y al menos una pista sobre ellas sin la cual no se resuelven.
- 3 pistas de ayuda por caso. Las gemas se ganan solo la primera vez que se resuelve cada caso.

## Meowdoku

Disponible desde el principio. Un gato en cada fila, columna y zona de color, sin que dos se toquen (tampoco en diagonal).

- 6 niveles: de 5×5 a 10×10. Los tableros se generan al jugar, con solución única y sin necesidad de adivinar. Desde Difícil no hay zonas de una sola casilla (Fácil y Medio admiten una, Muy fácil dos).
- Un toque pone o quita una ×; dos toques seguidos ponen un gato. Un gato mal puesto cuesta una de las 3 vidas.
- 3 pistas por tablero, × automáticas opcionales y una partida guardada por nivel.
- Un gato mal puesto deja una × roja que no se puede quitar.
- Gatos, corazón y las × hechos con Blender: `blender -b -P tools/meowdoku_icons.py`.

## Kakuro y KenKen

Disponibles desde el principio, con 6 niveles cada uno. Los tableros se generan al jugar y tienen solución única.

- Kakuro: de 5×5 a 10×10 (contando la franja de pistas).
- KenKen: de 3×3 a 8×8, con sumas, restas, multiplicaciones y divisiones según el nivel.
- Notas, 3 pistas por tablero, números equivocados en rojo y una partida guardada por nivel.
- Código en `Assets/Scripts/Numbers/`.

## Perfil y avatar 3D

El botón con la cara, en el menú, abre el perfil: apodo, nombre, estadísticas, cuenta, el editor del personaje (sexo, cara, pelo, ojos, cejas, nariz, boca, orejas, barba, lentes y cuerpo), el **vestuario** y **amigos**. El personaje tiene una animación de reposo y se gira arrastrando.

- **Vestuario:** prendas de arriba (con color y estampado), de abajo, calzado, gorros y accesorios, guantes y espalda.
- **Amigos y perfiles** (requiere sesión): cada jugador tiene un código (su PlayerId). Con él se ve su personaje vestido y se le pide amistad (Unity Friends).
- Con sesión iniciada se publican el apodo y el personaje (Cloud Save, acceso público, clave `profile`). El nombre completo no se publica.
- El modelo (`Assets/Resources/Avatar3D/avatar.fbx`) se genera con Blender: `blender -b -P tools/avatar_3d.py`. No se edita a mano.
- Cada variante es un objeto `Parte_indice` (la ropa, `Prenda_indice_sexo_complexion`) y los colores se aplican por nombre de material; el código está en `Assets/Scripts/Profile/`.

## Niveles

Cada partida ganada da experiencia (Muy fácil 20, Fácil 40 … Imposible 120; en Murdoku solo la primera vez de cada caso). Pasar del nivel N al siguiente cuesta 100 + 50·(N−1). Al completar la barra aparece la felicitación con el botón «Nivel XX»: muestra un anuncio (salvo con «quitar anuncios») y después aplica la subida. Si no hay anuncio disponible, el nivel se aplica igual. Se guarda solo en el dispositivo (`Levels.cs`, `LevelUi.cs`).

## Guardado en la nube

Con la sesión iniciada, los datos del jugador (gemas, desbloqueos, nivel y experiencia, tiempos y récords, partidas a medias, ajustes y perfil) se guardan en el espacio privado de Unity Cloud Save: al iniciar sesión, al salir o volver a la app, cada 20 s si hay cambios y antes de cerrar sesión. Sin sesión quedan en el dispositivo y se suben al iniciarla. Un dato nuevo del jugador debe añadirse a `CloudData.Keys`.

Las compras con dinero piden sesión iniciada y los datos ya unidos a la cuenta; la compra se sube en cuanto se entrega.

## Scripts

| Archivo | Contenido |
|---|---|
| `SudokuPuzzle.cs` | Generador y solucionador (solución única, niveles, sudoku alrededor de números fijos). |
| `SudokuGame.cs` | Interfaz, lógica de partida, castigos, pistas, sonido y efectos. |
| `Punishments.cs` | Lista de castigos y tramos por nivel. |
| `TimeStore.cs` | Tiempos por nivel (PlayerPrefs). |
| `Murdoku/MurdokuScenario.cs` | Las 10 ambientaciones: habitaciones, personajes y objetos. |
| `Murdoku/MurdokuPuzzle.cs` | Generador, pistas y solucionador de Murdoku. |
| `Murdoku/MurdokuGame.cs` | Lista de casos, plano y partida de Murdoku. |
| `Meowdoku/MeowdokuPuzzle.cs` | Generador, solucionador y medida de dificultad de Meowdoku. |
| `Meowdoku/MeowdokuGame.cs` | Partida de Meowdoku. |

## Compilar para Android

Abrir el proyecto en Unity, *File > Build Profiles > Android*, *Switch Platform* y *Build* (requiere Android Build Support).
