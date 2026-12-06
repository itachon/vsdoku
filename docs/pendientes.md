# Pendientes

Lista de trabajo pendiente del juego Sudoku (VSDoku) para Android.
Estado a 27-11-2026.

---

## 0. Ya hecho (referencia)

- Login obligatorio con **Unity Player Accounts** (correo, Google o Apple), probado en el móvil.
  - Proyecto vinculado a Unity Cloud: `vsdoku` (organización `itachon`, id `23c1bfe8-5a83-4e9f-bcfa-5db8c9711a9a`).
  - Client ID de Player Accounts: `f4670f6f-2d57-4c6a-a39e-8089018ed8e8` (guardado en `Assets/Resources/UnityPlayerAccountSettings.asset`).
  - Código: `Assets/Scripts/Account.cs` y la pantalla de login en `SudokuGame.cs`.
- Corregidos los bugs de castigos (error que pasaba a correcto, casilla seleccionada sin fondo rojo).
- Build de Android por línea de comandos: `Assets/Editor/BuildApk.cs`.

---

## 1. Pendientes inmediatos

- [ ] **Commit** de todos los cambios actuales (login, bugs de castigos, script de build, paquetes nuevos).
- [ ] Probar en el móvil que al **reabrir la app** entra directo al menú sin pedir login.
- [ ] Probar el botón **Cerrar sesión**.
- [ ] Redactar y publicar una **política de privacidad** propia (obligatoria para Player Accounts, anuncios y Google Play).
      Añadirla después a Player Accounts:
      `unity command services.authentication.player_accounts update --privacy-url <url> --project-path <proyecto>`

---

## 2. Google Play Console (lo hace el dueño de la cuenta)

Requisito para cobrar pagos y ganar con anuncios.

- [ ] Crear la cuenta de **Google Play Console** (pago único de 25 USD y verificación de identidad).
- [ ] Crear la app con el paquete `com.araucadev.versudoku`.
- [ ] Crear una **clave de firma de publicación** (keystore) y configurarla en Unity. El APK actual va firmado con la clave de depuración, que Google Play no acepta.
- [ ] Cambiar el build a **AAB** (Android App Bundle), formato que exige Google Play.
- [ ] Subir la primera versión al canal de **pruebas internas**.
- [ ] Configurar el **perfil de pagos** (cuenta bancaria) para poder vender.
- [ ] Rellenar la ficha de la tienda: descripción, capturas, icono, clasificación de contenido y sección de seguridad de datos.

---

## 3. Publicidad antes de cada partida

**Herramienta:** Unity LevelPlay (mediación de anuncios de Unity), anuncio **intersticial** (pantalla completa).

### Configuración (cuentas)
- [ ] Crear la cuenta de **LevelPlay** vinculada a la organización de Unity.
- [ ] Registrar la app y obtener su **App Key**.
- [ ] Crear la unidad de anuncio **intersticial**.

### Código
- [ ] Instalar el paquete **Ads Mediation** (LevelPlay).
- [ ] Inicializar LevelPlay al arrancar, después del login.
- [ ] Mostrar el **consentimiento de privacidad** (anuncios personalizados sí/no). Obligatorio en Europa.
- [ ] Mostrar el intersticial al elegir dificultad, **antes** de empezar la partida.
- [ ] Si no hay anuncio cargado o no hay internet, **empezar la partida igual**. Nunca bloquear el juego por un anuncio.
- [ ] Cargar el siguiente anuncio en segundo plano tras cada uno mostrado.
- [ ] No mostrar anuncios si el jugador tiene la **versión completa**.
- [ ] Probar con **anuncios de prueba** (modo test) antes de publicar.

### Decisión pendiente
- [ ] **Frecuencia:** antes de *cada* partida, o con tope (recomendado: como mucho uno cada 3 minutos, o uno cada 2 partidas).

---

## 4. Pago de la versión completa

**Herramienta:** Unity In-App Purchasing (IAP) sobre **Google Play Billing**.
En Android, Google obliga a usar su sistema de pagos para contenido digital (comisión del 15 % hasta 1 millón USD al año).

### Configuración (Play Console)
- [ ] Crear el producto **no consumible** (se compra una vez), por ejemplo id `version_completa`.
- [ ] Fijar el precio (habitual en puzzles: 1,99 a 4,99 USD).
- [ ] Añadir cuentas de prueba (*license testers*) para comprar sin dinero real.

### Código
- [ ] Instalar el paquete **In-App Purchasing**.
- [ ] Botón **"Versión completa"** en el menú, con el precio que devuelve Google.
- [ ] Al comprar: quitar anuncios y desbloquear todo.
- [ ] Botón **Restaurar compras** (reinstalación o cambio de móvil).
- [ ] Guardar la compra en la cuenta del jugador con **Cloud Save** (Unity Gaming Services), para que la versión completa siga al jugador en cualquier móvil.
- [ ] Validar el recibo de compra: local al principio; en servidor (Cloud Code) más adelante.
- [ ] Probar compra, cancelación y restauración en el canal de pruebas internas.

### Decisiones pendientes
- [ ] **Qué desbloquea la versión completa** además de quitar anuncios. Opciones:
  - todos los temas;
  - las variantes de juego que ahora salen como "PRONTO";
  - más pistas;
  - acceso a los niveles Experto e Imposible;
  - el modo multijugador (ver `multiplayer.md`).
- [ ] **Qué queda en la versión gratuita** y con qué límites.
- [ ] **Precio** final.

---

## 5. Otros pendientes técnicos

- [x] Datos del jugador en **Cloud Save** (con sesión iniciada). Falta probarlo con dos dispositivos.
- [ ] Completar los huecos de `docs/privacidad.html`, publicarla y poner la URL en `Account.PrivacyPolicyUrl`, en Player Accounts y en la ficha de Play.
- [ ] Revisar los **warnings** del build de Android (978 en el último build).
- [ ] Decidir si se publica también en **iOS** (con login de Google es obligatorio ofrecer Apple; ya está cubierto por Player Accounts).
- [ ] Modo **multijugador**: ver `docs/multiplayer.md`.

---

## 6. Perfiles públicos y amigos

- [ ] Probar con **dos cuentas**: ver el perfil del otro, pedir amistad, aceptar y quitar.
- [x] **Eliminar cuenta** desde la app: borra nube, perfil público, amigos y la cuenta del juego. Probado en el editor con un jugador anónimo de prueba (sin amigos).
- [ ] La **política de privacidad** y la ficha de Play deben decir que el apodo y el personaje son visibles para otros jugadores.
- [ ] **Moderar apodos** y permitir denunciar o bloquear jugadores (Google Play lo exige si hay contenido de usuarios).

---

## Orden recomendado

1. Commit de los cambios actuales y política de privacidad.
2. Google Play Console: cuenta, app, firma y pruebas internas.
3. Publicidad con anuncios de prueba (se puede hacer antes de terminar Play Console).
4. Versión completa con IAP y Cloud Save.
5. Multiplayer.
