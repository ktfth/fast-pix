@echo off
setlocal enabledelayedexpansion

:: Script para executar testes Newman no Windows

set SCRIPT_DIR=%~dp0
set POSTMAN_DIR=%SCRIPT_DIR%..\..\postman
set REPORTS_DIR=%SCRIPT_DIR%reports

:: Criar diretório de relatórios
if not exist "%REPORTS_DIR%" mkdir "%REPORTS_DIR%"

:: Parâmetros padrão
set ENVIRONMENT=local
set TEST_TYPE=full
set GENERATE_REPORT=false
set FOLDER=

:: Processar argumentos
:parse_args
if "%~1"=="" goto :run_tests
if /i "%~1"=="local" set ENVIRONMENT=local& shift & goto :parse_args
if /i "%~1"=="sandbox" set ENVIRONMENT=sandbox& shift & goto :parse_args
if /i "%~1"=="production" set ENVIRONMENT=production& shift & goto :parse_args
if /i "%~1"=="--smoke" set TEST_TYPE=smoke& set FOLDER=--folder Health& shift & goto :parse_args
if /i "%~1"=="--full" set TEST_TYPE=full& set FOLDER=& shift & goto :parse_args
if /i "%~1"=="--flow" set TEST_TYPE=flow& set "FOLDER=--folder "Fluxo Completo""& shift & goto :parse_args
if /i "%~1"=="--report" set GENERATE_REPORT=true& shift & goto :parse_args
if /i "%~1"=="--help" goto :usage
if /i "%~1"=="-h" goto :usage
echo Argumento desconhecido: %~1
goto :usage

:usage
echo.
echo Uso: %~nx0 [ambiente] [opcoes]
echo.
echo Ambientes:
echo   local       Testa contra localhost:5177 (padrao)
echo   sandbox     Testa contra sandbox.fastpix.com
echo   production  Testa contra api.fastpix.com
echo.
echo Opcoes:
echo   --smoke     Executa apenas testes de smoke (health checks)
echo   --full      Executa todos os testes
echo   --flow      Executa apenas o fluxo completo
echo   --report    Gera relatorio HTML
echo.
echo Exemplos:
echo   %~nx0 local --smoke
echo   %~nx0 sandbox --full --report
exit /b 0

:run_tests
echo ========================================
echo FastPix BFF - Testes Newman
echo ========================================
echo Ambiente: %ENVIRONMENT%
echo Tipo: %TEST_TYPE%
echo.

set ENV_FILE=%POSTMAN_DIR%\environments\%ENVIRONMENT%.postman_environment.json
set COLLECTION_FILE=%POSTMAN_DIR%\FastPix-BFF.postman_collection.json

:: Verificar arquivos
if not exist "%ENV_FILE%" (
    echo ERRO: Arquivo de ambiente nao encontrado: %ENV_FILE%
    exit /b 1
)

if not exist "%COLLECTION_FILE%" (
    echo ERRO: Collection nao encontrada: %COLLECTION_FILE%
    exit /b 1
)

:: Verificar se Newman está instalado
where newman >nul 2>&1
if errorlevel 1 (
    echo Newman nao encontrado. Instalando...
    npm install -g newman newman-reporter-htmlextra
)

:: Montar comando Newman
set NEWMAN_CMD=newman run "%COLLECTION_FILE%" --environment "%ENV_FILE%" --reporters cli,json --reporter-json-export "%REPORTS_DIR%\results-%ENVIRONMENT%-%TEST_TYPE%.json" %FOLDER%

if "%GENERATE_REPORT%"=="true" (
    set NEWMAN_CMD=!NEWMAN_CMD! --reporters cli,json,htmlextra --reporter-htmlextra-export "%REPORTS_DIR%\report-%ENVIRONMENT%-%TEST_TYPE%.html" --reporter-htmlextra-title "FastPix BFF - %ENVIRONMENT% - %TEST_TYPE%"
)

:: Executar testes
echo Executando testes...
echo.

%NEWMAN_CMD%

set EXIT_CODE=%errorlevel%

echo.
if %EXIT_CODE%==0 (
    echo ========================================
    echo Todos os testes passaram!
    echo ========================================
) else (
    echo ========================================
    echo Alguns testes falharam!
    echo ========================================
)

if "%GENERATE_REPORT%"=="true" (
    echo.
    echo Relatorio gerado: %REPORTS_DIR%\report-%ENVIRONMENT%-%TEST_TYPE%.html
)

exit /b %EXIT_CODE%
