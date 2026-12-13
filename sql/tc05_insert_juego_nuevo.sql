-- =====================================================================
-- TC 05. Alta de un juego nuevo
-- Inserta un juego que NO está en database.sql. Después, en la Home,
-- se pulsa «Recargar catálogo» (o F5) y aparece su tarjeta.
--     mysql -u root -p catalogo_videojuegos < sql/tc05_insert_juego_nuevo.sql
-- =====================================================================
USE catalogo_videojuegos;

INSERT INTO Juegos (Titulo, Plataforma, Precio, Caratula, Descripcion) VALUES
    ('Hades II', 'PC', 29.50, 'hades_2.png',
     'Roguelike de acción: la princesa Melínoe se abre paso por el inframundo para derrotar al Titán del Tiempo.');

-- Comprobación: la fila nueva queda en la tabla
SELECT Id, Titulo, Plataforma, Precio, Caratula FROM Juegos WHERE Titulo = 'Hades II';
