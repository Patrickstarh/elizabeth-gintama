@echo off
setlocal
set "PET_COMPILER=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%PET_COMPILER%" (
    echo .NET Framework C# compiler was not found.
    exit /b 1
)
"%PET_COMPILER%" /nologo /target:winexe /optimize+ /codepage:65001 /out:"%~dp0Elizabeth.exe" /reference:System.Drawing.dll /reference:System.Windows.Forms.dll ^
    /resource:"%~dp0assets\episode-233-placard.paths",Placard.233 ^
    /resource:"%~dp0assets\episode-232-placard.paths",Placard.232 ^
    /resource:"%~dp0assets\episode-025-placard.paths",Placard.025 ^
    /resource:"%~dp0assets\episode-058-placard.paths",Placard.058 ^
    /resource:"%~dp0assets\episode-123-placard.paths",Placard.123 ^
    /resource:"%~dp0assets\episode-233-pimple-placard.paths",Placard.233.Pimple ^
    /resource:"%~dp0assets\movie-benizakura-placard.paths",Placard.Benizakura ^
    /resource:"%~dp0assets\placard-handwriting.ttf",Placard.Handwriting ^
    /resource:"%~dp0assets\placard-yozai-ofl.txt",Placard.HandwritingLicense "%~dp0src\*.cs"
exit /b %ERRORLEVEL%
