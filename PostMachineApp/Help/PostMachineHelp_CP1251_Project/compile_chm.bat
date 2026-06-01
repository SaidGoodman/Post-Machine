@echo off
set HHW=%ProgramFiles(x86)%\HTML Help Workshop\hhc.exe
if not exist "%HHW%" set HHW=%ProgramFiles%\HTML Help Workshop\hhc.exe
if not exist "%HHW%" (
    echo HTML Help Workshop hhc.exe not found.
    echo Install HTML Help Workshop or open PostMachineHelp.hhp manually.
    pause
    exit /b 1
)
"%HHW%" PostMachineHelp.hhp
pause
