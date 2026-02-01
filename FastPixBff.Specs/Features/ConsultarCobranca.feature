# language: pt-BR
Funcionalidade: Consultar Cobranca
  Como um sistema integrado
  Eu quero consultar o status de uma cobranca Pix
  Para acompanhar o pagamento

  Contexto:
    Dado que o servico Asaas esta disponivel

  Cenario: Consultar cobranca existente
    Dado que existe uma cobranca com id "pay_mock_000001"
    Quando eu faco uma requisicao GET para "/api/charges/pay_mock_000001"
    Entao o status da resposta deve ser 200
    E a resposta deve ter o campo "id"
    E a resposta deve ter o campo "status"

  Cenario: Consultar cobranca pendente
    Dado que existe uma cobranca pendente
    Quando eu consulto a cobranca pelo id
    Entao o status da resposta deve ser 200
    E o status do pagamento deve ser "PENDING"

  Cenario: Consultar cobranca apos criacao
    Dado que eu criei uma cobranca Pix com sucesso
    Quando eu consulto a cobranca pelo id retornado
    Entao o status da resposta deve ser 200
    E a resposta deve conter os dados da cobranca
