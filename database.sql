-- =====================================================================
-- database.sql - Práctica 3 Desarrollo de Interfaces
-- Catálogo de videojuegos: acceso a BBDD MySQL
-- Ejecutar completo en MySQL Workbench (como root) o desde consola:
--     mysql -u root -p < database.sql
-- =====================================================================

-- Se borra y se vuelve a crear para poder repetir el script sin errores.
-- OJO: elimina la base de datos si ya existía.
DROP DATABASE IF EXISTS catalogo_videojuegos;

CREATE DATABASE catalogo_videojuegos CHARACTER SET utf8mb4;
USE catalogo_videojuegos;

CREATE TABLE Usuarios (
    id             INT AUTO_INCREMENT PRIMARY KEY,
    nombre_usuario VARCHAR(50)  NOT NULL,
    -- utf8mb4_bin compara byte a byte: la contraseña distingue mayúsculas
    -- y minúsculas ("DAM" no vale para "dam").
    password       VARCHAR(255) NOT NULL COLLATE utf8mb4_bin,
    -- No se permiten nombres de usuario repetidos. Si se intenta,
    -- MySQL devuelve el error 1062, que la aplicación captura.
    CONSTRAINT uq_usuarios_nombre UNIQUE (nombre_usuario)
);

-- Usuarios de prueba (los mismos que tenía la aplicación en memoria)
INSERT INTO Usuarios (nombre_usuario, password) VALUES
    ('admin',  '1234'),
    ('alumno', 'dam');

-- Usuario de MySQL que usa la aplicación, solo con los permisos necesarios
DROP USER IF EXISTS 'catalogo_app'@'localhost';
CREATE USER 'catalogo_app'@'localhost' IDENTIFIED BY 'Catalogo_2025!';
GRANT SELECT, INSERT ON catalogo_videojuegos.Usuarios TO 'catalogo_app'@'localhost';

SELECT * FROM Usuarios;

-- =====================================================================
-- Práctica 4 - Catálogo: interfaz natural y componentes
-- Tabla Juegos con los videojuegos que muestra la Home (una TarjetaJuego
-- por fila). Todo lo anterior (Práctica 3) se mantiene sin cambios.
-- =====================================================================

-- IF NOT EXISTS: este bloque también se puede ejecutar suelto sobre una BD
-- que ya exista, sin errores.
CREATE TABLE IF NOT EXISTS Juegos (
    Id          INT AUTO_INCREMENT PRIMARY KEY,
    Titulo      VARCHAR(100)  NOT NULL,
    Plataforma  VARCHAR(50)   NOT NULL,
    -- DECIMAL y no FLOAT: los precios se guardan exactos (59.99 es 59.99)
    Precio      DECIMAL(6,2)  NOT NULL,
    -- Nombre del archivo dentro de la carpeta Caratulas de la aplicación.
    -- NULL = sin carátula: la tarjeta muestra la imagen "Sin carátula".
    Caratula    VARCHAR(255)  NULL,
    Descripcion TEXT          NULL,
    -- Un mismo juego no se repite en la misma plataforma. Junto con
    -- INSERT IGNORE evita duplicar las filas si el bloque se ejecuta dos veces.
    CONSTRAINT uq_juegos_titulo_plataforma UNIQUE (Titulo, Plataforma),
    CONSTRAINT ck_juegos_precio CHECK (Precio >= 0)
);

-- 8 juegos de prueba: plataformas distintas y precios con decimales
INSERT IGNORE INTO Juegos (Titulo, Plataforma, Precio, Caratula, Descripcion) VALUES
    ('Elden Ring', 'PC', 59.99, 'elden_ring.png',
     'Rol y acción en mundo abierto: explora las Tierras Intermedias y enfréntate a semidioses en combates exigentes.'),
    ('EA Sports FC 27', 'PlayStation 5', 69.99, 'fc27.jpg',
     'El simulador de fútbol con las ligas y los clubes oficiales, modo Carrera y Ultimate Team.'),
    ('Rainbow Six Siege', 'Xbox Series X', 19.95, 'rainbow.jpg',
     'Shooter táctico por equipos en el que la planificación y la destrucción del escenario deciden cada ronda.'),
    ('Hollow Knight', 'Nintendo Switch', 14.79, 'hollow_knight.png',
     'Metroidvania de acción en 2D dibujado a mano: recorre el reino subterráneo de Hallownest.'),
    ('Minecraft', 'PC', 29.99, 'minecraft.png',
     'Construye, explora y sobrevive en un mundo de bloques infinito, solo o con amigos.'),
    ('Mario Kart 8 Deluxe', 'Nintendo Switch', 49.95, 'mario_kart_8.png',
     'Carreras de karts con 48 circuitos, objetos y multijugador local y en línea.'),
    ('Forza Horizon 5', 'Xbox Series X', 39.99, 'forza_horizon_5.png',
     'Conducción en mundo abierto por los paisajes de México con cientos de coches reales.'),
    ('Gran Turismo 7', 'PlayStation 5', 44.90, 'gran_turismo_7.png',
     'Simulador de conducción con más de 400 coches, circuitos reales y modo campaña.');

-- La aplicación solo necesita leer el catálogo
GRANT SELECT ON catalogo_videojuegos.Juegos TO 'catalogo_app'@'localhost';

SELECT Id, Titulo, Plataforma, Precio, Caratula FROM Juegos ORDER BY Id;
