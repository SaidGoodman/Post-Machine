@echo off
REM Компиляция справочной системы в CHM.
REM Требуется установленный Microsoft HTML Help Workshop.
REM Обычно hhc.exe находится здесь:
REM C:\Program Files (x86)\HTML Help Workshop\hhc.exe

set HHC="C:\Program Files (x86)\HTML Help Workshop\hhc.exe"

if not exist %HHC% (
    echo hhc.exe не найден. Установите Microsoft HTML Help Workshop или исправьте путь в этом файле.
    pause
    exit /b 1
)

%HHC% PostMachineHelp.hhp
pause
