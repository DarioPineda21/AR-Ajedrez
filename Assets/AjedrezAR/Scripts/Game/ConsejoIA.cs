using System.Collections;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.Networking;
using ChessCore;

// Consejero: te dice que pieza mover y por que.
//  1. El motor del juego busca la mejor jugada en un hilo aparte (como en la practica 1),
//     asi el consejo siempre es una jugada legal.
//  2. Esa jugada se le manda a la API de Groq (como en la practica 2) para que la explique
//     con palabras sencillas, como si fuera un entrenador.
// La llave de Groq va en Assets/AjedrezAR/Resources/ClaveGroq.txt (ese archivo NO se sube a GitHub).
public class ConsejoIA : MonoBehaviour
{
    public string url = "https://api.groq.com/openai/v1/chat/completions";
    public string modelo = "openai/gpt-oss-20b";
    public int profundidad = 4;        // que tan adelante piensa el motor para el consejo
    public int tiempoMaximo = 3000;    // milisegundos maximos para buscar

    [HideInInspector] public string texto = "";   // lo que se ve en pantalla
    [HideInInspector] public bool pensando = false;

    string clave = "";
    Thread hiloConsejo;
    SearchControl control;
    int pedido = 0;   // para ignorar respuestas viejas si se pide otro consejo

    void Awake()
    {
        // Se lee la llave del archivo de texto
        TextAsset archivo = Resources.Load<TextAsset>("ClaveGroq");
        if (archivo != null) clave = archivo.text.Trim();
    }

    // La llama ChessGame cuando aprietas el boton Consejo
    public void Pedir(ChessGame juego, Board tablero, int jugadasParaMate)
    {
        Cancelar();
        pedido++;
        StartCoroutine(BuscarYExplicar(juego, tablero.Clone(), jugadasParaMate, pedido));
    }

    public void Cancelar()
    {
        pedido++;
        if (control != null) control.Stop = true;
        pensando = false;
        texto = "";
    }

    IEnumerator BuscarYExplicar(ChessGame juego, Board copia, int jugadasParaMate, int miPedido)
    {
        pensando = true;
        texto = "Pensando un consejo...";

        // En un problema de mate en N hay que ver 2N-1 jugadas adelante
        int prof = profundidad;
        if (jugadasParaMate > 0) prof = Mathf.Max(prof, jugadasParaMate * 2 - 1);

        // ---- 1. El motor busca la jugada en otro hilo ----
        control = new SearchControl();
        control.MaxMillis = tiempoMaximo;
        SearchControl miControl = control;
        SearchResult resultado = default(SearchResult);
        hiloConsejo = new Thread(() => { resultado = ChessAI.Search(copia, prof, miControl); });
        hiloConsejo.Start();
        while (hiloConsejo.IsAlive) yield return null;   // se espera sin congelar el juego

        if (miPedido != pedido) yield break;   // ya pidieron otro consejo o se movio una pieza
        if (!resultado.HasMove)
        {
            texto = "No hay jugadas posibles.";
            pensando = false;
            yield break;
        }

        // Se pinta la jugada en el tablero
        Move m = resultado.Best;
        juego.MostrarConsejo(m);
        string jugada = DescribirJugada(copia, m);
        texto = "Consejo: " + jugada;

        // ---- 2. Groq lo explica ----
        if (!clave.StartsWith("gsk_"))
        {
            texto += "\n(Falta la llave de Groq en Resources/ClaveGroq.txt para la explicacion)";
            pensando = false;
            yield break;
        }

        texto += "\nPreguntando a la IA por que...";
        string pregunta = "Posicion en FEN: " + copia.ToFen() + "\n" +
                          "Juegan las " + (copia.WhiteToMove ? "blancas" : "negras") + ". " +
                          "La mejor jugada segun el motor es " + jugada + " (" + m + ").";
        if (jugadasParaMate > 0) pregunta += " Es un problema de jaque mate en " + jugadasParaMate + " jugadas.";
        pregunta += " Explica en maximo 2 oraciones cortas por que es buena idea.";

        Peticion p = new Peticion();
        p.model = modelo;
        p.temperature = 0.4f;
        p.max_tokens = 600;
        p.reasoning_effort = "low";
        p.messages = new Mensaje[2];
        p.messages[0] = new Mensaje("system", "Eres un entrenador de ajedrez para principiantes. Respondes en español, sin notacion complicada y sin markdown.");
        p.messages[1] = new Mensaje("user", pregunta);
        string json = JsonUtility.ToJson(p);

        UnityWebRequest req = new UnityWebRequest(url, "POST");
        req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.SetRequestHeader("Authorization", "Bearer " + clave);
        req.timeout = 20;
        yield return req.SendWebRequest();

        if (miPedido != pedido) { req.Dispose(); yield break; }

        if (req.result != UnityWebRequest.Result.Success)
        {
            Debug.Log("Error de Groq: " + req.error + " " + req.downloadHandler.text);
            texto = "Consejo: " + jugada + "\n(No se pudo conectar con la IA)";
        }
        else
        {
            Respuesta r = JsonUtility.FromJson<Respuesta>(req.downloadHandler.text);
            string explicacion = "";
            if (r != null && r.choices != null && r.choices.Length > 0) explicacion = r.choices[0].message.content.Trim();
            texto = "Consejo: " + jugada + "\n" + explicacion;
        }
        req.Dispose();
        pensando = false;
    }

    // Pasa la jugada a palabras, por ejemplo "Caballo de d5 a f6, captura y da jaque"
    static string DescribirJugada(Board b, Move m)
    {
        string[] nombres = { "", "Peon", "Caballo", "Alfil", "Torre", "Dama", "Rey" };
        int tipo = Piece.Type(b.Sq[m.From]);
        string s = nombres[tipo] + " de " + Sq.Name(m.From) + " a " + Sq.Name(m.To);

        if ((m.Flags & MoveFlags.CastleKing) != 0) return "Enroque corto";
        if ((m.Flags & MoveFlags.CastleQueen) != 0) return "Enroque largo";
        if (m.IsCapture)
        {
            int capturada = Piece.Type(b.Sq[m.To]);
            if (capturada == 0) capturada = Piece.Pawn;   // captura al paso
            s += ", come " + nombres[capturada].ToLower();
        }
        if (m.Promo != 0) s += " y corona " + nombres[m.Promo].ToLower();

        // Se prueba la jugada para ver si da jaque o mate
        UndoInfo u = b.MakeMove(m);
        if (b.InCheck())
        {
            if (b.LegalMoves().Count == 0) s += " y es jaque mate";
            else s += " y da jaque";
        }
        b.UnmakeMove(u);
        return s;
    }

    void OnDestroy()
    {
        if (control != null) control.Stop = true;
        if (hiloConsejo != null && hiloConsejo.IsAlive) hiloConsejo.Join(500);
    }

    // Clases para armar y leer el JSON de Groq con JsonUtility
    [System.Serializable]
    class Mensaje
    {
        public string role;
        public string content;
        public Mensaje() { }
        public Mensaje(string r, string c) { role = r; content = c; }
    }

    [System.Serializable]
    class Peticion
    {
        public string model;
        public Mensaje[] messages;
        public float temperature;
        public int max_tokens;
        public string reasoning_effort;
    }

    [System.Serializable]
    class Respuesta
    {
        public Opcion[] choices;
    }

    [System.Serializable]
    class Opcion
    {
        public Mensaje message;
    }
}
