#!/bin/bash
# Script para executar testes Newman

set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
POSTMAN_DIR="$SCRIPT_DIR/../../postman"
REPORTS_DIR="$SCRIPT_DIR/reports"

# Criar diretório de relatórios
mkdir -p "$REPORTS_DIR"

# Cores para output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m' # No Color

# Função para exibir uso
usage() {
    echo "Uso: $0 [ambiente] [opções]"
    echo ""
    echo "Ambientes:"
    echo "  local       Testa contra localhost:7000 (padrão)"
    echo "  sandbox     Testa contra sandbox.fastpix.com"
    echo "  production  Testa contra api.fastpix.com"
    echo ""
    echo "Opções:"
    echo "  --smoke     Executa apenas testes de smoke (health checks)"
    echo "  --full      Executa todos os testes"
    echo "  --flow      Executa apenas o fluxo completo"
    echo "  --report    Gera relatório HTML"
    echo ""
    echo "Exemplos:"
    echo "  $0 local --smoke"
    echo "  $0 sandbox --full --report"
}

# Verificar se Newman está instalado
if ! command -v newman &> /dev/null; then
    echo -e "${RED}Newman não encontrado. Instalando...${NC}"
    npm install -g newman newman-reporter-htmlextra
fi

# Parâmetros padrão
ENVIRONMENT="local"
TEST_TYPE="full"
GENERATE_REPORT=false

# Processar argumentos
while [[ $# -gt 0 ]]; do
    case $1 in
        local|sandbox|production)
            ENVIRONMENT="$1"
            shift
            ;;
        --smoke)
            TEST_TYPE="smoke"
            shift
            ;;
        --full)
            TEST_TYPE="full"
            shift
            ;;
        --flow)
            TEST_TYPE="flow"
            shift
            ;;
        --report)
            GENERATE_REPORT=true
            shift
            ;;
        --help|-h)
            usage
            exit 0
            ;;
        *)
            echo -e "${RED}Argumento desconhecido: $1${NC}"
            usage
            exit 1
            ;;
    esac
done

echo -e "${YELLOW}========================================${NC}"
echo -e "${YELLOW}FastPix BFF - Testes Newman${NC}"
echo -e "${YELLOW}========================================${NC}"
echo -e "Ambiente: ${GREEN}$ENVIRONMENT${NC}"
echo -e "Tipo: ${GREEN}$TEST_TYPE${NC}"
echo ""

# Definir arquivo de environment
ENV_FILE="$POSTMAN_DIR/environments/${ENVIRONMENT}.postman_environment.json"
COLLECTION_FILE="$POSTMAN_DIR/FastPix-BFF.postman_collection.json"

# Verificar arquivos
if [[ ! -f "$ENV_FILE" ]]; then
    echo -e "${RED}Arquivo de ambiente não encontrado: $ENV_FILE${NC}"
    exit 1
fi

if [[ ! -f "$COLLECTION_FILE" ]]; then
    echo -e "${RED}Collection não encontrada: $COLLECTION_FILE${NC}"
    exit 1
fi

# Definir pasta de testes baseado no tipo
case $TEST_TYPE in
    smoke)
        FOLDER="--folder Health"
        ;;
    flow)
        FOLDER="--folder 'Fluxo Completo'"
        ;;
    full)
        FOLDER=""
        ;;
esac

# Montar comando Newman
NEWMAN_CMD="newman run \"$COLLECTION_FILE\" \
    --environment \"$ENV_FILE\" \
    --reporters cli,json \
    --reporter-json-export \"$REPORTS_DIR/results-${ENVIRONMENT}-${TEST_TYPE}.json\" \
    $FOLDER"

# Adicionar reporter HTML se solicitado
if [[ "$GENERATE_REPORT" == true ]]; then
    NEWMAN_CMD="$NEWMAN_CMD \
        --reporters cli,json,htmlextra \
        --reporter-htmlextra-export \"$REPORTS_DIR/report-${ENVIRONMENT}-${TEST_TYPE}.html\" \
        --reporter-htmlextra-title \"FastPix BFF - ${ENVIRONMENT^} - ${TEST_TYPE^}\""
fi

# Executar testes
echo -e "${YELLOW}Executando testes...${NC}"
echo ""

eval $NEWMAN_CMD

EXIT_CODE=$?

echo ""
if [[ $EXIT_CODE -eq 0 ]]; then
    echo -e "${GREEN}========================================${NC}"
    echo -e "${GREEN}Todos os testes passaram!${NC}"
    echo -e "${GREEN}========================================${NC}"
else
    echo -e "${RED}========================================${NC}"
    echo -e "${RED}Alguns testes falharam!${NC}"
    echo -e "${RED}========================================${NC}"
fi

if [[ "$GENERATE_REPORT" == true ]]; then
    echo ""
    echo -e "Relatório gerado: ${GREEN}$REPORTS_DIR/report-${ENVIRONMENT}-${TEST_TYPE}.html${NC}"
fi

exit $EXIT_CODE
