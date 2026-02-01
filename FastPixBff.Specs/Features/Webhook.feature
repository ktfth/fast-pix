# language: pt-BR
Funcionalidade: Webhook Asaas
  Como o sistema FastPixBff
  Eu quero receber notificacoes do Asaas via webhook
  Para atualizar o status dos pagamentos

  Cenario: Receber notificacao de pagamento confirmado
    Dado que o webhook esta configurado sem token de autenticacao
    Quando eu recebo uma notificacao de webhook com evento "PAYMENT_CONFIRMED"
    E o pagamento tem id "pay_123456"
    Entao o status da resposta deve ser 200
    E a resposta deve confirmar o recebimento

  Cenario: Receber notificacao de pagamento recebido
    Dado que o webhook esta configurado sem token de autenticacao
    Quando eu recebo uma notificacao de webhook com evento "PAYMENT_RECEIVED"
    E o pagamento tem id "pay_789012"
    Entao o status da resposta deve ser 200
    E a resposta deve confirmar o recebimento

  Cenario: Receber notificacao de pagamento vencido
    Dado que o webhook esta configurado sem token de autenticacao
    Quando eu recebo uma notificacao de webhook com evento "PAYMENT_OVERDUE"
    E o pagamento tem id "pay_345678"
    Entao o status da resposta deve ser 200
    E a resposta deve confirmar o recebimento

  Cenario: Rejeitar webhook sem token quando configurado
    Dado que o webhook esta configurado com token "meu-token-secreto"
    Quando eu recebo uma notificacao de webhook sem o header de autenticacao
    Entao o status da resposta deve ser 401

  Cenario: Rejeitar webhook com token invalido
    Dado que o webhook esta configurado com token "meu-token-secreto"
    Quando eu recebo uma notificacao de webhook com token "token-errado"
    Entao o status da resposta deve ser 401

  Cenario: Aceitar webhook com token valido
    Dado que o webhook esta configurado com token "meu-token-secreto"
    Quando eu recebo uma notificacao de webhook com token "meu-token-secreto"
    E o evento e "PAYMENT_CONFIRMED"
    Entao o status da resposta deve ser 200
    E a resposta deve confirmar o recebimento

  Cenario: Rejeitar webhook com payload invalido
    Dado que o webhook esta configurado sem token de autenticacao
    Quando eu recebo uma notificacao de webhook com payload invalido
    Entao o status da resposta deve ser 400
    E a resposta deve conter erro "Payload invalido."
