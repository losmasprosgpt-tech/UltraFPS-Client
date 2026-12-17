@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo No se encontro el compilador de .NET Framework 4.x.
  echo Necesitas Windows 10 u 11 con .NET Framework habilitado.
  pause
  exit /b 1
)
if not exist "UltraFPSClient.exe" (
  echo Preparando el ejecutable UltraFPS Client...
  "%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 /out:UltraFPSClient.exe /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll /r:System.IO.Compression.dll "src\Client.cs"
  if errorlevel 1 (
    echo La compilacion no ha terminado. Envia una captura de este error.
    pause
    exit /b 1
  )
)
start "" "%~dp0UltraFPSClient.exe"
endlocal
