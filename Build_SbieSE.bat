@echo off
cd /d "%~dp0"

for /f %%I in ('powershell -NoProfile -Command "Get-Date -Format 'yyMM.ddHH'"') do set VER=1.0.%%I

(
echo using System.Reflection;
echo [assembly: AssemblyVersion("%VER%"^)]
echo [assembly: AssemblyFileVersion("%VER%"^)]
echo [assembly: AssemblyInformationalVersion("%VER%"^)]
) > Version.cs

set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"

if not exist "%CSC%" (
    echo [ERROR] csc.exe not found!
    if exist Version.cs del Version.cs
    pause
    exit /b 1
)

set "ICON_ARG="
if exist "SbieSE.ico" set "ICON_ARG=/win32icon:SbieSE.ico"

echo Building SbieSE.exe (v%VER%)...
"%CSC%" /nologo /target:winexe /optimize+ /utf8output %ICON_ARG% /reference:System.Management.dll /reference:Microsoft.CSharp.dll /out:SbieSE.exe SbieSE.cs Version.cs
set BUILD_ERR=%errorlevel%

if exist Version.cs del Version.cs

if %BUILD_ERR% equ 0 (
    echo [OK] SbieSE.exe successfully built!
) else (
    echo [ERROR] Build failed!
)

pause
