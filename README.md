# ⚡ UltraFPS Client

Cliente modular de rendimiento para **Minecraft Java 1.20.1 · Fabric · Windows**. Interfaz original en C# / Windows Forms, presets gráficos y un generador de modpacks compatible con Modrinth. Usa Prism Launcher oficial como motor externo para la autenticación, descarga y ejecución del juego.

## Características

- 18 mods candidatos, entre ellos Sodium, Sodium Extra, Iris, Lithium, FerriteCore, ModernFix, ImmediatelyFast y Entity Culling.
- Perfiles Turbo FPS, Equilibrado e Iris listo.
- Asignación de RAM adaptada a la máquina e instancia separada.
- Generación de paquetes `.mrpack` con metadatos y hashes oficiales de Modrinth.
- Lanzamiento del cliente mediante la CLI de Prism Launcher.
- No necesita Electron, no solicita credenciales Microsoft y no modifica el Registro de Windows.

Los mods opcionales incompatibles según los metadatos publicados pueden omitirse. No se garantiza una cifra de FPS concreta: depende del hardware y el mundo.

## Descargar el ejecutable con GitHub Actions

1. Crea un repositorio en GitHub y sube el **contenido** de esta carpeta, incluyendo `.github`.
2. En la pestaña **Actions**, abre el workflow **Compilar UltraFPS Client**.
3. Si aún no se ejecutó, pulsa **Run workflow**. La subida también dispara el workflow.
4. Al terminar correctamente, descarga el artefacto **UltraFPS-Client-Windows** de la parte inferior de la ejecución.
5. Extrae el artefacto, abre `UltraFPSClient.exe` y sigue `USO.txt`.

El workflow compila en Windows con MSBuild y ejecuta una prueba sin red ni interfaz. No publica automáticamente una Release ni distribuye Minecraft o los JAR de los mods. El artefacto se conserva durante 14 días.

## Compilar y desarrollar localmente

Requiere Windows 10/11 y .NET Framework 4.8 para el proyecto. Para compilar con Visual Studio 2022, instala la carga de trabajo de desarrollo de escritorio de .NET y el targeting pack 4.8. Abre `src/UltraFPSClient.csproj` y compila Release.

También puedes abrir `ABRIR_CLIENTE.cmd` para compilar con el compilador .NET Framework normalmente integrado en Windows, sin instalar Visual Studio. `VERIFICAR.cmd` recompila y ejecuta la prueba local sin acceso a internet.

## Estructura

```text
.github/workflows/build.yml       Compilación y pruebas automáticas
src/Client.cs                     Código fuente (GUI, pack, Prism)
src/UltraFPSClient.csproj         Proyecto MSBuild
ABRIR_CLIENTE.cmd                  Compilación local y arranque
VERIFICAR.cmd                      Autoprueba local
USO.txt                            Guía de instalación del cliente
.gitignore                         Exclusión de datos privados y binarios
```

## Pruebas y limitaciones

El repositorio está preparado para compilar y probar en Windows; el primer workflow real aún debe ejecutarse. La autoprueba usa datos sintéticos para revisar creación de ZIP/MRPACK, JSON, metadatos y modificación de opciones. No valida la autenticación de Microsoft ni la compatibilidad real de todos los mods; eso requiere ejecutar Minecraft.

## Créditos

- [Fabric](https://fabricmc.net/) y [Fabric Meta](https://github.com/FabricMC/fabric-meta)
- [Modrinth](https://modrinth.com/) — [API](https://docs.modrinth.com/api/)
- [Prism Launcher](https://prismlauncher.org/) — [CLI](https://prismlauncher.org/wiki/getting-started/command-line-interface/)

Proyecto independiente, no afiliado a Mojang, Microsoft, Fabric, Modrinth ni Prism Launcher. Los mods pertenecen a sus respectivos autores; no están incluidos en el repositorio. Antes de publicar con una licencia de código abierto, el propietario debe elegir una licencia para este proyecto.
