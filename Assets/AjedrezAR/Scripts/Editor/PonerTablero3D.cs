#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menu Ajedrez > Poner tablero 3D en la escena
// Pone el tablero de Meshy (Resources/Tablero3D) dentro del objeto Tablero, ya en el editor,
// para que se vea en el Hierarchy y no solo al darle Play.
//
// Problema: el modelo de Meshy salio con 7 filas en vez de 8 y sus cuadros no son
// cuadrados, entonces nunca coincidia con las casillas del juego.
// Solucion: se deja el modelo (sirve por el marco) y encima se pone un plano con
// 8x8 casillas de 1 unidad (textura Texturas/TableroCasillas.png, hecha con los mismos
// cuadros del modelo). Asi cada cuadro queda justo donde se mueven las piezas.
public static class PonerTablero3D
{
    const string RutaModelo = "Assets/AjedrezAR/Resources/Tablero3D/Tablero.obj";
    const string RutaMatModelo = "Assets/AjedrezAR/Resources/Tablero3D/Tablero3D.mat";
    const string RutaTextura = "Assets/AjedrezAR/Texturas/TableroCasillas.png";
    const string RutaMatCasillas = "Assets/AjedrezAR/Materiales/TableroCasillas.mat";
    const string RutaMalla = "Assets/AjedrezAR/Modelos/PlanoCasillas.asset";

    // La textura mide 8 casillas + un borde de 10 px (de 128 px por casilla) en cada lado
    const float MitadPlano = 4f + 10f / 128f;
    const float AlturaPlano = 0.02f;   // un poco arriba de la superficie del modelo

    [MenuItem("Ajedrez/Poner tablero 3D en la escena")]
    static void Poner()
    {
        Tablero tablero = Object.FindFirstObjectByType<Tablero>();
        if (tablero == null)
        {
            Debug.LogError("No hay un Tablero en la escena. Abre la escena AjedrezAR.");
            return;
        }
        Transform t = tablero.transform;

        // 1) Quitar lo que se haya puesto antes (por si se corre dos veces)
        Transform viejo = t.Find("Tablero 3D");
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);
        viejo = t.Find("Casillas 3D");
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);

        // 2) El modelo de Meshy (marco y base)
        GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(RutaModelo);
        if (modelo == null)
        {
            Debug.LogError("No encontre " + RutaModelo);
            return;
        }
        GameObject m = (GameObject)PrefabUtility.InstantiatePrefab(modelo, t);
        m.name = "Tablero 3D";
        m.transform.localPosition = Vector3.zero;
        m.transform.localRotation = Quaternion.identity;
        m.transform.localScale = Vector3.one;
        Material matModelo = AssetDatabase.LoadAssetAtPath<Material>(RutaMatModelo);
        if (matModelo != null)
        {
            foreach (MeshRenderer r in m.GetComponentsInChildren<MeshRenderer>())
                r.sharedMaterial = matModelo;
        }

        // 3) El plano con las 64 casillas correctas
        GameObject plano = new GameObject("Casillas 3D");
        plano.transform.SetParent(t, false);
        plano.transform.localPosition = new Vector3(0f, AlturaPlano, 0f);
        plano.AddComponent<MeshFilter>().sharedMesh = CrearMalla();
        plano.AddComponent<MeshRenderer>().sharedMaterial = CrearMaterial(matModelo);

        // 4) Apagar el plano y el marco viejos de la prueba 1
        Transform p = t.Find("Plano");
        if (p != null) p.gameObject.SetActive(false);
        Transform marco = t.Find("Marco");
        if (marco != null) marco.gameObject.SetActive(false);

        // El tablero se sube para que la base del modelo apoye en el marcador
        t.localPosition = new Vector3(0f, Tablero.AlturaBase, 0f);

        EditorSceneManager.MarkSceneDirty(tablero.gameObject.scene);
        EditorSceneManager.SaveScene(tablero.gameObject.scene);
        Selection.activeGameObject = plano;
        Debug.Log("Tablero 3D puesto en la escena con 8x8 casillas.");
    }

    // Un cuadrado plano de -MitadPlano a MitadPlano en x y z, mirando hacia arriba
    static Mesh CrearMalla()
    {
        Mesh malla = AssetDatabase.LoadAssetAtPath<Mesh>(RutaMalla);
        if (malla != null) return malla;

        float h = MitadPlano;
        malla = new Mesh();
        malla.name = "PlanoCasillas";
        malla.vertices = new Vector3[]
        {
            new Vector3(-h, 0f, -h), new Vector3(h, 0f, -h),
            new Vector3(-h, 0f, h),  new Vector3(h, 0f, h)
        };
        // la esquina de abajo a la izquierda de la imagen queda en a1
        malla.uv = new Vector2[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        malla.triangles = new int[] { 0, 2, 1, 2, 3, 1 };
        malla.RecalculateNormals();
        malla.RecalculateBounds();
        AssetDatabase.CreateAsset(malla, RutaMalla);
        return malla;
    }

    static Material CrearMaterial(Material base_)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(RutaMatCasillas);
        if (mat == null)
        {
            mat = base_ != null ? new Material(base_) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, RutaMatCasillas);
        }
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaTextura);
        mat.mainTexture = tex;
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", tex);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        return mat;
    }
}
#endif
