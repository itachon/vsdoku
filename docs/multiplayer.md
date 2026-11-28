# Multiplayer: batallas 1 vs 1

Plan para añadir al Sudoku (VSDoku) un modo de batallas en vivo entre dos personas, con:

- **Salas personalizadas:** privadas, se entra con un código.
- **Salas generales:** públicas, aparecen en una lista y cualquiera puede unirse.
- **Batalla rápida:** emparejamiento automático con un rival desconocido.

Estado a 27-11-2026. Requisito ya cumplido: **login obligatorio** con Unity Player Accounts, así que cada jugador tiene una identidad estable (`PlayerId`).

---

## 1. Diseño del juego

### Formato: carrera en el mismo sudoku
- Los dos jugadores resuelven **el mismo sudoku** a la vez.
- **Gana** quien lo completa primero sin errores pendientes.
- Cada uno ve **su propio tablero**; del rival solo ve el progreso (barra de % y un minitablero de casillas llenas, **sin números**, para que no se pueda copiar).

### Castigos como ataques
- **Error propio:** te castiga a ti, como en el modo individual.
- **Completar una fila, columna o caja:** lanza un castigo al **rival** (teclado bloqueado, números como letras, tablero oculto, borrar notas...).
- El castigo que se lanza sale del tramo de la dificultad elegida para la batalla.
- **Castigos que no sirven en batalla:** "Sudoku nuevo con tus números" rompe la regla de "mismo sudoku para los dos". Hay que quitarlo o sustituirlo en este modo. "Se borran números originales" cambia el sudoku de un solo jugador: revisar si se mantiene.

### Reglas a decidir
- [ ] Dificultad: la elige el creador de la sala; en batalla rápida, se empareja por dificultad.
- [ ] ¿Límite de tiempo? (Por ejemplo 15 min; si nadie termina, gana quien tenga más casillas correctas.)
- [ ] ¿Límite de errores? (Por ejemplo, a los 5 errores pierdes.)
- [ ] ¿Pistas permitidas en batalla? Recomendado: no, o muy pocas.
- [ ] **Desconexión:** si el rival no vuelve en 30 s, ganas tú.
- [ ] **Abandono:** cuenta como derrota.
- [ ] **Revancha:** los dos aceptan, mismo rival, sudoku nuevo.

---

## 2. Arquitectura técnica

Todo sobre **Unity Gaming Services (UGS)**, porque el proyecto ya está vinculado a Unity Cloud y usa su autenticación.

| Pieza | Servicio / paquete | Para qué |
|---|---|---|
| Identidad | **Authentication** + Player Accounts (ya hecho) | Saber quién es cada jugador |
| Salas | **Multiplayer Services** (`com.unity.services.multiplayer`), API de *Sessions* | Crear salas privadas con código, listar salas públicas y emparejar |
| Conexión | **Relay** (incluido en Sessions) | Conectar los dos móviles sin servidor propio ni abrir puertos |
| Emparejamiento | **Matchmaker** (incluido en Sessions) | Batalla rápida 1 vs 1 por dificultad y nivel |
| Mensajes en partida | **Netcode for GameObjects** (`com.unity.netcode.gameobjects`) | Enviar jugadas, castigos y fin de partida entre los dos |
| Validación y anti-trampas | **Cloud Code** | El servidor guarda la solución y valida cada número |
| Ranking | **Leaderboards** | Clasificación por victorias o puntos ELO |
| Historial y estadísticas | **Cloud Save** | Victorias, derrotas y racha por jugador |

### Quién manda en la partida
- **Opción A (fase 1, más simple):** el **anfitrión** (el que crea la sala) genera el sudoku y arbitra la partida. El rival recibe el sudoku y le envía sus jugadas. Riesgo: el anfitrión podría hacer trampas.
- **Opción B (fase 3, recomendada para salas públicas y ranking):** **Cloud Code** genera el sudoku, guarda la solución en el servidor y valida cada número. Ningún móvil conoce la solución, así que no se puede leer ni falsear.

Empezar por A para validar que el modo es divertido y pasar a B antes de abrir el ranking.

---

## 3. Mensajes de la partida

Una batalla de sudoku envía pocos mensajes (eventos, no posiciones a 60 fps). Mensajes mínimos (RPC de Netcode o mensajes propios):

