# FastPix Nuxt Admin

Aplicação administrativa para gerenciamento de cobranças PIX usando a API FastPix.

## 🚀 Tecnologias

- **Nuxt 3** - Framework Vue.js
- **TypeScript** - Tipagem estática
- **PrimeVue** - Biblioteca de componentes UI
- **Pinia** - Gerenciamento de estado
- **Tailwind CSS** - Estilização
- **Fetch ($fetch)** - Cliente HTTP

## 📋 Pré-requisitos

- Node.js 18+ 
- npm ou yarn
- API FastPix rodando em `http://localhost:5180`
- (Opcional) Docker para rodar a stack completa via `infra/`

## 🔧 Instalação

```bash
# Clonar o repositório (se aplicável)
git clone <url-do-repositorio>

# Entrar no diretório
cd fast-pix-nuxt

# Instalar dependências
npm install

# Copiar arquivo de ambiente
cp .env.example .env

# Editar .env se necessário
# NUXT_PUBLIC_API_BASE_URL=http://localhost:5180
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
- API: `http://localhost:${APP_PORT}`
- Web (Nuxt): `http://localhost:${WEB_PORT}`

Dentro do container, a UI fala com a API usando `http://api:8080`.

## 📁 Estrutura do Projeto

```
fast-pix-nuxt/
├── assets/           # CSS e recursos estáticos
│   └── css/
│       └── main.css
├── components/       # Componentes reutilizáveis
│   ├── charges/     # Componentes específicos de cobranças
│   └── ui/          # Componentes UI genéricos
├── composables/      # Lógica reutilizável
│   ├── useAuth.ts           # Autenticação
│   └── useFastPixApi.ts     # Cliente da API
├── layouts/          # Layouts da aplicação
│   └── default.vue          # Layout padrão com menu
├── middleware/       # Middleware de rota
│   └── auth.ts              # Proteção de rotas autenticadas
├── pages/            # Rotas automáticas
│   ├── index.vue            # Dashboard
│   ├── login.vue            # Login
│   ├── register.vue         # Registro de clientes API
│   └── charges/
│       ├── index.vue        # Lista de cobranças
│       ├── create.vue       # Criar cobrança
│       └── [id].vue         # Detalhes da cobrança
├── plugins/          # Plugins Nuxt
│   └── primevue.ts          # Configuração PrimeVue
├── stores/           # Pinia stores
│   └── auth.ts              # Store de autenticação
├── types/            # Definições TypeScript
│   └── api.ts               # Tipos da API
├── .env              # Variáveis de ambiente
├── .env.example      # Exemplo de variáveis
├── nuxt.config.ts    # Configuração do Nuxt
├── package.json      # Dependências
└── tsconfig.json     # Configuração TypeScript
```

## 🔐 Autenticação

A aplicação usa autenticação baseada em JWT:

1. Faça login com `clientId` e `clientSecret`
2. O token JWT é armazenado no `localStorage`
3. Todas as requisições à API incluem o token no header `Authorization: Bearer {token}`
4. O middleware `auth.ts` protege rotas que requerem autenticação

### Credenciais de Desenvolvimento

```
Client ID: dev-client
Client Secret: dev-client-secret
```

## 📄 Páginas

### Dashboard (`/`)
- Estatísticas do dia (total, pagas, pendentes)
- Cobranças recentes
- Acesso rápido para criar nova cobrança

### Login (`/login`)
- Autenticação com clientId e clientSecret
- Validação de credenciais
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
- Formulário para registro de novos clientes API
- **Nota**: Endpoint ainda não implementado na API

## 🔌 API Endpoints Utilizados

```
POST   /auth/token              # Login
GET    /api/charges/stats       # Estatísticas
GET    /api/charges/list        # Lista de cobranças
GET    /api/charges/{id}        # Detalhes da cobrança
POST   /api/charges/pix         # Criar cobrança PIX
```

## 🎨 Componentes PrimeVue

A aplicação utiliza os seguintes componentes:

- **Card** - Cards de conteúdo
- **Button** - Botões
- **InputText** - Campos de texto
- **Password** - Campos de senha
- **InputNumber** - Campos numéricos
- **Calendar** - Seletor de data
- **Textarea** - Áreas de texto
- **DataTable** - Tabelas de dados
- **Toast** - Notificações
- **Dialog** - Diálogos
- **Badge** - Badges de status
- **Breadcrumb** - Breadcrumb de navegação
- **Menubar** - Menu principal
- **ProgressSpinner** - Loading spinner

## 🛠️ Composables

### `useAuth()`

```typescript
const auth = useAuth()

// Login
await auth.login({ clientId, clientSecret })

// Logout
auth.logout()

// Verificar autenticação
auth.checkAuth()

// Estado
auth.isAuthenticated.value
auth.token.value
```

### `useFastPixApi()`

```typescript
const api = useFastPixApi()

// Criar cobrança
const charge = await api.createCharge(request)

// Listar cobranças
const list = await api.listCharges(page, pageSize)

// Obter cobrança
const charge = await api.getCharge(id)

// Obter estatísticas
const stats = await api.getStats()
```

## 🔄 Fluxo de Autenticação

```
1. Usuário acessa /login
2. Insere clientId e clientSecret
3. POST /auth/token → Recebe JWT
4. JWT salvo no localStorage
5. Pinia store atualizado
6. Redirecionado para /
7. Todas as chamadas API incluem JWT
8. Middleware protege rotas autenticadas
```

## 📝 Variáveis de Ambiente

```bash
# Base URL da API FastPix
NUXT_PUBLIC_API_BASE_URL=http://localhost:5180
```

Quando rodando no Docker Compose:
```
NUXT_PUBLIC_API_BASE_URL=http://api:8080
```

## 🚧 Funcionalidades Pendentes

- [ ] Endpoint de registro de clientes API
- [ ] Filtros avançados na listagem
- [ ] Exportação de relatórios
- [ ] Webhooks de notificação
- [ ] Dark mode
- [ ] Refresh automático de cobranças pendentes

## 📦 Build para Produção

```bash
# Gerar build otimizado
npm run build

# A saída estará em .output/

# Para servir:
node .output/server/index.mjs
```

## 🐛 Troubleshooting

### Erro de CORS
Certifique-se que a API está configurada para aceitar requisições de `http://localhost:3000`

### Token expirado
Faça logout e login novamente para renovar o token

### Erro 401 Unauthorized
Verifique se:
- O token está presente no localStorage
- O token não expirou
- As credenciais são válidas

## 📄 Licença

Este projeto é parte do sistema FastPix BFF.

## 👥 Suporte

Para suporte e dúvidas, consulte a documentação da API FastPix.
