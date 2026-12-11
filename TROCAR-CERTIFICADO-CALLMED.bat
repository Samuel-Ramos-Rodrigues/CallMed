@echo off
setlocal
cd /d "%~dp0mobile\android" || goto :erro
call "%~dp0mobile\android\CONFIGURAR-JAVA.bat"
if errorlevel 1 goto :erro
set "JAVA_CMD=%JAVA_HOME%\bin\java.exe"
"%JAVA_CMD%" -cp "assinador\gson-2.11.0.jar" AssinaturaLocal.java --trocar-certificado
if errorlevel 1 goto :erro
pause
exit /b 0
:erro
echo A assinatura nao foi concluida. Confira a mensagem acima.
pause
exit /b 1
