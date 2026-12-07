# 3D Maze Navigation: AI vs Human Performance

## Descripción del Proyecto

Proyecto de investigación que compara el rendimiento de navegación en laberintos entre un agente autónomo que usa el algoritmo de Búsqueda por Anchura (BFS) y jugadores humanos en realidad virtual.

## Características Principales

- Laberintos 3D generados en Unity a partir de matrices
- Agente autónomo que navega con Búsqueda por Anchura (BFS)
- Realidad virtual con Oculus Quest 2
- Comparación de tiempos entre el agente y jugadores humanos

## Metodología

### Generación de Laberintos
- Cada laberinto es una matriz 2D de caminos (0) y paredes (1)
- El laberinto 3D se genera al cargar cada escena
- Tres niveles: Pequeño (Fácil, 51×51), Mediano (Medio, 130×132) y Grande (Difícil, 200×200)
- El piso es un solo plano y de las paredes se generan únicamente las caras visibles; el laberinto Grande tiene unos 15 mil triángulos

### Estrategias de Navegación
- Algoritmo BFS: parte de la celda del agente y explora el laberinto por niveles de distancia, de modo que la primera vez que llega a la meta lo hace por la ruta más corta. El agente conoce el mapa completo y calcula la ruta antes de moverse
- Navegación humana: el jugador busca la salida en primera persona dentro de la realidad virtual

## Resultados Experimentales

### Comparación de Rendimiento

| Tamaño de Laberinto | Tiempo Agente BFS | Tiempo Jugador Humano |
|---------------------|-------------------|----------------------|
| Pequeño             | 00:36.25          | 00:45.23             |
| Mediano             | 05:50.51          | 07:29.52             |
| Grande              | 11:33.46          | 16:44.07             |

Tiempos medidos en diciembre de 2024. Al llegar a la meta, el agente escribe su tiempo en la consola de Unity.

### Hallazgos Principales
- El agente BFS fue más rápido que el jugador humano en los tres laberintos
- La diferencia creció con el tamaño del laberinto: 9 s en el Pequeño, 1 min 39 s en el Mediano y 5 min 11 s en el Grande

## Instalación de Paquetes de Unity

### Paquetes Esenciales
Todos están declarados en `Packages/manifest.json` y Unity los descarga al abrir el proyecto.

