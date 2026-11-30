-- The Last Gambit: base de datos SQLite (Practica 3)
-- Archivo en el telefono: ajedrez.db (Application.persistentDataPath)
-- Lo crea y lo llena Assets/AjedrezAR/Scripts/Game/BaseDatos.cs

PRAGMA foreign_keys = ON;

-- Los 4 niveles de la campaña
CREATE TABLE IF NOT EXISTS NivelCampana (
    Nivel        INTEGER PRIMARY KEY,
    Completado   INTEGER NOT NULL DEFAULT 0,
    MejorJugadas INTEGER
);

-- Una fila por partida terminada
CREATE TABLE IF NOT EXISTS Partida (
    Id           INTEGER PRIMARY KEY AUTOINCREMENT,
    Fecha        TEXT    NOT NULL,
    Modo         TEXT    NOT NULL,                 -- Libre, Campana o DosJugadores
    Nivel        INTEGER REFERENCES NivelCampana(Nivel),
    Resultado    TEXT    NOT NULL,                 -- Victoria, Derrota o Tablas (de las blancas)
    Jugadas      INTEGER NOT NULL,
    DificultadIA INTEGER NOT NULL
);

INSERT OR IGNORE INTO NivelCampana (Nivel) VALUES (1), (2), (3), (4);

-- Al terminar una partida
INSERT INTO Partida (Fecha, Modo, Nivel, Resultado, Jugadas, DificultadIA)
VALUES ('2026-11-30 09:10:00', 'Campana', 1, 'Victoria', 2, 2);

-- Si fue victoria en la campaña, se marca el nivel y se guarda el mejor numero de jugadas
UPDATE NivelCampana
SET Completado = 1,
    MejorJugadas = CASE WHEN MejorJugadas IS NULL OR 2 < MejorJugadas THEN 2 ELSE MejorJugadas END
WHERE Nivel = 1;

-- Estadisticas que se muestran al terminar
SELECT COUNT(*) FROM Partida;
SELECT COUNT(*) FROM Partida WHERE Resultado = 'Victoria';
SELECT COUNT(*) FROM NivelCampana WHERE Completado = 1;

-- Historial con el nombre del nivel
SELECT p.Fecha, p.Modo, p.Nivel, p.Resultado, p.Jugadas
FROM Partida p
ORDER BY p.Id DESC
LIMIT 10;
