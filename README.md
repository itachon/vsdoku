# Sudoku (Unity 2D, Android)

Juego de sudoku 2D para Android hecho en Unity 6 (6000.6.7f1). Toda la interfaz se construye por código al arrancar (`Assets/Scripts`).

## Características

- 6 niveles: Muy fácil, Fácil, Medio, Difícil, Experto e Imposible (sudoku mínimo de ~22 pistas, solución única y que no se resuelve solo con jugadas obvias).
- Tiempos guardados al terminar, en una lista por nivel.
- Notas, deshacer, borrar y pistas.
- Sonido al completar una fila, columna o caja, y lluvia de estrellas al ganar.
- Castigos: cada error aplica un castigo, más severo según el nivel. Antes de empezar se eligen los castigos activos; con los 12 activos hay 10 pistas, y las pistas bajan en proporción a los castigos desactivados.

## Scripts

| Archivo | Contenido |
|---|---|
| `SudokuPuzzle.cs` | Generador y solucionador (solución única, niveles, sudoku alrededor de números fijos). |
| `SudokuGame.cs` | Interfaz, lógica de partida, castigos, pistas, sonido y efectos. |
| `Punishments.cs` | Lista de castigos y tramos por nivel. |
| `TimeStore.cs` | Tiempos por nivel (PlayerPrefs). |

## Compilar para Android

Abrir el proyecto en Unity, *File > Build Profiles > Android*, *Switch Platform* y *Build* (requiere Android Build Support).
