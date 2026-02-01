# language: pt-BR
Funcionalidade: Health Check
  Como um operador do sistema
  Eu quero verificar a saude da aplicacao
  Para garantir que os servicos estao funcionando

  Cenario: Verificar liveness da aplicacao
    Quando eu faco uma requisicao GET para "/health/live"
    Entao o status da resposta deve ser 200
    E a resposta deve conter o campo "status" com valor "ok"