1. **XR Plugin Management (4.7.0) y Oculus XR Plugin (4.5.6)**
   - Ejecutan el juego en las Oculus Quest 2
   - Configurados para Android (ver [Ejecutar en Oculus Quest 2](#ejecutar-en-oculus-quest-2))

2. **TextMeshPro**
   - Textos de la interfaz de usuario

3. **AI Navigation**
   - Incluido en el proyecto. El agente calcula su ruta con su propio BFS (`MazePathfinder`)

4. **TMP Essentials, Examples & Extras**
   - Fuentes y materiales de los menús

### Configuración Adicional
- Unity 2022.3.62f3, o cualquier 2022.3 a partir de la 62f2, que incluye el parche de seguridad CVE-2025-59489
- Módulo **Android Build Support** de Unity, con **OpenJDK** y **Android SDK & NDK Tools**. Se agrega en Unity Hub, en **Installs**, con el botón de opciones de la versión y **Add modules**
- .NET Framework 4.x

## Tecnologías Utilizadas
- Unity 3D
- Oculus Quest 2
- Algoritmo de Búsqueda por Anchura (BFS)

## Requisitos del Sistema
- Sistema Operativo: Windows 10/11 (64-bit)
- Procesador: Intel Core i5 o superior
- Memoria: 16 GB RAM
- Gráficos: NVIDIA GeForce GTX 1060 o superior
- Espacio en disco: 10 GB
- Dispositivo VR: Oculus Quest 2

## Instrucciones de Instalación

1. Clonar el repositorio
   - Usar una carpeta fuera de OneDrive: Unity genera muchos archivos en `Library` y la sincronización interfiere con ellos

2. Abrir el proyecto en Unity
   - En Unity Hub: **Projects → Add → Add project from disk** y seleccionar la carpeta que contiene `Assets`, `Packages` y `ProjectSettings`
   - Abrirlo con la versión de Unity indicada en Configuración Adicional

3. Probar en el PC
   - Abrir `Assets/Scenes/Menu.unity` y pulsar **Play**. En el PC el juego se controla con teclado y ratón

4. Probar en las gafas
   - Seguir los pasos de [Ejecutar en Oculus Quest 2](#ejecutar-en-oculus-quest-2)

## Ejecutar en Oculus Quest 2

El juego se instala en las gafas como una aplicación Android (APK) y corre directamente en ellas.

### Configuración del proyecto
- **XR Plug-in Management, pestaña Android:** Oculus activado e *Initialize XR on Startup* marcado
- **Oculus:** dispositivo objetivo Quest 2, renderizado *Multiview*
- **Player, pestaña Android:** API mínima 29, *Scripting Backend* IL2CPP, arquitectura ARM64 y compresión de texturas ASTC
- **Nombre de la aplicación:** Mave (`com.DefaultCompany.Mave`)

### Preparar las gafas
Solo hace falta la primera vez.

1. Crear una organización de desarrollador en [developers.meta.com](https://developers.meta.com) con la misma cuenta de Meta de las gafas
2. En la app **Meta Horizon** del celular, activar **Dispositivos → Quest 2 → Configuración de las gafas → Modo desarrollador** y reiniciar las gafas
3. Conectar las gafas al PC con un cable USB-C de datos
4. Con las gafas puestas, aceptar **Permitir la depuración USB** y marcar "Permitir siempre desde este equipo"

### Compilar e instalar
1. En Unity: **File → Build Settings**, con la plataforma **Android** activa
2. En **Run Device**, elegir **Oculus Quest 2** (pulsar **Refresh** si no aparece)
3. Pulsar **Build And Run**. La APK se instala y el juego se abre en las gafas
4. Para abrirlo más tarde: **Biblioteca → Fuentes desconocidas → Mave**

### Controles en VR
- **Mirar y girar:** con la cabeza; para dar la vuelta, el jugador gira físicamente
- **Caminar:** joystick izquierdo, en la dirección en que se mira
- **Menús:** aparecen flotando al frente. Se apunta con el control, que muestra un láser azul, y se pulsa con el **gatillo** o el botón **A/X**

Con las gafas activas, `VRMenuSupport` coloca los menús en el espacio 3D frente al jugador y `VRHeadTracking` mueve la cámara del jugador (`Camera`, dentro de `Player`) con la cabeza. En el PC ninguno de los dos interviene.

### Solución de problemas

| Síntoma | Causa | Solución |
|---------|-------|----------|
| Windows muestra "Dispositivo USB desconocido" o las gafas no aparecen en **Run Device** | Cable USB solo de carga | Usar un cable USB-C de datos |
| El juego abre como una ventana plana | Oculus desactivado en la pestaña Android de XR Plug-in Management | Activarlo y volver a compilar |

### Ver los registros del juego
Los mensajes de Unity (ruta del BFS, tiempo del agente, errores) se leen con `adb` mientras las gafas están conectadas. `adb` viene incluido en el módulo de Android de Unity:

```bash
adb logcat -s Unity
```

`adb.exe` está en `<carpeta de Unity>/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/`. En las pruebas, el laberinto Mediano corrió a 72 FPS estables, la frecuencia máxima de las Quest 2.

## Visualizar la Búsqueda BFS

El agente puede mostrar cómo explora el laberinto antes de moverse:

1. Abrir una escena en `Assets/Scenes` (Fácil, Medio o Difícil)
2. En **Hierarchy**, seleccionar el objeto "Agente"
3. En el **Inspector**, dentro de "Visualizacion de la busqueda BFS", marcar **Show Search**
4. Pulsar **Play**

La cámara pasa a una vista aérea, las celdas exploradas se pintan en el orden de visita (de azul a amarillo) y al final aparece la ruta más corta en verde. Después vuelve la cámara del jugador y el agente recorre la ruta. La tecla **V** alterna la vista aérea.

Opciones del Inspector:
- **Search Cells Per Second**: velocidad de la animación (en Medio y Difícil conviene subirla a 2000 o más)
- **Path Display Seconds**: tiempo que se muestra la ruta antes de que el agente arranque
- **Overhead View Key**: tecla para alternar la vista aérea

Para medir los tiempos del agente, **Show Search** debe quedar desactivado, porque la animación retrasa el inicio del movimiento.

## Estructura del Código

| Script | Función |
|--------|---------|
| `Assets/MazeBuilder.cs` | Genera el piso y las paredes a partir de la matriz del laberinto |
| `Assets/MazePathfinder.cs` | Búsqueda por anchura (BFS) sobre la matriz |
| `Assets/MazeBfsAgent.cs` | Agente que calcula la ruta, la recorre y muestra la visualización |
| `Assets/Facil/Facil.cs`, `Assets/Medio/Medio.cs`, `Assets/Dificil.cs` | Matriz de cada laberinto |
| `Assets/Facil/Movimiento1.cs`, `Assets/Movimiento2.cs`, `Assets/Movimiento3.cs` | Agente de cada nivel |
| `Assets/PlayerController.cs` | Control en primera persona del jugador |
| `Assets/VRHeadTracking.cs` | Mueve la cámara del jugador con la cabeza en VR |
| `Assets/VRMenuSupport.cs` | Muestra los menús frente al jugador en VR y permite pulsarlos con el control |
| `Assets/MenuPausa*.cs`, `Assets/Menuinicial.cs`, `Assets/Dificultad.cs` | Menús y selección de dificultad |

## Contribuidores
- Jeremy Lewis Herrera Acuña
- Anderson Joseph Ochoa Trujillo
- Juan Pablo Hoyos Sanchez
