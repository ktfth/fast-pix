# FastPix Nuxt Admin

Aplicação administrativa para gerenciamento de cobranças PIX usando a API FastPix com autenticação via Keycloak.

## 🚀 Tecnologias

- **Nuxt 3** - Framework Vue.js
- **TypeScript** - Tipagem estática
- **PrimeVue** - Biblioteca de componentes UI
- **Pinia** - Gerenciamento de estado
- **Tailwind CSS** - Estilização
- **Keycloak JS** - Autenticação SSO

## 📋 Pré-requisitos

- Node.js 18+
- npm ou yarn
- Kong + API FastPix rodando (padrão `http://localhost:8002`)
- Keycloak rodando (padrão `http://localhost:8081`)
- (Opcional) Docker para rodar a stack completa via `infra/`

## 🔧 Instalação

```bash
# Entrar no diretório
cd fast-pix-nuxt

# Instalar dependências
npm install

# Copiar arquivo de ambiente
cp .env.example .env

# Editar .env se necessário
# NUXT_PUBLIC_API_BASE_URL=http://localhost:8002
# NUXT_PUBLIC_KEYCLOAK_URL=http://localhost:8081
# NUXT_PUBLIC_KEYCLOAK_REALM=fastpix
# NUXT_PUBLIC_KEYCLOAK_CLIENT_ID=fastpix-admin
```

## 🏃 Executando

```bash
# Desenvolvimento
npm run dev

# Build para produção
npm run build

# Preview da build
npm run preview
```

A aplicação estará disponível em `http://localhost:3000`

## 🐳 Rodando via Docker Compose

```bash
cd infra/dev
docker compose up --build
```

URLs:
- Kong (proxy): `http://localhost:${KONG_PROXY_PORT}`
- Keycloak: `http://localhost:${KEYCLOAK_PORT}`
- Web (Nuxt): `http://localhost:${WEB_PORT}`

## 📁 Estrutura do Projeto

```
fast-pix-nuxt/
├── assets/           # CSS e recursos estáticos
│   └── css/
│       └── main.css
├── composables/      # Lógica reutilizável
│   ├── useAuth.ts           # Autenticação com Keycloak
│   └── useFastPixApi.ts     # Cliente da API
├── layouts/          # Layouts da aplicação
│   └── default.vue          # Layout padrão com menu
├── middleware/       # Middleware de rota
│   └── auth.ts              # Proteção de rotas autenticadas
├── pages/            # Rotas automáticas
│   ├── index.vue            # Dashboard
│   ├── login.vue            # Login (Keycloak)
│   ├── register.vue         # Aviso de cadastro centralizado
│   └── charges/
│       ├── index.vue        # Lista de cobranças
│       ├── create.vue       # Criar cobrança
│       └── [id].vue         # Detalhes da cobrança
├── plugins/          # Plugins Nuxt
│   ├── keycloak.client.ts   # Inicialização do Keycloak
│   └── primevue.ts          # Configuração PrimeVue
├── stores/           # Pinia stores
│   └── auth.ts              # Store de autenticação
├── public/           # Arquivos públicos
│   └── silent-check-sso.html
├── .env              # Variáveis de ambiente
├── .env.example      # Exemplo de variáveis
├── nuxt.config.ts    # Configuração do Nuxt
├── package.json      # Dependências
└── tsconfig.json     # Configuração TypeScript
```

## 🔐 Autenticação (Keycloak)

A aplicação usa SSO via Keycloak:

1. Usuário acessa `/login`
2. Redirecionamento para o Keycloak
3. Token OIDC recebido e mantido em memória
4. Requisições à API incluem `Authorization: Bearer {token}`
5. Middleware protege rotas autenticadas

### Credenciais de Desenvolvimento

```
Usuario: fastpix-admin
Senha: fastpix
```

## 📄 Páginas

### Dashboard (`/`)
- Estatísticas do dia (total, pagas, pendentes)
- Cobranças recentes
- Acesso rápido para criar nova cobrança

### Login (`/login`)
- Autenticação via Keycloak
- Redirecionamento automático após login

### Nova Cobrança (`/charges/create`)
- Formulário completo para criar cobranças PIX
- Validação de campos obrigatórios
- Exibição de QR Code após criação
- Cópia do código PIX

### Histórico (`/charges`)
- Listagem paginada de todas as cobranças
- Filtros e ordenação
- Navegação para detalhes

### Detalhes da Cobrança (`/charges/[id]`)
- Informações completas da cobrança
- QR Code PIX (para cobranças pendentes)
- Status visual
- Cópia do código PIX

### Registro (`/register`)
- Cadastro é centralizado no Keycloak

## 🔌 API Endpoints Utilizados

```
GET    /api/charges/stats       # Estatísticas
GET    /api/charges/list        # Lista de cobranças
GET    /api/charges/{id}        # Detalhes da cobrança
POST   /api/charges/pix         # Criar cobrança PIX
POST   /api/open-finance/validate-capacity
```

## 📝 Variáveis de Ambiente

```bash
# Base URL do Kong
NUXT_PUBLIC_API_BASE_URL=http://localhost:8002

# Keycloak
NUXT_PUBLIC_KEYCLOAK_URL=http://localhost:8081
NUXT_PUBLIC_KEYCLOAK_REALM=fastpix
NUXT_PUBLIC_KEYCLOAK_CLIENT_ID=fastpix-admin
```

## 🐛 Troubleshooting

### Erro de CORS
Certifique-se que o Kong está configurado para aceitar `http://localhost:3000`.

### Token expirado
A sessão é renovada automaticamente. Se falhar, faça logout e login novamente.

### Erro 401 Unauthorized
Verifique se:
- O token do Keycloak foi emitido
- O Keycloak está acessível
- O Kong está roteando para a API

## 📄 Licença

Este projeto é parte do sistema FastPix BFF.
