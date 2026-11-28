using UnityEngine;

// Modo campaña: 3 niveles y al final el jefe (la Reina Madre).
// Cada nivel empieza con un problema de ajedrez ya puesto en el tablero: tienes que dar
// jaque mate en 2 o 3 jugadas. Si se te acaban las jugadas y no fue mate, pierdes.
// Las posiciones las revise con un programa para que si tengan mate forzado.
// Es una clase static para que el nivel no se pierda al cambiar de escena.
public static class Campana
{
    public static bool activa = false;   // true si se esta jugando la campaña
    public static int nivel = 1;         // 1, 2, 3 y 4 = jefe

    public const int NivelJefe = 4;

    // Datos de cada nivel (el indice 0 no se usa para que nivel 1 sea el [1])
    static string[] imagenes = { "", "Nivel1", "Nivel2", "Nivel3", "Jefe" };
    static string[] titulos = { "", "NIVEL 1", "NIVEL 2", "NIVEL 3", "JEFE FINAL" };
    static string[] textos =
    {
        "",
        "La colonia fue invadida. Da jaque mate en 2 jugadas.",
        "Seguimos el rastro de los insectos. Mate en 2 jugadas.",
        "El cráter verde, su guarida. Mate en 3 jugadas.",
        "La Reina Madre. Mate en 3 jugadas para ganar."
    };

    // Posicion de cada nivel en formato FEN (siempre empiezan las blancas)
    static string[] posiciones =
    {
        "",
        "r2qkb1r/pp2nppp/3p4/2pNN1B1/2BnP3/3P4/PPP2PPP/R2bK2R w KQkq - 1 1",  // mate de Legal
        "7k/5ppp/8/8/1q4Q1/1R6/2n2PPP/6K1 w - - 0 1",                         // mate en la ultima fila
        "6k1/5ppp/8/1n1Q1N2/1b6/8/5PPP/6K1 w - - 0 1",
        "r5rk/5p1p/5R2/4B3/8/8/7P/7K w - - 0 1"
    };

    // Cuantas jugadas tienes para dar el mate en cada nivel
    static int[] jugadasParaMate = { 0, 2, 2, 3, 3 };

    // Que tan bien se defiende la IA (profundidad de busqueda)
    static int[] dificultad = { 0, 2, 2, 3, 4 };

    public static int DificultadIA()
    {
        return dificultad[nivel];
    }

    public static string Posicion()
    {
        return posiciones[nivel];
    }

    public static int JugadasParaMate()
    {
        return jugadasParaMate[nivel];
    }

    // Se llama desde el boton Campaña de la pantalla de instrucciones
    public static void Empezar()
    {
        activa = true;
        nivel = 1;
        CargarNivel();
    }

    public static void CargarNivel()
    {
        PantallaCarga.Mostrar(imagenes[nivel], titulos[nivel], textos[nivel], UiKit.EscenaJuego);
    }

    // ChessGame avisa aqui cuando se acaba la partida
    public static void TerminoPartida(bool gano)
    {
        if (!gano)
        {
            PantallaCarga.MostrarFinal("Derrota", "DERROTA",
                "No fue mate a tiempo. Puedes intentar el nivel otra vez.", true);
            return;
        }

        if (nivel >= NivelJefe)
        {
            activa = false;
            PantallaCarga.MostrarFinal("Victoria", "¡VICTORIA!",
                "Derrotaste a la Reina Madre. La colonia esta a salvo.", false);
            return;
        }

        nivel++;
        CargarNivel();
    }

    public static void Salir()
    {
        activa = false;
        nivel = 1;
    }
}
