using System;
using System.IO;
using SQLite;
using UnityEngine;

// =====================================================================================
//  PRACTICA 3: BASE DE DATOS (SQLite)
//
//  Guarda el historial de partidas y el avance de la campaña en el archivo ajedrez.db,
//  que vive en Application.persistentDataPath (en el telefono es una carpeta privada de
//  la app, y el archivo se conserva aunque se cierre el juego).
//
//  Libreria: sqlite-net (paquete com.gilzoide.sqlite-net, ya trae SQLite para Android
//  y Windows). Todo se hace con SQL puro: CREATE TABLE, INSERT, UPDATE y SELECT.
//
//  Tablas:
//    NivelCampana (Nivel PK, Completado, MejorJugadas)   -> los 4 niveles de la campaña
//    Partida (Id PK, Fecha, Modo, Nivel FK, Resultado, Jugadas, DificultadIA)
//                                                         -> una fila por partida terminada
//  Se usa solo desde el hilo principal. Si algo falla (por ejemplo no hay libreria nativa)
//  se avisa en la consola y el juego sigue sin guardar, nunca se cae.
// =====================================================================================
public static class BaseDatos
{
    const string Archivo = "ajedrez.db";
    public const int Niveles = 4;

    static SQLiteConnection db;
    static string resumen = "";
    static bool fallo;

    public static string Ruta
    {
        get { return Path.Combine(Application.persistentDataPath, Archivo); }
    }

    // Abre el archivo (lo crea si no existe) y deja las tablas listas
    static SQLiteConnection Abrir()
    {
        if (db != null) return db;

        SQLiteConnection c = new SQLiteConnection(Ruta);
        c.Execute("PRAGMA foreign_keys = ON");
        c.Execute(
            "CREATE TABLE IF NOT EXISTS NivelCampana (" +
            " Nivel INTEGER PRIMARY KEY," +
            " Completado INTEGER NOT NULL DEFAULT 0," +
            " MejorJugadas INTEGER)");
        c.Execute(
            "CREATE TABLE IF NOT EXISTS Partida (" +
            " Id INTEGER PRIMARY KEY AUTOINCREMENT," +
            " Fecha TEXT NOT NULL," +
            " Modo TEXT NOT NULL," +
            " Nivel INTEGER REFERENCES NivelCampana(Nivel)," +
            " Resultado TEXT NOT NULL," +
            " Jugadas INTEGER NOT NULL," +
            " DificultadIA INTEGER NOT NULL)");
        for (int n = 1; n <= Niveles; n++)
            c.Execute("INSERT OR IGNORE INTO NivelCampana (Nivel) VALUES (?)", n);

        db = c;
        return db;
    }

    // Guarda una partida terminada. Resultado es "Victoria", "Derrota" o "Tablas"
    // (desde el punto de vista de las blancas). nivel = 0 si no es de la campaña.
    public static void GuardarPartida(string modo, int nivel, string resultado, int jugadas, int dificultad)
    {
        if (fallo) return;
        try
        {
            SQLiteConnection c = Abrir();
            object nivelBd = nivel > 0 ? (object)nivel : null;
            c.Execute(
                "INSERT INTO Partida (Fecha, Modo, Nivel, Resultado, Jugadas, DificultadIA) VALUES (?, ?, ?, ?, ?, ?)",
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), modo, nivelBd, resultado, jugadas, dificultad);

            if (modo == "Campana" && resultado == "Victoria")
            {
                c.Execute(
                    "UPDATE NivelCampana SET Completado = 1," +
                    " MejorJugadas = CASE WHEN MejorJugadas IS NULL OR ? < MejorJugadas THEN ? ELSE MejorJugadas END" +
                    " WHERE Nivel = ?",
                    jugadas, jugadas, nivel);
            }
            ActualizarResumen(c);
        }
        catch (Exception e)
        {
            fallo = true;
            Debug.LogWarning("Base de datos: no se pudo guardar la partida. " + e.Message);
        }
    }

    // Texto corto con las estadisticas, por ejemplo "Partidas 5 · Ganadas 3 · Campaña 2/4"
    public static string Resumen()
    {
        if (fallo) return "";
        if (resumen.Length == 0)
        {
            try { ActualizarResumen(Abrir()); }
            catch (Exception e)
            {
                fallo = true;
                Debug.LogWarning("Base de datos: no se pudo abrir. " + e.Message);
            }
        }
        return resumen;
    }

    static void ActualizarResumen(SQLiteConnection c)
    {
        int total = c.ExecuteScalar<int>("SELECT COUNT(*) FROM Partida");
        int ganadas = c.ExecuteScalar<int>("SELECT COUNT(*) FROM Partida WHERE Resultado = 'Victoria'");
        int niveles = c.ExecuteScalar<int>("SELECT COUNT(*) FROM NivelCampana WHERE Completado = 1");
        resumen = "Partidas " + total + " · Ganadas " + ganadas + " · Campaña " + niveles + "/" + Niveles;
    }

    public static void Cerrar()
    {
        if (db == null) return;
        try { db.Close(); } catch (Exception) { }
        db = null;
        resumen = "";
    }
}
