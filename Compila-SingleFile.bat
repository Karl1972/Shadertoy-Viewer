@echo off
echo ================================================
echo  Compilazione GLSLViewer in single-file
echo ================================================
echo.

REM Pulizia build precedenti
if exist "bin\Release" rmdir /s /q "bin\Release"
if exist "publish" rmdir /s /q "publish"

echo Compilazione in corso...
echo.

REM Pubblica come single-file
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish

if %ERRORLEVEL% EQU 0 (
    echo.
    echo ================================================
    echo  Compilazione completata con successo!
    echo ================================================
    echo.
    echo L'eseguibile si trova in: publish\GLSLViewer.exe
    echo.
    echo NOTA: Ricordati di copiare anche i file shader:
    echo   - shadertoy.glsl
    echo   - shader.vert
    echo.
    
    REM Copia automaticamente i file shader nella cartella publish
    copy /Y shadertoy.glsl publish\ >nul
    copy /Y shader.vert publish\ >nul
    echo File shader copiati automaticamente nella cartella publish
    echo.
    echo Puoi ora distribuire l'intera cartella "publish"!
    echo.
    pause
) else (
    echo.
    echo ================================================
    echo  ERRORE durante la compilazione!
    echo ================================================
    echo.
    pause
)
