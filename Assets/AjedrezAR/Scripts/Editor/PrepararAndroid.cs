#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Menu para dejar listo el proyecto para Android y sacar el APK.
//  Ajedrez > Preparar Android  -> pone nombre, paquete, icono, orientacion y lo que pide Vuforia
//  Ajedrez > Crear APK         -> compila y deja el APK en la carpeta Builds del proyecto
public static class PrepararAndroid
{
    const string Paquete = "com.dariopineda.ajedrezar";
    const string RutaIcono = "Assets/AjedrezAR/Texturas/Icono.png";
    const string CarpetaApk = "Builds";
    const string NombreApk = "AjedrezAR.apk";

    [MenuItem("Ajedrez/Preparar Android")]
    public static void Preparar()
    {
        // Si no esta en Android se cambia la plataforma
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

        // Nombre de la app y del paquete
        PlayerSettings.companyName = "Dario Pineda";
        PlayerSettings.productName = "Ajedrez AR";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, Paquete);
        PlayerSettings.bundleVersion = "1.0";
        PlayerSettings.Android.bundleVersionCode = 1;

        // Lo que pide Vuforia 11.4: IL2CPP, ARM64, Android 10 (API 29) o mas nuevo y OpenGL ES 3
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new UnityEngine.Rendering.GraphicsDeviceType[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });

        // Se usa "Activity" y no "GameActivity". GameActivity compila una parte en C++ con Gradle
        // y eso falla porque el usuario de Windows tiene acento (Sánchez) en la ruta.
        PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;

        // Internet para el consejero (Groq) y pantalla vertical, como las pantallas de carga
        PlayerSettings.Android.forceInternetPermission = true;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

        // Icono de la app
        Texture2D icono = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaIcono);
        if (icono != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new Texture2D[] { icono }, IconKind.Any);
        else Debug.LogWarning("No se encontro el icono en " + RutaIcono);

        // Se genera un APK normal (no el .aab de Google Play)
        EditorUserBuildSettings.buildAppBundle = false;

        AssetDatabase.SaveAssets();
        Debug.Log("Android listo: " + PlayerSettings.productName + " (" + Paquete + ")");
    }

    [MenuItem("Ajedrez/Crear APK")]
    public static void CrearApk()
    {
        Preparar();

        // Las escenas que estan en la lista de Build Profiles (Instrucciones primero)
        string[] escenas = new string[EditorBuildSettings.scenes.Length];
        for (int i = 0; i < escenas.Length; i++) escenas[i] = EditorBuildSettings.scenes[i].path;

        Directory.CreateDirectory(CarpetaApk);
        BuildPlayerOptions opciones = new BuildPlayerOptions();
        opciones.scenes = escenas;
        opciones.locationPathName = Path.Combine(CarpetaApk, NombreApk);
        opciones.target = BuildTarget.Android;
        opciones.options = BuildOptions.None;

        BuildReport reporte = BuildPipeline.BuildPlayer(opciones);
        if (reporte.summary.result == BuildResult.Succeeded)
        {
            Debug.Log("APK listo en " + Path.GetFullPath(opciones.locationPathName) +
                      " (" + (reporte.summary.totalSize / (1024 * 1024)) + " MB)");
            EditorUtility.RevealInFinder(opciones.locationPathName);
        }
        else
        {
            Debug.LogError("No se pudo crear el APK: " + reporte.summary.result + ". Revisa los errores de la consola.");
        }
    }
}
#endif
