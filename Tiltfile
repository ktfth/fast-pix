# FastPix BFF - Tilt Configuration
# Usage: tilt up (from project root)

# Load environment variables from .env
load('ext://dotenv', 'dotenv')
dotenv('infra/dev/.env')

# Load existing docker-compose infrastructure (zero changes to compose files)
docker_compose([
  'infra/dev/docker-compose.yml',
  'infra/dev/docker-compose.override.yml'
])

# --- Infrastructure ---

dc_resource('db',
  labels=['infra']
)

dc_resource('keycloak',
  labels=['infra'],
  links=[link('http://localhost:8081', 'Keycloak')]
)

dc_resource('kong',
  labels=['infra'],
  links=[
    link('http://localhost:8002', 'Kong Proxy'),
    link('http://localhost:8003', 'Kong Admin')
  ]
)

# --- Observability ---

dc_resource('jaeger',
  labels=['observability'],
  links=[link('http://localhost:16686', 'Jaeger UI')]
)

dc_resource('prometheus',
  labels=['observability'],
  links=[link('http://localhost:9090', 'Prometheus')]
)

dc_resource('grafana',
  labels=['observability'],
  resource_deps=['prometheus', 'jaeger'],
  links=[link('http://localhost:3001', 'Grafana')]
)

# --- Backend ---

dc_resource('api',
  labels=['backend'],
  resource_deps=['db', 'jaeger', 'keycloak'],
  links=[
    link('http://localhost:7000/docs', 'Swagger'),
  ]
)

# --- Frontend ---

dc_resource('web',
  labels=['frontend'],
  resource_deps=['api', 'kong', 'keycloak'],
  links=[
    link('http://localhost:3000', 'Nuxt App'),
  ]
)

# --- Documentation ---

dc_resource('docs',
  labels=['docs'],
  links=[
    link('http://localhost:8000', 'MkDocs'),
  ]
)

# --- Tests (manual trigger only) ---
# newman and specs use profiles: ["tests"] in docker-compose,
# so they are not visible to dc_resource. Run them via local_resource instead.

local_resource('newman',
  labels=['tests'],
  cmd='docker compose -p fastpix-bff-dev -f infra/dev/docker-compose.yml -f infra/dev/docker-compose.override.yml --profile tests run --no-deps --rm newman',
  auto_init=False,
  trigger_mode=TRIGGER_MODE_MANUAL,
  resource_deps=['api']
)

local_resource('specs',
  labels=['tests'],
  cmd='docker compose -p fastpix-bff-dev -f infra/dev/docker-compose.yml -f infra/dev/docker-compose.override.yml --profile tests run --no-deps --rm specs',
  auto_init=False,
  trigger_mode=TRIGGER_MODE_MANUAL,
  resource_deps=['db']
)

local_resource('load-test',
  labels=['tests'],
  cmd='powershell -File scripts/run-load-test.ps1',
  auto_init=False,
  trigger_mode=TRIGGER_MODE_MANUAL
)
