@echo off
echo ========================================
echo Установка @tanstack/react-virtual
echo ========================================
echo.

cd /d "%~dp0"

echo Проверка наличия npm...
where npm >nul 2>&1
if %ERRORLEVEL% NEQ 0 (
    echo ОШИБКА: npm не найден в PATH!
    echo.
    echo Пожалуйста, установите Node.js с официального сайта:
    echo https://nodejs.org/
    echo.
    pause
    exit /b 1
)

echo npm найден!
echo.
echo Установка @tanstack/react-virtual...
call npm install @tanstack/react-virtual

if %ERRORLEVEL% EQU 0 (
    echo.
    echo ========================================
    echo УСТАНОВКА ЗАВЕРШЕНА УСПЕШНО!
    echo ========================================
    echo.
    echo Пакет @tanstack/react-virtual установлен.
    echo Теперь можно перезапустить dev сервер.
    echo.
) else (
    echo.
    echo ========================================
    echo ОШИБКА ПРИ УСТАНОВКЕ
    echo ========================================
    echo.
    echo Не удалось установить пакет.
    echo Проверьте подключение к интернету и права доступа.
    echo.
)

pause

