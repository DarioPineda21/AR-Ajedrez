# Ajedrez AR

Proyecto de Temas Selectos de Programación (FI-UNAM, grupo 10). Ajedrez en realidad aumentada hecho en Unity para celular (Android). Se juega contra una IA o contra otra persona tocando la pantalla.

Equipo: Barcenas Torres David Farid y Pineda Sánchez Darío.

## Cómo abrirlo

1. Unity 6 (6000.0.36f1) con la plantilla URP.
2. En Unity Hub: Add > Add project from disk y elegir esta carpeta.
3. Instalar Vuforia Engine 11.4.4 (ver abajo). Hasta que esté instalado, Unity marca errores en los scripts de AR.
4. Poner la licencia de Vuforia (ver abajo).
5. Poner la llave de Groq para el consejero (ver abajo). Es opcional: sin ella el consejo sale sin explicación.
6. Abrir la escena `Assets/AjedrezAR/Escenas/Instrucciones.unity` y darle Play.

Si se importa `Entregables/AjedrezAR.unitypackage` en un proyecto 3D URP vacío, primero hay que instalar Vuforia Engine 11.4.4 (Package Manager), porque los scripts de AR lo usan.

## Vuforia y el marcador (P2)

### Instalar Vuforia Engine 11.4.4

El registro de Vuforia (`registry.vuforia.com`) ya no responde, así que el paquete se instala desde un archivo local. `Packages/manifest.json` pide `file:com.ptc.vuforia.engine-11.4.4.tgz`, pero ese archivo pesa 138 MB y no está en GitHub. Para conseguirlo:

1. Agregar gratis "Vuforia Engine" (PTC) a My Assets en la Unity Asset Store.
2. En Unity: Window > Package Manager > My Assets > Vuforia Engine > Download > Import.
3. Al importar, omitir las dependencias, marcar solo `Editor/Migration/AddVuforiaEnginePackage.cs` y `com.ptc.vuforia.engine-11.4.4.tgz`, y en el paso 2 dejar sin marcar todo ProjectSettings (si no, sobrescribe los ajustes del proyecto).
4. El script mueve el `.tgz` a `Packages/` y Vuforia queda instalado.

### Licencia y marcador

La licencia de Vuforia no está en el repositorio (`VuforiaConfiguration.asset` está en el `.gitignore`). Cada quien pone la suya:

1. Crear una licencia gratis en developer.vuforia.com (License Manager).
2. En Unity: Ajedrez > Configurar AR con Vuforia (P2). Esto deja la cámara AR, el marcador y los ajustes de Android listos y selecciona `VuforiaConfiguration`.
3. Pegar la clave en el campo License Key de `VuforiaConfiguration`.
4. Imprimir el marcador y apuntarle la cámara. El tablero aparece sobre él.

El marcador es la imagen `Assets/AjedrezAR/Texturas/Marcador.png` (la escena de la colonia invadida, vertical). Está registrada en la base de datos del Target Manager `AjedrezAR`, que está en `Assets/StreamingAssets/Vuforia/`. Se imprime a 20 cm de ancho (`Entregables/Marcador_para_imprimir.pdf`, página A3). `MarcadorAR` toma el ancho del propio target, así que el tablero 3D queda a la escala correcta aunque en el Target Manager se haya puesto 20 en lugar de 0.2. Si se cambia la imagen hay que subir la nueva al Target Manager y reemplazar `AjedrezAR.xml` y `AjedrezAR.dat`; sin base de datos se puede apagar `Usar Base De Datos` en el objeto `Marcador AR` y el juego crea el marcador directo desde `Marcador.png`.

Sin licencia o sin marcador el juego sigue funcionando en modo plano, con una cámara fija y un aviso en pantalla.

## Estructura

```
Assets/AjedrezAR/
  Scripts/    Core (motor de ajedrez e IA), Game (tablero, piezas, interfaz), AR (marcador con Vuforia), Editor (menús)
  Modelos/    Blancas y Negras: las 12 piezas de Meshy (.obj). Los .obj sueltos son los modelos viejos de la prueba 1
  Materiales/ una por pieza y color (Peon_Blanca ... Rey_Negra), Resaltado y los de la prueba 1
  Texturas/   Piezas (12 jpg de 2048 px), Marcador y las de la prueba 1
  Resources/Tablero3D/  el tablero de Meshy (.obj, textura y material); Tablero.cs lo carga al iniciar
docs/         PROMPTS_MESHY.md (prompts de Meshy AI para el arte y los modelos)
  Prefabs/    Ajedrez y Piezas (12 prefabs, uno por tipo y color)
  Escenas/    Instrucciones y AjedrezAR
```

