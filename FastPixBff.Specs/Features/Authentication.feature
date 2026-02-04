# language: en
Feature: Authentication Flow
  Para garantir segurança e acesso ao sistema
  Como um usuário do sistema
  Eu preciso fazer login com credenciais válidas

  Background:
    Given a aplicação FastPix Web está rodando
    And a API FastPix está rodando em "http://host.docker.internal:7000"
    And existe um cliente válido com ClientId "dev-client"

  @critical @authentication
  Scenario: Login bem-sucedido com redirecionamento
    Given estou na página de login "/login"
    When preencho o campo "clientId" com "dev-client"
    And preencho o campo "clientSecret" com "dev-secret"
    And clico no botão "Entrar"
    Then devo ser redirecionado para "/"
    And devo ver o dashboard com estatísticas
    And o cookie "FastPixAuth" deve estar presente
    And o cookie deve conter claims válidos do JWT

  @critical @authentication
  Scenario: Login com credenciais inválidas
    Given estou na página de login "/login"
    When preencho o campo "clientId" com "invalid-client"
    And preencho o campo "clientSecret" com "wrong-secret"
    And clico no botão "Entrar"
    Then devo permanecer na página de login
    And devo ver a mensagem "Credenciais inválidas"
    And o cookie "FastPixAuth" NÃO deve estar presente

  @critical @authentication
  Scenario: Acesso a página protegida sem autenticação
    Given NÃO estou autenticado
    When tento acessar "/"
    Then devo ser redirecionado para "/login?ReturnUrl=%2F"

  @critical @authentication
  Scenario: Retorno à página solicitada após login
    Given NÃO estou autenticado
    When tento acessar "/charges"
    Then devo ser redirecionado para "/login?ReturnUrl=%2Fcharges"
    When preencho as credenciais válidas
    And clico no botão "Entrar"
    Then devo ser redirecionado para "/charges"

  @critical @authentication @technical
  Scenario: Fluxo técnico de autenticação via Form POST
    Given estou na página de login
    When submeto o formulário HTML com method="post" action="/auth/login"
    Then o servidor deve:
      | Ação                                      |
      | Validar credenciais via POST /auth/token |
      | Criar cookie via SignInAsync             |
      | Retornar HTTP 302 Redirect               |
      | Incluir Set-Cookie header no response    |
    And o browser deve:
      | Ação                                  |
      | Seguir o redirect automaticamente     |
      | Incluir cookie na próxima requisição |
    And o Blazor Server deve:
      | Ação                                       |
      | Carregar com HttpContext autenticado      |
      | Reconhecer usuário via Cookie Auth        |
      | Permitir acesso a rotas com [Authorize]   |

  @critical @do-not-change
  Scenario: Arquitetura de autenticação - NÃO MODIFICAR
    Given a solução de autenticação atual
    Then a arquitetura DEVE seguir estes princípios:
      | Princípio                                                    | Motivo                                      |
      | Formulário HTML tradicional com method="post"                | Evita problemas com WebSocket              |
      | Endpoint /auth/login processa form data                      | Servidor tem controle total do fluxo       |
      | SignInAsync cria cookie de autenticação                      | Integração nativa com ASP.NET Core         |
      | Results.Redirect retorna HTTP 302                            | Browser segue redirect com cookie          |
      | AuthenticationStateProvider PADRÃO do Blazor                 | Sem customizações, usa HttpContext         |
      | Cookie Authentication como esquema único                     | Simples, confiável, testado há anos        |
      | Token JWT salvo em LocalStorage                              | Para chamadas à API externa via Bearer     |
      | AuthorizedHandler adiciona Bearer token em chamadas HTTP     | API backend valida JWT                     |
    And NÃO DEVE usar:
      | Anti-Pattern                                   | Por quê                                 |
      | EditForm com OnValidSubmit                     | Causa problemas com WebSocket           |
      | NavigateTo com forceLoad no cliente            | Cookie não é enviado corretamente       |
      | JavaScript para redirect (location.assign)     | WebSocket disconnected error            |
      | Custom AuthenticationStateProvider             | Conflito com Cookie Auth nativo         |
      | Mixing SSR forms com Interactive Server        | Causa loops e state issues              |
      | NotifyAuthenticationStateChanged manual        | Framework já faz isso automaticamente   |

  @api-integration
  Scenario: Chamadas autenticadas à API backend
    Given estou autenticado no FastPix Web
    When acesso o dashboard
    Then as chamadas HTTP devem:
      | Header                          | Valor                     |
      | Authorization                   | Bearer {token-from-localStorage} |
    And a API deve responder com 200 OK
    And NÃO deve retornar 401 Unauthorized
