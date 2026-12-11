@echo off
rem JAVA_HOME must remain available to caller. Do not use setlocal here.
set "CALLMED_JDK="
set "CALLMED_JDK_FILE=%TEMP%\callmed-jdk-%RANDOM%-%RANDOM%.txt"
powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "%~dp0SELECIONAR-JAVA.ps1" -OutputFile "%CALLMED_JDK_FILE%"
if errorlevel 1 goto :java_error
if not exist "%CALLMED_JDK_FILE%" goto :java_error
set /p "CALLMED_JDK=" < "%CALLMED_JDK_FILE%"
del /q "%CALLMED_JDK_FILE%" >nul 2>&1
if not defined CALLMED_JDK goto :java_error
:trim_jdk
if "%CALLMED_JDK:~-1%"=="\" (
    set "CALLMED_JDK=%CALLMED_JDK:~0,-1%"
    goto :trim_jdk
)
if "%CALLMED_JDK:~-1%"=="/" (
    set "CALLMED_JDK=%CALLMED_JDK:~0,-1%"
    goto :trim_jdk
)
if not defined CALLMED_JDK goto :java_error
if not exist "%CALLMED_JDK%\bin\java.exe" goto :java_error
if not exist "%CALLMED_JDK%\bin\javac.exe" goto :java_error
set "JAVA_HOME=%CALLMED_JDK%"
set "PATH=%JAVA_HOME%\bin;%PATH%"
echo Java selecionado: "%JAVA_HOME%"
"%JAVA_HOME%\bin\java.exe" -version
if errorlevel 1 goto :java_error
exit /b 0
:java_error
if exist "%CALLMED_JDK_FILE%" del /q "%CALLMED_JDK_FILE%" >nul 2>&1
echo Nao foi possivel selecionar um JDK compativel.
echo Instale o JDK 17: winget install EclipseAdoptium.Temurin.17.JDK
exit /b 1
