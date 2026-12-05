# 3D Maze Navigation: AI vs Human Performance

## Descripción del Proyecto

Proyecto de investigación que compara el rendimiento de navegación en laberintos entre un agente autónomo utilizando el algoritmo de Búsqueda por Anchura (BFS) y participantes humanos en entornos de realidad virtual inmersivos.

## Características Principales

- Generación de laberintos 3D utilizando Unity
- Algoritmo de navegación autónoma Búsqueda por Anchura (BFS)
- Interacción de Realidad Virtual (VR) con Oculus Quest 2
- Análisis comparativo de rendimiento entre agente de IA y jugadores humanos

## Metodología

### Generación de Laberintos
- Implementado mediante matrices 2D que representan caminos (0) y paredes (1)
- Generación dinámica de entornos de laberintos 3D al cargar cada escena
- Tres niveles de complejidad: Laberintos Pequeño (Fácil, 51×51), Mediano (Medio, 130×132) y Grande (Difícil, 200×200)
- Geometría optimizada: el piso es un solo plano y de las paredes solo se generan las caras visibles, lo que mantiene el laberinto Grande en unos 15 mil triángulos

### Estrategias de Navegación
- Algoritmo BFS: parte de la celda del agente y explora el laberinto por niveles de distancia, por lo que la primera vez que llega a la meta lo hace por la ruta más corta. El agente conoce el mapa completo y calcula la ruta antes de moverse
- Navegación Humana: Búsqueda de rutas intuitiva en entorno de realidad virtual

## Resultados Experimentales

### Comparación de Rendimiento

| Tamaño de Laberinto | Tiempo Agente BFS | Tiempo Jugador Humano |
|---------------------|-------------------|----------------------|
| Pequeño             | 00:36.25          | 00:45.23             |
| Mediano             | 05:50.51          | 07:29.52             |
| Grande              | 11:33.46          | 16:44.07             |

Estos tiempos se midieron con la versión original del proyecto (diciembre de 2024), antes de las optimizaciones de geometría y del BFS. Ahora el agente escribe en la consola de Unity cuánto tardó en llegar a la meta.

### Hallazgos Principales
- El agente BFS supera consistentemente a los jugadores humanos
- La diferencia de rendimiento aumenta con la complejidad del laberinto
- La exploración algorítmica sistemática resulta más eficiente que la navegación intuitiva

## Instalación de Paquetes de Unity

### Paquetes Esenciales
1. **Oculus Integration**
   - Versión: 49.0 o superior
   - Descargar desde: Unity Asset Store
   - Componentes clave: 
     * XR Managment (Oculus - Android)
     * Meta All In One SDK

2. **TextMeshPro**
   - Incluido en paquetes estándar de Unity
   - Necesario para interfaz de usuario

3. **AI Navigation**
   - Incluido en el proyecto
   - El agente no usa NavMesh: calcula su ruta con su propio BFS (`MazePathfinder`)
     
4. **TMP Essentials, Examples & Extras**
   - Creación e interacción con Canvas
   
   
### Configuración Adicional
- Unity 2022.3.62f3 (sirve cualquier 2022.3 desde la 62f2; las versiones anteriores tienen la vulnerabilidad de seguridad CVE-2025-59489)
- .NET Framework 4.x 
- Soporte para realidad virtual habilitado

### Dependencias Externas
- Oculus Quest 2 SDK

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
   - Evitar carpetas sincronizadas con OneDrive: Unity genera muchos archivos en `Library` y la sincronización causa errores

2. Abrir proyecto en Unity
   - En Unity Hub: **Projects → Add → Add project from disk** y seleccionar la carpeta que contiene `Assets`, `Packages` y `ProjectSettings` (no usar "New project")
   - Abrirlo con la versión de Unity indicada en Configuración Adicional
   - Asegurarse de tener instalados todos los paquetes mencionados

3. Configurar integración de Oculus Quest 2
   - Conectar dispositivo
   - Configurar permisos de desarrollador

4. Compilar y ejecutar el proyecto

## Visualizar la Búsqueda BFS

El agente puede mostrar cómo explora el laberinto antes de moverse:

1. Abrir una escena en `Assets/Scenes` (Fácil, Medio o Difícil)
2. En **Hierarchy** seleccionar el agente: "White mojon" en Fácil o "Agente" en Medio y Difícil
3. En el **Inspector**, dentro de "Visualizacion de la busqueda BFS", marcar **Show Search**
4. Pulsar **Play**

La cámara pasa a una vista aérea, las celdas exploradas se pintan en el orden de visita (de azul a amarillo) y al final aparece la ruta más corta en verde. Después vuelve la cámara del jugador y el agente recorre la ruta. La tecla **V** alterna la vista aérea.

Opciones del Inspector:
- **Search Cells Per Second**: velocidad de la animación (en Medio y Difícil conviene subirla a 2000 o más)
- **Path Display Seconds**: tiempo que se muestra la ruta antes de que el agente arranque
- **Overhead View Key**: tecla para alternar la vista aérea

Para medir los tiempos del agente se debe dejar **Show Search** desactivado, ya que la animación retrasa el inicio del movimiento.

## Estructura del Código

| Script | Función |
|--------|---------|
| `Assets/MazeBuilder.cs` | Genera el piso y las paredes a partir de la matriz del laberinto |
| `Assets/MazePathfinder.cs` | Búsqueda por anchura (BFS) sobre la matriz |
| `Assets/MazeBfsAgent.cs` | Agente que calcula la ruta, la recorre y muestra la visualización |
| `Assets/Facil/Facil.cs`, `Assets/Medio/Medio.cs`, `Assets/Dificil.cs` | Matriz de cada laberinto |
| `Assets/Facil/Movimiento1.cs`, `Assets/Movimiento2.cs`, `Assets/Movimiento3.cs` | Agente de cada nivel |
| `Assets/el jugador mk.cs` | Control en primera persona del jugador |
| `Assets/MenuPausa*.cs`, `Assets/Menuinicial.cs`, `Assets/Dificultad.cs` | Menús y selección de dificultad |

## Contribuidores
- Jeremy Lewis Herrera Acuña
- Anderson Joseph Ochoa Trujillo
- Juan Pablo Hoyos Sanchez


