# GameStation – Catálogo de videojuegos

## Descripción

GameStation es una aplicación de escritorio desarrollada en C# con WPF que simula una plataforma de videojuegos. Permite a los usuarios iniciar sesión, crear cuentas y acceder a una interfaz donde pueden consultar un catálogo de videojuegos.

El proyecto utiliza una base de datos MySQL para gestionar los usuarios y sus credenciales.

## Tecnologías utilizadas

- **C#** – Lenguaje de programación.
- **WPF** – Desarrollo de la interfaz gráfica.
- **XAML** – Diseño de ventanas y componentes visuales.
- **MySQL** – Sistema de gestión de bases de datos.
- **MySql.Data** – Conector de MySQL para .NET.
- **Visual Studio 2022** – Entorno de desarrollo.

## Funcionalidades principales

- Inicio de sesión mediante usuario y contraseña.
- Registro de nuevos usuarios.
- Comprobación de usuarios duplicados.
- Validación de campos obligatorios.
- Conexión con una base de datos MySQL.
- Consulta de credenciales mediante sentencias SQL parametrizadas.
- Control de errores cuando la base de datos no está disponible.
- Protección frente a intentos de inyección SQL.
- Catálogo visual de videojuegos.
- Cierre de sesión y salida de la aplicación.

## Base de datos

El proyecto utiliza una base de datos MySQL llamada `raulinterfaces`.

La tabla principal es `Usuarios` y contiene los siguientes campos:

| Campo | Descripción |
|---|---|
| id | Identificador del usuario. |
| nombre_usuario | Nombre de usuario único. |
| password | Contraseña del usuario. |

Para configurar la base de datos:

1. Instalar MySQL Server y MySQL Workbench.
2. Ejecutar el script `database.sql`.
3. Configurar la cadena de conexión en `DatabaseHelper.cs`.
4. Comprobar que el servicio MySQL está iniciado.

## Instalación y ejecución

1. Descargar o clonar el repositorio.
2. Abrir la solución con Visual Studio 2022.
3. Instalar el paquete NuGet `MySql.Data` si no está instalado.
4. Configurar la conexión con la base de datos.
5. Ejecutar el script SQL para crear la base de datos y la tabla.
6. Establecer el proyecto principal como proyecto de inicio.
7. Ejecutar la aplicación.

## Estructura del proyecto

- **ProyectoRaul:** aplicación principal y ventanas de la interfaz.
- **DatabaseHelper.cs:** gestión de la conexión y consultas a MySQL.
- **LoginWindow:** ventana de inicio de sesión y registro.
- **MainWindow:** interfaz principal de la aplicación.
- **database.sql:** script de creación de la base de datos.

## Objetivo del proyecto

El objetivo es desarrollar una aplicación de escritorio que permita trabajar con interfaces gráficas, programación orientada a objetos, acceso a bases de datos y gestión de usuarios mediante C# y WPF.

---

**Autor:** Raúl Velilla López  
**Proyecto:** GameStation  
**Módulo:** Desarrollo de Interfaces