Jerarquía de la escena del juego:

```
Ajedrez
└─ Tablero
   ├─ Tablero 3D  se crea al iniciar con el modelo de Resources/Tablero3D
   ├─ Plano       el plano de la prueba 1 (se apaga si existe el tablero 3D)
   ├─ Marco       igual, se apaga
   ├─ Casillas    64 casillas (a1 ... h8) para resaltar jugadas
   └─ Piezas
      ├─ Blancas  16 piezas, cada una con su script Pieza
      └─ Negras   16 piezas
```

## Modelos 3D de Meshy

Las piezas y el tablero salen de Meshy y se redujeron de caras para que corran en el celular: piezas de 5 000 a 8 000 caras y tablero de 60 000. Cada casilla mide 1 unidad. Alturas: peón 0.8, torre 1.0, caballo 1.1, alfil 1.2, reina 1.4, rey 1.5. Todas tienen el pivote en el centro de la base. Las blancas son las verde neón y las negras las naranja y rosa. El tablero queda con su superficie de juego en y = 0 y se sube 1.28 para que la base apoye en el marcador. Al abrirlo, la casilla a1 debe verse oscura.

## Pantallas

- Instrucciones: sin AR, explica el objetivo y cómo jugar. Botones Juego libre y Campaña.
- AjedrezAR: la actividad. Panel táctil con Nueva partida, Deshacer, nivel de la IA y modo de juego, y el botón Consejo.
- Pantallas de carga entre niveles de la campaña (imágenes en `Resources/Cargas`).

## Campaña

3 niveles y el jefe final (la Reina Madre). Cada nivel empieza con un problema ya puesto: mate en 2 (niveles 1 y 2) o mate en 3 (nivel 3 y jefe). Si se acaban las jugadas y no fue mate, se pierde y se puede reintentar. Está en `Campana.cs` y `PantallaCarga.cs`.

## Consejero (motor + Groq)

El botón Consejo pide al motor del juego la mejor jugada (en un hilo aparte) y la pinta de morado. Después le manda esa jugada a la API de Groq para que la explique en palabras sencillas. Está en `ConsejoIA.cs`.

La llave de Groq no está en el repositorio. Para usarla:

1. Crear una llave en console.groq.com.
2. Crear el archivo `Assets/AjedrezAR/Resources/ClaveGroq.txt` y pegar la llave (empieza con `gsk_`). Ese archivo está en el `.gitignore`.

## APK para Android

- `Ajedrez > Preparar Android` pone nombre, paquete (`com.dariopineda.ajedrezar`), ícono, pantalla vertical y lo que pide Vuforia (IL2CPP, ARM64, Android 10 o más nuevo, OpenGL ES 3).
- `Ajedrez > Crear APK` genera `Builds/AjedrezAR.apk`.
- Hace falta el módulo Android Build Support en Unity Hub (con SDK, NDK y OpenJDK).
- Se usa la entrada "Activity" y no "GameActivity", porque GameActivity falla al compilar si la ruta del usuario de Windows tiene acentos.
- Hay un APK ya hecho en `Entregables/AjedrezAR.apk` (versión 1.0). Trae la llave de Groq adentro.

## Prácticas de la clase

- P1 Concurrencia: la IA calcula en un hilo secundario (`AIPlayer`) para no congelar el juego.
- P2 API: Vuforia Engine. `MarcadorAR` crea el Image Target al iniciar con `ObserverFactory.CreateImageTarget` (desde la base de datos `AjedrezAR` o desde una imagen), cuelga el tablero de él y lo muestra o esconde con `OnTargetStatusChanged`. La comunicación es por eventos de `VuforiaApplication` y del observer.
- P3 Base de datos: pendiente.

## Menú del editor

`Ajedrez > Preparar proyecto` regenera materiales, prefabs y escenas con los modelos viejos de la prueba 1, así que ya no conviene usarlo: borraría las piezas y materiales de Meshy. `Ajedrez > Configurar AR con Vuforia (P2)` prepara la cámara AR, el marcador y Android. `Ajedrez > Exportar .unitypackage` crea el paquete en `Entregables/`. `Ajedrez > Preparar Android` y `Ajedrez > Crear APK` sirven para sacar el APK. `Ajedrez > Poner tablero 3D en la escena` coloca el tablero de Meshy con las casillas de 8×8 encima.

## Siguiente

Los prompts para generar modelos y arte están en `docs/PROMPTS_MESHY.md`. Todavía falta la base de datos (P3), que no está implementada.
