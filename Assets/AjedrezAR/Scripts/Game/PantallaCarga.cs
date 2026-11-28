using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Pantallas de carga de la campaña (y las de victoria y derrota).
// Pone la imagen del nivel en toda la pantalla con el titulo y una barra,
// y mientras tanto carga la escena del juego con LoadSceneAsync.
// Las imagenes estan en Resources/Cargas (Nivel1, Nivel2, Nivel3, Jefe, Victoria, Derrota).
public class PantallaCarga : MonoBehaviour
{
    const float TiempoMinimo = 3f;   // segundos que se ve la pantalla aunque cargue rapido

    Image barra;
    string escena;

    // Pantalla de carga normal: se muestra y luego entra al nivel
    public static void Mostrar(string imagen, string titulo, string texto, string escenaACargar)
    {
        PantallaCarga p = Crear(imagen, titulo, texto);
        p.escena = escenaACargar;
        p.CrearBarra();
        p.StartCoroutine(p.Cargar());
    }

    // Pantalla de victoria o derrota: se queda hasta que tocas un boton
    public static void MostrarFinal(string imagen, string titulo, string texto, bool puedeReintentar)
    {
        PantallaCarga p = Crear(imagen, titulo, texto);
        Transform c = p.transform;
        Text t;
        if (puedeReintentar)
        {
            UiKit.Btn(c, "Reintentar", new Vector2(0.08f, 0.05f), new Vector2(0.48f, 0.13f), p.Reintentar, out t);
            UiKit.Btn(c, "Menú", new Vector2(0.52f, 0.05f), new Vector2(0.92f, 0.13f), p.IrAlMenu, out t);
        }
        else
        {
            UiKit.Btn(c, "Menú", new Vector2(0.25f, 0.05f), new Vector2(0.75f, 0.13f), p.IrAlMenu, out t);
        }
    }

    // Arma el canvas con la imagen de fondo y los textos
    static PantallaCarga Crear(string imagen, string titulo, string texto)
    {
        UiKit.EnsureEventSystem();
        Canvas canvas = UiKit.ScreenCanvas("Pantalla " + titulo);
        canvas.sortingOrder = 100;   // encima de todo lo demas
        DontDestroyOnLoad(canvas.gameObject);   // que no se borre al cambiar de escena

        PantallaCarga p = canvas.gameObject.AddComponent<PantallaCarga>();
        Transform c = canvas.transform;

        // Fondo negro por si la imagen no llena toda la pantalla
        UiKit.Panel(c, Vector2.zero, Vector2.one, Color.black);

        Texture2D tex = Resources.Load<Texture2D>("Cargas/" + imagen);
        if (tex != null)
        {
            // Atras: la misma imagen estirada y oscura para rellenar los lados
            PonerImagen(c, tex, AspectRatioFitter.AspectMode.EnvelopeParent, new Color(0.35f, 0.35f, 0.35f, 1f));
            // Enfrente: la imagen completa, sin cortarla (las imagenes son verticales 9:16)
            PonerImagen(c, tex, AspectRatioFitter.AspectMode.FitInParent, Color.white);
        }
        else
        {
            Debug.LogWarning("No encontre la imagen Cargas/" + imagen);
        }

        // Franja oscura abajo para que se lean los textos
        UiKit.Panel(c, new Vector2(0f, 0f), new Vector2(1f, 0.32f), new Color(0f, 0f, 0f, 0.65f));

        UiKit.Label(c, titulo, new Vector2(0.05f, 0.22f), new Vector2(0.95f, 0.31f),
                    TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.2f), 110);
        UiKit.Label(c, texto, new Vector2(0.07f, 0.14f), new Vector2(0.93f, 0.22f),
                    TextAnchor.MiddleCenter, Color.white, 50);
        return p;
    }

    static void PonerImagen(Transform c, Texture2D tex, AspectRatioFitter.AspectMode modo, Color color)
    {
        RectTransform rt = UiKit.Box(c, "Imagen", Vector2.zero, Vector2.one);
        RawImage img = rt.gameObject.AddComponent<RawImage>();
        img.texture = tex;
        img.color = color;
        img.raycastTarget = false;
        AspectRatioFitter fit = rt.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = modo;
        fit.aspectRatio = (float)tex.width / tex.height;
    }

    void CrearBarra()
    {
        Transform c = transform;
        UiKit.Panel(c, new Vector2(0.1f, 0.06f), new Vector2(0.9f, 0.09f), new Color(0.2f, 0.2f, 0.25f, 1f));
        barra = UiKit.Panel(c, new Vector2(0.1f, 0.06f), new Vector2(0.9f, 0.09f), new Color(0.3f, 1f, 0.4f, 1f));
        barra.rectTransform.anchorMax = new Vector2(0.1f, 0.09f);   // empieza vacia
    }

    IEnumerator Cargar()
    {
        AsyncOperation op = SceneManager.LoadSceneAsync(escena);
        op.allowSceneActivation = false;   // no cambia de escena hasta que pase el tiempo minimo

        float t = 0f;
        while (t < TiempoMinimo || op.progress < 0.9f)
        {
            t += Time.unscaledDeltaTime;
            // la barra avanza con el tiempo y con lo que lleva cargado
            float avance = Mathf.Min(t / TiempoMinimo, op.progress / 0.9f);
            barra.rectTransform.anchorMax = new Vector2(0.1f + 0.8f * avance, 0.09f);
            yield return null;
        }

        barra.rectTransform.anchorMax = new Vector2(0.9f, 0.09f);
        op.allowSceneActivation = true;
        while (!op.isDone) yield return null;

        Destroy(gameObject);   // ya entro al nivel, se quita la pantalla
    }

    void Reintentar()
    {
        Destroy(gameObject);
        Campana.CargarNivel();
    }

    void IrAlMenu()
    {
        Campana.Salir();
        Destroy(gameObject);
        SceneManager.LoadScene(UiKit.EscenaInstrucciones);
    }
}
