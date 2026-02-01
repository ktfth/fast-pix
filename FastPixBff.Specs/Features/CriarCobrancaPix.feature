# language: pt-BR
Funcionalidade: Criar Cobranca Pix
  Como um sistema integrado
  Eu quero criar cobranças via Pix
  Para receber pagamentos dos clientes

  Contexto:
    Dado que o servico Asaas esta disponivel

  Cenario: Criar cobranca Pix com dados validos
    Dado que eu tenho os seguintes dados do cliente:
      | Campo       | Valor                |
      | name        | Joao da Silva        |
      | cpfCnpj     | 12345678901          |
      | email       | joao@email.com       |
      | mobilePhone | 11999999999          |
    E o valor da cobranca e 150.50
    E a descricao e "Pagamento de servico"
    Quando eu envio a requisicao para criar a cobranca Pix
    Entao o status da resposta deve ser 200
    E a resposta deve conter um "paymentId"
    E a resposta deve conter um "customerId"
    E a resposta deve conter um "encodedImage"
    E a resposta deve conter um "payload"
    E o status do pagamento deve ser "PENDING"

  Cenario: Criar cobranca Pix apenas com campos obrigatorios
    Dado que eu tenho os seguintes dados do cliente:
      | Campo   | Valor           |
      | name    | Maria Santos    |
      | cpfCnpj | 98765432100     |
    E o valor da cobranca e 50.00
    Quando eu envio a requisicao para criar a cobranca Pix
    Entao o status da resposta deve ser 200
    E a resposta deve conter um "paymentId"

  Cenario: Criar cobranca Pix com data de vencimento especifica
    Dado que eu tenho os seguintes dados do cliente:
      | Campo   | Valor         |
      | name    | Pedro Almeida |
      | cpfCnpj | 11122233344   |
    E o valor da cobranca e 200.00
    E a data de vencimento e daqui a 7 dias
    Quando eu envio a requisicao para criar a cobranca Pix
    Entao o status da resposta deve ser 200
    E a resposta deve conter a data de vencimento correta

  Cenario: Criar cobranca Pix com referencia externa
    Dado que eu tenho os seguintes dados do cliente:
      | Campo   | Valor        |
      | name    | Ana Costa    |
      | cpfCnpj | 55566677788  |
    E o valor da cobranca e 100.00
    E a referencia externa e "PEDIDO-12345"
    Quando eu envio a requisicao para criar a cobranca Pix
    Entao o status da resposta deve ser 200

  Cenario: Falha ao criar cobranca sem nome do cliente
    Dado que eu tenho os seguintes dados do cliente:
      | Campo   | Valor       |
      | cpfCnpj | 12345678901 |
    E o valor da cobranca e 100.00
    Quando eu envio a requisicao para criar a cobranca Pix
    Entao o status da resposta deve ser 400
    E a resposta deve conter erro "Nome do cliente e obrigatorio."

  Cenario: Falha ao criar cobranca sem CPF/CNPJ
    Dado que eu tenho os seguintes dados do cliente:
      | Campo | Valor         |
      | name  | Joao da Silva |
    E o valor da cobranca e 100.00
    Quando eu envio a requisicao para criar a cobranca Pix
    Entao o status da resposta deve ser 400
    E a resposta deve conter erro "CPF/CNPJ e obrigatorio."

  Cenario: Falha ao criar cobranca com valor zero
    Dado que eu tenho os seguintes dados do cliente:
      | Campo   | Valor         |
      | name    | Joao da Silva |
      | cpfCnpj | 12345678901   |
    E o valor da cobranca e 0
    Quando eu envio a requisicao para criar a cobranca Pix
    Entao o status da resposta deve ser 400
    E a resposta deve conter erro "Valor deve ser maior que zero."

  Cenario: Falha ao criar cobranca com valor negativo
    Dado que eu tenho os seguintes dados do cliente:
      | Campo   | Valor         |
      | name    | Joao da Silva |
      | cpfCnpj | 12345678901   |
    E o valor da cobranca e -50.00
    Quando eu envio a requisicao para criar a cobranca Pix
    Entao o status da resposta deve ser 400
    E a resposta deve conter erro "Valor deve ser maior que zero."

  Cenario: Criar cobranca Pix com CNPJ
    Dado que eu tenho os seguintes dados do cliente:
      | Campo   | Valor                  |
      | name    | Empresa XPTO Ltda      |
      | cpfCnpj | 12345678000199         |
      | email   | contato@empresa.com.br |
    E o valor da cobranca e 5000.00
    Quando eu envio a requisicao para criar a cobranca Pix
    Entao o status da resposta deve ser 200
    E a resposta deve conter um "paymentId"
