CREATE DATABASE IF NOT EXISTS gamestation;
USE gamestation;

CREATE TABLE IF NOT EXISTS Usuarios (
    id INT AUTO_INCREMENT PRIMARY KEY,
    nombre_usuario VARCHAR(50) NOT NULL UNIQUE,
    password VARCHAR(255) NOT NULL
);

CREATE TABLE IF NOT EXISTS Juegos (
    id INT AUTO_INCREMENT PRIMARY KEY,
    titulo VARCHAR(100) NOT NULL UNIQUE,
    plataforma VARCHAR(50) NOT NULL,
    precio DECIMAL(10, 2) NOT NULL,
    imagen_grid VARCHAR(255) NOT NULL,
    imagen_banner VARCHAR(255) NOT NULL
);

CREATE TABLE IF NOT EXISTS BibliotecaUsuario (
    usuario_id INT NOT NULL,
    juego_id INT NOT NULL,
    fecha_adquisicion DATETIME DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (usuario_id, juego_id),
    CONSTRAINT fk_bib_usuario FOREIGN KEY (usuario_id) REFERENCES Usuarios(id) ON DELETE CASCADE,
    CONSTRAINT fk_bib_juego FOREIGN KEY (juego_id) REFERENCES Juegos(id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS CarritoUsuario (
    id INT AUTO_INCREMENT PRIMARY KEY,
    usuario_id INT NOT NULL,
    juego_id INT NOT NULL,
    creado_en TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_carrito_usuario FOREIGN KEY (usuario_id) REFERENCES Usuarios(id) ON DELETE CASCADE,
    CONSTRAINT fk_carrito_juego FOREIGN KEY (juego_id) REFERENCES Juegos(id) ON DELETE CASCADE
);

INSERT IGNORE INTO Usuarios (nombre_usuario, password)
VALUES
    ('raul', '1234'),
    ('admin', 'admin123');

INSERT IGNORE INTO Juegos (titulo, plataforma, precio, imagen_grid, imagen_banner) VALUES
('Minecraft', 'PC', 29.99, 'pack://application:,,,/Resources/Images/Grid/Minecraft.jpg', 'pack://application:,,,/Resources/Images/Banner/Minecraft.jpg'),
('EA Sports FC 27', 'PC', 69.99, 'pack://application:,,,/Resources/Images/Grid/FC27.jpg', 'pack://application:,,,/Resources/Images/Banner/FC27.jpg'),
('Grand Theft Auto V', 'PC', 29.99, 'pack://application:,,,/Resources/Images/Grid/GTAV.jpg', 'pack://application:,,,/Resources/Images/Banner/GTAV.jpg'),
('Cyberpunk 2077', 'PC', 59.99, 'pack://application:,,,/Resources/Images/Grid/Cyberpunk.jpg', 'pack://application:,,,/Resources/Images/Banner/Cyberpunk.jpg'),
('Counter-Strike 2', 'PC', 0.00, 'pack://application:,,,/Resources/Images/Grid/CS2.jpg', 'pack://application:,,,/Resources/Images/Banner/CS2.jpg'),
('Overwatch', 'PC', 0.00, 'pack://application:,,,/Resources/Images/Grid/Overwatch.jpg', 'pack://application:,,,/Resources/Images/Banner/Overwatch.jpg'),
('Grand Theft Auto VI', 'PC', 79.99, 'pack://application:,,,/Resources/Images/Grid/GTAVI.jpg', 'pack://application:,,,/Resources/Images/Banner/GTAVI.jpg'),
('World of Warcraft', 'PC', 14.99, 'pack://application:,,,/Resources/Images/Grid/WoW.jpg', 'pack://application:,,,/Resources/Images/Banner/WoW.jpg');

-- Biblioteca inicial de ejemplo para 'raul'
INSERT IGNORE INTO BibliotecaUsuario (usuario_id, juego_id)
SELECT u.id, j.id
FROM Usuarios u
JOIN Juegos j ON j.titulo IN ('Minecraft', 'Grand Theft Auto V', 'Counter-Strike 2')
WHERE u.nombre_usuario = 'raul';

-- Biblioteca inicial de ejemplo para 'admin'
INSERT IGNORE INTO BibliotecaUsuario (usuario_id, juego_id)
SELECT u.id, j.id
FROM Usuarios u
JOIN Juegos j ON j.titulo IN ('Minecraft', 'EA Sports FC 27', 'Grand Theft Auto V', 'Cyberpunk 2077', 'Counter-Strike 2')
WHERE u.nombre_usuario = 'admin';