| Mensaje | De → a | Contenido |
|---|---|---|
| `MatchStart` | anfitrión → ambos | semilla o sudoku, dificultad, hora de inicio, reglas |
| `Countdown` | anfitrión → ambos | 3, 2, 1... |
| `PlaceNumber` | jugador → anfitrión / servidor | casilla, número, hora |
| `PlaceResult` | anfitrión / servidor → jugador | correcto o error |
| `Progress` | anfitrión → rival | casillas llenas (sin valores), errores |
| `Attack` | anfitrión → rival | castigo a aplicar |
| `MatchEnd` | anfitrión → ambos | ganador, motivo (terminó, tiempo, abandono, desconexión), tiempos |
| `Rematch` | jugador → anfitrión | pide revancha |

---

## 4. Cambios necesarios en el código actual

### 4.1 Sudoku determinista
- `SudokuPuzzle` usa `UnityEngine.Random`. Para que los dos jugadores tengan el mismo sudoku:
  - o el anfitrión / servidor genera el sudoku y envía las pistas (recomendado: más simple y no depende de la versión del código);
  - o se genera con una **semilla** compartida usando `System.Random(seed)` en todo el generador.

### 4.2 Separar lógica e interfaz
- `SudokuGame.cs` mezcla interfaz, reglas, castigos y guardado. Hay que extraer:
  - **`GameState`**: tablero, pistas, solución, notas, errores, tiempo;
  - **`GameRules`**: colocar número, detectar error, unidades completadas, victoria;
  - **`PunishmentSystem`**: elegir y aplicar castigos;
  - **`SudokuGame`**: solo interfaz.
- Así un castigo puede llegar **desde la red** (ataque del rival) y no solo de un error propio, y una jugada puede validarse en el servidor.

### 4.3 Castigos remotos
- `ApplyPunishment` ya es casi reutilizable: añadir un punto de entrada `ReceiveAttack(Punishment p)` que lo aplique y lance la animación del tema.
- Adaptar o quitar `NewPuzzle` (y revisar `RemoveGivens`) en modo batalla.

### 4.4 Modo de partida
- Añadir un modo `Solo | Batalla`. En batalla:
  - sin guardar partida para "Continuar";
  - sin deshacer, o con límites;
  - sin pausa;
  - tiempos fuera de la tabla de récords individual.

---

## 5. Pantallas nuevas

1. **Menú Multijugador** (desde el menú principal):
   - Batalla rápida
   - Salas generales
   - Crear sala privada
   - Unirse con código
2. **Batalla rápida:** "Buscando rival..." con botón de cancelar y tiempo de espera.
3. **Salas generales:** lista de salas públicas abiertas (nombre, dificultad, jugadores 1/2), botón actualizar y botón "Crear sala pública".
4. **Crear sala:** dificultad, castigos activos, privada o pública. Al crear, muestra el **código** de 6 letras para compartir.
5. **Unirse con código:** campo de texto y botón entrar.
6. **Sala de espera:** los dos jugadores, botón "Listo" y salir. Cuando los dos están listos, cuenta atrás.
7. **Partida de batalla:** el tablero actual, más la barra o minitablero del rival y avisos de ataques recibidos y enviados.
8. **Resultado:** ganador, tiempos, errores y botones de revancha o volver al menú.
9. **Perfil / ranking:** victorias, derrotas, racha y posición.

---

## 6. Pasos de implementación

### Fase 0: preparación
1. Commit del estado actual (ver `pendientes.md`).
2. Instalar los paquetes:
   - `com.unity.services.multiplayer` (Sessions: Lobby, Relay y Matchmaker);
   - `com.unity.netcode.gameobjects`;
   - `com.unity.multiplayer.playmode` (Multiplayer Play Mode: probar dos jugadores en el mismo editor).
3. Activar **Lobby**, **Relay** y **Matchmaker** en el proyecto de Unity Cloud (`vsdoku`).

### Fase 1: refactor (sin red)
4. Hacer el sudoku compartible: generar en un lado y enviar las pistas (o usar semilla).
5. Separar `GameState`, `GameRules` y `PunishmentSystem` de `SudokuGame` (sección 4.2).
6. Añadir `ReceiveAttack` y el modo `Batalla`.
7. Probar que el modo individual sigue funcionando igual.

