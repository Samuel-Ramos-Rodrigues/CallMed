@echo off
setlocal
cd /d "%~dp0" || goto erro
call "%~dp0CONFIGURAR-JAVA.bat"
if errorlevel 1 goto erro
set "CALLMED_GRADLE_JDK=%JAVA_HOME:\=/%"
call gradlew.bat --no-daemon "-Dorg.gradle.java.home=%CALLMED_GRADLE_JDK%" :app:prepararApkSite
if errorlevel 1 goto erro
echo APK e release.json preparados para o site.
pause
exit /b 0
:erro
echo Falha ao compilar. Confira o erro acima.
pause
exit /b 1
