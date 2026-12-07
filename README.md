# GameStation

Aplicación de escritorio desarrollada en **WPF (.NET)** con persistencia en **MySQL** (`gamestation`) y una biblioteca de controles reutilizable (**`GameStation.Componentes`**). Combina una interfaz de estética oscura con control híbrido mediante voz (`System.Speech`), atajos de teclado y ratón.

## Arquitectura y módulos

* **Acceso y seguridad (`Views/LoginWindow.xaml(.cs)`):** Gestiona el inicio de sesión y el alta de nuevas cuentas en la tabla `Usuarios`. Incluye un alternador para mostrar u ocultar la contraseña mediante iconos vectoriales (`Path`) y un sistema de bloqueo temporal tras intentos fallidos con actualización de la cuenta atrás cada segundo a través de `DispatcherTimer`.
* **Base de datos y acceso a datos (`Data/DatabaseHelper.cs` y `database.sql`):** Centraliza las operaciones contra MySQL (`gamestation`) mediante conexiones y lectores de datos (`MySqlDataReader`). Administra:
  * `Usuarios`: credenciales y cuentas registradas.
  * `Juegos`: catálogo de títulos con restricción `UNIQUE` en `titulo`, plataforma, precio y rutas/URIs de imágenes (`imagen_grid` e `imagen_banner`).
  * `BibliotecaUsuario`: relación de juegos poseídos por cada usuario, con filtrado en tiempo real y prevención de compras duplicadas de títulos ya adquiridos.
  * `CarritoUsuario`: gestión de los juegos añadidos al carrito para el usuario activo.
* **Biblioteca de componentes (`GameStation.Componentes/`):** Proyecto WPF independiente que define el control `TarjetaJuego` y los argumentos de evento `CarritoEventArgs`. Cada tarjeta muestra la carátula/banner, título, plataforma y precio, y notifica a la ventana principal cuando se añade un juego al carrito.
* **Ventana principal y carrito (`Views/MainWindow.xaml(.cs)` y `Views/CarritoWindow.xaml(.cs)`):** Organiza la navegación por secciones (*Tienda*, *Biblioteca*, *Comunidad*, *Soporte*, *Perfil*), la búsqueda y selección de juegos, y la ventana modal/independiente del carrito con cálculo automático del número de juegos y del importe total, eliminación individual, vaciado y compra.
* **Asistente de voz y ayuda (`Servicios/AsistenteVozService.cs` y `Views/ComandosWindow.xaml(.cs)`):** Integra reconocimiento de voz y síntesis de habla con `System.Speech` para ejecutar acciones y recibir respuestas verbales, junto con la ventana `ComandosWindow` para consultar los comandos disponibles.

## Cómo se usa

### 1. Inicio de sesión y registro
1. Al abrir la aplicación se muestra **`LoginWindow`**.
2. Introduce tu **nombre de usuario** y **contraseña** (puedes pulsar el botón del ojo para inspeccionar o volver a ocultar la contraseña).
3. Pulsa **Iniciar sesión** para entrar en la aplicación o **Nuevo usuario** para registrar una cuenta nueva en `Usuarios`. Si superas el límite de intentos fallidos, se activa el bloqueo temporal y el mensaje se actualiza cada segundo hasta que expire el tiempo.

### 2. Navegar por la Tienda y gestionar el Carrito
1. En **`MainWindow`**, entra en la pestaña **Tienda** para ver los juegos cargados desde MySQL (con sus imágenes de banner, plataforma y precio).
2. Selecciona un juego o pulsa **+ Carrito** en su tarjeta (o usa los botones de selección de la cabecera si están visibles) para añadirlo al carrito. El contador y el importe total se actualizan en tiempo real.
3. Abre **Carrito** para revisar los juegos incluidos, ver el total acumulado, **Quitar** un juego concreto, **Vaciar** el carrito por completo o **Comprar** (comprobando que no intentes comprar títulos que ya tengas en tu biblioteca).

### 3. Consultar y filtrar tu Biblioteca
1. Accede a la pestaña **Biblioteca** para ver únicamente los juegos asociados a tu usuario en `BibliotecaUsuario`.
2. Escribe en el cuadro de búsqueda para filtrar tus juegos al instante o selecciona un juego para ver su detalle.

### 4. Usar comandos de voz y atajos
1. Con el micrófono activo en la barra inferior (o usando **Pausar / Activar Mic**), pronuncia comandos como *"tienda"*, *"biblioteca"*, *"ver carrito"*, *"abrir carrito"*, *"vaciar carrito"* o *"salir"*, o consulta la lista completa en **Ver comandos** (`ComandosWindow`).
2. También puedes desplazarte y actuar con el teclado (por ejemplo, flechas de dirección, `Enter` para confirmar selección, `Esc` para cerrar ventanas o volver y atajos de búsqueda como `Ctrl+F`) además del ratón.

## Configuración y puesta en marcha

1. **Preparar MySQL:** Inicia el servidor MySQL (`localhost:3306`) y ejecuta `database.sql` para crear la base de datos `gamestation` y sus tablas (`Usuarios`, `Juegos`, `BibliotecaUsuario`, `CarritoUsuario`) junto con los datos iniciales. Ajusta la cadena de conexión en `Data/DatabaseHelper.cs` si utilizas credenciales distintas.
2. **Compilar y ejecutar:** Abre la solución en Visual Studio, verifica que existan las referencias a `MySql.Data`, `System.Speech` y al proyecto `GameStation.Componentes`, compila (`Ctrl+Shift+B`) y ejecuta (`F5`).