### Fase 2: salas personalizadas (privadas con código)
8. Crear sala privada con la API de Sessions (máximo 2 jugadores) y mostrar el código.
9. Unirse con código.
10. Sala de espera: ver al rival, "Listo" y cuenta atrás.
11. Conexión por Relay y Netcode: el anfitrión envía `MatchStart` con el sudoku.
12. Enviar y recibir jugadas, progreso y fin de partida (sección 3).
13. Ataques: completar una unidad lanza un castigo al rival.
14. Desconexión, abandono y revancha.
15. Probar con Multiplayer Play Mode (dos jugadores en el editor) y luego móvil contra editor.

### Fase 3: salas generales (públicas)
16. Crear sala **pública** con nombre y dificultad visibles.
17. Listar salas públicas abiertas (consulta de Sessions con filtros: dificultad, no llena).
18. Unirse desde la lista y actualizarla.
19. Cerrar o ocultar la sala cuando está llena o la partida empezó.

### Fase 4: batalla rápida (emparejamiento)
20. Configurar en Matchmaker una **cola 1 vs 1** con reglas por dificultad (y por nivel cuando exista el ranking).
21. Botón "Batalla rápida": entra en la cola, espera y cancela.
22. Al emparejar, se crea la sesión y se entra directo a la cuenta atrás.
23. Tiempo máximo de espera: si no hay rival, ofrecer crear sala pública.

### Fase 5: anti-trampas y ranking
24. Pasar la generación y validación del sudoku a **Cloud Code** (opción B de la sección 2).
25. Registrar el resultado de cada batalla en el servidor (no en el móvil).
26. **Leaderboards**: clasificación global y por temporada.
27. Puntos **ELO** (o similar) para emparejar a jugadores de nivel parecido.
28. **Cloud Save**: estadísticas del jugador (victorias, derrotas, racha).

### Fase 6: pulido
29. Avisos de ataques recibidos y enviados, con animaciones del tema.
30. Sonidos de batalla.
31. Reconexión: volver a la partida si se cortó la conexión unos segundos.
32. Notificaciones: "tu amigo te invita a una sala" (opcional).
33. Moderación del nombre visible (nombres ofensivos).

---

## 7. Pruebas

- **Multiplayer Play Mode:** hasta 4 jugadores virtuales en el mismo editor, ideal para depurar.
- **Móvil contra editor:** prueba real de red.
- **Dos móviles**, incluido uno con datos móviles en vez de wifi.
- Casos a probar:
  - [ ] los dos terminan casi a la vez (quién gana);
  - [ ] desconexión de cada jugador a mitad de partida;
  - [ ] cerrar la app en la sala de espera;
  - [ ] sala llena (tercer jugador intenta entrar);
  - [ ] código de sala inválido o caducado;
  - [ ] ataque recibido mientras ya hay otro castigo activo;
  - [ ] revancha aceptada por uno solo.

---

## 8. Costes y límites

- UGS tiene **plan gratuito** para Lobby, Relay, Matchmaker, Cloud Code, Cloud Save y Leaderboards, con límites mensuales por uso. Revisar los límites actuales en el Unity Dashboard antes de lanzar.
- Una batalla de sudoku consume muy poco tráfico (pocos mensajes por partida), así que el coste de Relay por partida es bajo.
- Vigilar el uso en el Dashboard al abrir las salas públicas y la batalla rápida.

---

## 9. Relación con la versión completa

Decidir (ver `pendientes.md`, sección 4):
- [ ] ¿El multijugador es solo para la versión completa, o gratuito con anuncios?
- [ ] Opción intermedia: salas privadas gratis, batalla rápida y ranking solo con la versión completa.
- [ ] No mostrar anuncios **en mitad** de una batalla, solo antes o después.

---

## Resumen del orden

1. Fase 0 y Fase 1: preparación y refactor (base de todo).
2. Fase 2: salas privadas con código. **Primer hito jugable**: valida si el modo es divertido.
3. Fase 3: salas generales.
4. Fase 4: batalla rápida.
5. Fase 5: anti-trampas y ranking (imprescindible antes de abrir el ranking al público).
6. Fase 6: pulido.
