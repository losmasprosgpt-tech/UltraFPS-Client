# JJFOOX FPS SUPER PLUS - ClientMC

## Actualización de controles

Los controles nuevos se instalan automáticamente al pulsar **JUGAR** o **Ajustes → Reparar y jugar**, si hay versiones compatibles. Conservamos la reparación de Sodium del paquete anterior y los mundos.

| Tecla por defecto | Función | Mod |
| --- | --- | --- |
| C (mantener) | Zoom | [Zoomify](https://modrinth.com/mod/zoomify) |
| Alt izquierdo (mantener) | Mirar alrededor sin girar el personaje | [FreeLook(Perspective)](https://modrinth.com/mod/freelookperspective) para 1.21.11; [Freelook](https://modrinth.com/mod/freelook-unsense) para 26.x cuando esté publicado |
| B | Rueda de emotes | [Emotecraft](https://modrinth.com/mod/emotecraft) |

Zoomify requiere liberar el atajo de guardar barra creativa si usa C por defecto. El cliente lo hace una vez al instalar Zoomify; puede reasignarse en Opciones → Controles. Los demás atajos y las modificaciones posteriores se conservan. Si hay otros conflictos de teclas, cámbialos desde el juego.

Emotecraft se activa de inicio en Estilo y Discord. Si el proyecto no tiene una versión estable, puede instalar una beta compatible (no alpha). El botón **Carpeta de emotes** permite copiar gestos personalizados una vez instalada la instancia. Los gestos compartidos dependen de la compatibilidad del servidor y del cliente. Consulta las reglas del servidor antes de usar la cámara libre.

Los proyectos se filtran por versión exacta y Fabric; si no hay publicación admitida o falla una dependencia, se avisa y se omite el extra. La cámara para 26.4 y versiones superiores no está garantizada. Los controles se basan en los valores predeterminados publicados por los mods, no en un mod propio.

## Actualización de Iris

Selecciona **Elegir en Iris · Conservar mi selección**. Es el valor inicial al abrir el launcher. **Abrir carpeta de Iris** abre shaderpacks de la versión elegida, incluso antes de la primera instalación. Allí puedes copiar ZIP sin extraer. La pestaña Shaders también guarda los paquetes en esa carpeta. Elige el paquete en el menú de shaders de Iris dentro de Gráficos y aplica los cambios. La posición del botón la determina el mod.

La primera ejecución actualiza las instalaciones anteriores y respalda sus mods. Si no hay versiones compatibles de Iris y Sodium, se detiene la preparación. Las pruebas de Actions comprueban además que el selector respete iris.properties.

Launcher independiente con interfaz original en C# y Windows Forms. Usa Prism Launcher para gestionar Java, la cuenta Microsoft y el inicio del juego. Incluye dos catálogos de Modrinth, búsqueda por versión, perfiles gráficos y gestión de módulos de personalización.

## Actualizar el repositorio de UltraFPS

Extrae el ZIP y sube el contenido a la raíz del repositorio. Reemplaza el código anterior. Conservamos la ruta histórica `src/UltraFPSClient.csproj` para que los enlaces de compilación existentes sigan encontrando el proyecto. La salida se llama `JJFOOXClient.exe`.

Verifica que **.github/workflows/build.yml** contenga el flujo de JJFOOX. Si GitHub omite la carpeta, edita o crea ese archivo y pega el contenido de **build.yml.txt**. Un workflow antiguo que busque el nombre de ejecutable anterior debe actualizarse.

En **Actions → Compilar JJFOOX Client**, abre la ejecución del último commit. Si compila y pasan las pruebas, descarga el artefacto **JJFOOX-Client-Windows**. El flujo no publica releases automáticamente. Para compilar localmente en Windows usa ABRIR_CLIENTE.cmd o Visual Studio con el targeting pack de .NET Framework 4.8. VERIFICAR.cmd recompila y ejecuta las pruebas.

## Juego y personalización

[Guía de inicio, shaders, Discord y emotes](USO.txt)

El selector consulta el manifiesto de Mojang al abrirse. Filtra lanzamientos estables numéricos desde 1.21.11 y conserva una lista local de respaldo. El juego requiere Fabric API, Iris, Sodium y un cargador estable. La aparición de una versión en el selector no garantiza que Prism, Fabric ni todos los mods la admitan aún.

El cliente intenta añadir Sodium Extra, Lithium, FerriteCore, ModernFix, ImmediatelyFast, Entity Culling, More Culling, Enhanced Block Entities, BadOptimizations, Krypton, Dynamic FPS, FastQuit, Reese’s Sodium Options y Mod Menu. Los componentes opcionales pueden quedar fuera por disponibilidad, problemas de red o conflictos declarados. El aviso de inicio y el registro de instancia indican las omisiones. Cada versión conserva mundos y bibliotecas independientes.

La pestaña Estilo y Discord controla [Phase’s Discord Rich Presence](https://modrinth.com/mod/25psa7hI), [Cosmetica](https://modrinth.com/mod/cosmetica), [Wavey Capes](https://modrinth.com/mod/wavey-capes), [3D Skin Layers](https://modrinth.com/mod/3dskinlayers) y [Emotecraft](https://modrinth.com/mod/emotecraft). El cliente solicita confirmación antes de incluir Discord por primera vez. Si desactivas un módulo pulsa JUGAR para reconstruir el pack antes de abrirlo directamente en Prism. Los servicios externos tienen sus propios ajustes de privacidad.

## Pruebas y alcance

Edición experimental para Windows x64. El flujo prueba filtros, metadatos de instancias, ajustes, hashes y extracción de un ZIP sintético sin conexión. El arranque de Minecraft, la interfaz, la disponibilidad real de mods, la integración de Discord y los FPS requieren verificación en Windows. Las reparaciones y cambios de módulos respaldan las carpetas anteriores. Copia tus mundos importantes antes de cambiar de instalación.

Los archivos de terceros se obtienen bajo demanda desde [Modrinth](https://modrinth.com/), [Fabric](https://fabricmc.net/) y [Prism Launcher](https://prismlauncher.org/). Proyecto independiente de Minecraft, Microsoft, Mojang y los clientes mencionados como referencia.

## Corrección para Fabric 1.21.11

Cierra Minecraft y abre la nueva compilación. Selecciona 1.21.11 y usa **Ajustes → Reparar y jugar**. La instalación anterior de esta versión se revalida automáticamente. El cliente conserva los mundos y hace una copia de la carpeta de mods antes de reemplazarla.

Para Sodium Extra y Reese’s Sodium Options se revisan hasta cinco publicaciones estables de Fabric para la versión elegida. Se compara la dependencia de Sodium dentro del JAR con el Sodium instalado por el cliente. Se admiten coincidencias exactas, alternativas y el comodín global. Si solo hay rangos sin verificar o faltan datos, se omite ese complemento y se registra el motivo. Esto no verifica todas las incompatibilidades posibles entre mods.
