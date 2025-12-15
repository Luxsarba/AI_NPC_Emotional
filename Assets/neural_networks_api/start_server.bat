@echo off
chcp 65001 >nul
echo Запуск Uvicorn сервера...

if not exist ".venv" (
    echo.
    echo ОШИБКА: Папка .venv не найдена в текущей директории!
    echo Убедитесь, что вы запускаете этот bat-файл из корня проекта.
    pause
    exit /b 1
)

set VENV_PYTHON=.venv\Scripts\python.exe

if not exist "%VENV_PYTHON%" (
    echo.
    echo ОШИБКА: Не найден %VENV_PYTHON%
    echo Возможно, виртуальное окружение повреждено или создано не через venv.
    pause
    exit /b 1
)

call .venv\Scripts\activate.bat

echo.
"%VENV_PYTHON%" -m uvicorn api.main:app --port 8000

echo.
echo Сервер остановлен.
pause