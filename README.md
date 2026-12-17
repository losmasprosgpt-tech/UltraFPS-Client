# UltraFPS Client 3.0

Launcher de Windows para Minecraft Java con instalación de Fabric, perfiles de rendimiento y dos bibliotecas de Modrinth. La interfaz tiene cuatro pestañas. **Jugar** prepara una instancia por versión. **Texturas** y **Shaders** permiten buscar, descargar y guardar paquetes. **Ajustes** reúne las opciones de memoria, gráficos y motor.

## Actualizar el repositorio

1. Extrae el ZIP y sube el contenido en la raíz de tu repositorio. La ruta del proyecto debe quedar como `src/UltraFPSClient.csproj`. Reemplaza los archivos de la edición anterior conservando tus propios cambios si los hay.
2. Revisa que exista `.github/workflows/build.yml`. Si el navegador omite la carpeta, crea o edita ese archivo con el contenido de `build.yml.txt`. No necesitas crear dos workflows.
3. Guarda los cambios y abre **Actions → Compilar UltraFPS Client**. Cuando termine correctamente, descarga **UltraFPS-Client-Windows** desde Artifacts. El flujo usa Windows, MSBuild y una prueba local sin conexión. No publica releases ni pide secretos.

Para agregar los archivos desde tu clon local, copia primero el contenido del ZIP al directorio del clon. Revisa los cambios antes de subirlos.

```bash
git status
git add src .github/workflows/build.yml .gitignore README.md USO.txt ABRIR_CLIENTE.cmd VERIFICAR.cmd build.yml.txt
git diff --cached --stat
git commit -m "UltraFPS 3 con selector de versión, texturas y shaders"
git push
```

## Jugar

Abre el ejecutable del artefacto o ejecuta `ABRIR_CLIENTE.cmd` desde la carpeta extraída. La primera vez el CMD compila el código C# localmente si aún no existe el ejecutable. Ejecuta `VERIFICAR.cmd` para recompilar después de editarlo. También puedes abrir el proyecto en Visual Studio con .NET Framework 4.8 y desarrollo de escritorio de .NET.

Elige **1.20.1**, **1.21.1** o **1.21.4**. Pulsa **JUGAR**. Necesitas internet en la primera instalación de cada versión y una cuenta Microsoft con acceso al juego. Si no se detecta Prism Launcher, se ofrece descargar la edición portable oficial x64 y comprobar el SHA-256 publicado en GitHub. Si la descarga falla, elige manualmente el ejecutable oficial desde Ajustes. Completa el asistente de Prism, habilita Java automático e inicia sesión. Si el asistente interrumpe el primer inicio, abre la instancia UltraFPS desde Prism o ciérralo y pulsa Jugar de nuevo.

## Qué se instala

Cada versión usa un pack propio. Sodium, Sodium Extra, Iris, Fabric API, Lithium y FerriteCore son obligatorios. Se intenta incluir ModernFix, ImmediatelyFast, Entity Culling, More Culling, Enhanced Block Entities, BadOptimizations, Krypton, Dynamic FPS, FastQuit, Reese’s Sodium Options y Mod Menu. Indium se considera únicamente en 1.20.1. Los opcionales pueden omitirse por disponibilidad o dependencias. El registro y el archivo ultrafps-v3.json de cada instancia detallan el resultado.

MakeUp Ultra Fast y Complementary Reimagined se buscan al instalar. Los shaders empiezan apagados. El catálogo permite buscar más paquetes para Iris. Las texturas descargadas se copian al iniciar el juego y se activan en Opciones → Paquetes de recursos. Los paquetes que requieren mods extra pueden necesitar configuración adicional. El cliente conserva las descargas por versión.

Los archivos locales se guardan en `%LOCALAPPDATA%\\UltraFPSClient`. Cada versión tiene mundos propios. Las reparaciones respaldan las carpetas de mods y shaders anteriores. Guarda copias de tus mundos antes de modificar una instancia. No publiques la carpeta de datos de Prism en GitHub.

## Estado de las pruebas

Versión experimental. Las pruebas automáticas incluidas comprueban los metadatos de las tres instancias, los filtros de búsqueda, las rutas, el hash de muestra, los ajustes y la extracción de un ZIP sintético. No inician Minecraft ni verifican los FPS o la compatibilidad de cada combinación de mods. Los servicios externos y las versiones publicadas pueden cambiar.

## Servicios y créditos

[Prism Launcher](https://prismlauncher.org/) gestiona Java, cuenta y ejecución. [Fabric Meta](https://github.com/FabricMC/fabric-meta) proporciona versiones del cargador y [Modrinth](https://modrinth.com/) ofrece el catálogo y las descargas. Los archivos de terceros se descargan desde sus fuentes al preparar el cliente. Proyecto independiente sin afiliación con Mojang, Microsoft, Prism, Lunar Client ni RealClient.
