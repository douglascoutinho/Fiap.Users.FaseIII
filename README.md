# Fiap.Users

API de **usuários** da plataforma Fiap Cloud Games. Ela cuida do cadastro, da autenticação (tokens **JWT**) e do histórico de eventos dos usuários, e avisa os outros serviços por mensageria.

| O que faz | Como |
|---|---|
| Cadastro e login de usuários | **SQLite** (EF Core). O banco já vem no repositório, com um administrador de exemplo |
| Autenticação e autorização | Token **JWT** (HS256, validade de 30 minutos) com perfis `Administrador` e `Usuario` |
| Histórico de eventos (cadastro, alteração, login com sucesso e com falha) | **MongoDB** (NoSQL), com o driver oficial `MongoDB.Driver` |
| Aviso aos demais serviços | **Azure Storage Queue** (`user-created-event`), consumida por uma **Azure Function** (repositório `fiap-notifications-function`) |

## Sumário

1. [Arquitetura](#arquitetura)
2. [Estrutura do projeto](#estrutura-do-projeto)
3. [Pré-requisitos](#pré-requisitos)
4. [Início rápido (Docker Compose)](#início-rápido-docker-compose)
5. [Executando sem container (dotnet run)](#executando-sem-container-dotnet-run)
6. [Usando a API](#usando-a-api)
7. [Configuração](#configuração)
8. [Eventos no MongoDB](#eventos-no-mongodb)
9. [Fila do Azure e Azure Function](#fila-do-azure-e-azure-function)
10. [Docker: build e publicação da imagem](#docker-build-e-publicação-da-imagem)
11. [Executando no Kubernetes](#executando-no-kubernetes)
12. [API Gateway (Kong), opcional](#api-gateway-kong-opcional)
13. [Problemas comuns](#problemas-comuns)
14. [Pontos de atenção](#pontos-de-atenção)

## Arquitetura

```
                      ┌────────────────────────────┐
  Cliente / Swagger ─▶│        Fiap.Users.Api      │
                      │  (ASP.NET Core 8, JWT)     │
                      └──┬──────────┬───────────┬──┘
                         │          │           │
                         ▼          ▼           ▼
                     SQLite      MongoDB     Azure Storage Queue
                   (usuários)  (eventos)     fila user-created-event
                                                  │
                                                  ▼
                                       Azure Function (notificações)
```

- Se o **MongoDB** ou a **fila** estiverem fora do ar, o cadastro e o login continuam funcionando. A falha é apenas registrada no log (envio "melhor esforço").
- A gravação do evento no MongoDB não deixa a requisição mais lenta.

## Estrutura do projeto

```
.
├── README.md
├── k8s/                          # Manifestos Kubernetes (aplicar em ordem numérica)
│   ├── 01-secret-user-database.yaml
│   ├── 02-configmap-users.yaml
│   ├── 03-secret-users-key.yaml
│   ├── 04-deployment-users.yaml
│   ├── 05-svc-users-api.yaml
│   └── 06-mongodb.yaml
└── src/
    ├── docker-compose.yml        # Ambiente local: Azurite + MongoDB + API
    ├── Fiap.Users.sln
    ├── Fiap.Users.Api/           # Controllers, Swagger, JWT, Dockerfile
    ├── Fiap.Users.Domain/        # Entidades, regras e serviços de domínio
    └── Fiap.Users.Infra/         # EF Core (SQLite), MongoDB e users_data_base.db
```

## Pré-requisitos

| Para | Você precisa de |
|---|---|
| Qualquer caminho | [Git](https://git-scm.com/downloads) |
| Docker Compose (recomendado) | [Docker Desktop](https://www.docker.com/products/docker-desktop/) |
| Rodar sem container | [.NET SDK 8.0](https://dotnet.microsoft.com/download) e Docker (apenas para o MongoDB e o Azurite) |
| Kubernetes | [kubectl](https://kubernetes.io/docs/tasks/tools/) e um cluster local (Docker Desktop com Kubernetes ligado, kind ou minikube) |
| Fila no Azure real (opcional) | Uma conta de armazenamento do Azure. Sem ela, o projeto usa o emulador local (Azurite) |

## Início rápido (Docker Compose)

Sobe a API, o MongoDB e o emulador da fila (Azurite) com poucos comandos.

**1. Clone o repositório**

```bash
git clone https://github.com/douglascoutinho/Fiap.Users.FaseIII.git
cd <nome-do-repositorio>/src
```

**2. Suba o ambiente**

```bash
docker compose up --build -d
```

A primeira vez demora, porque baixa as imagens e compila a API.

**3. Confira se está tudo no ar**

```bash
docker compose ps
docker compose logs -f api-users
```

Os três serviços (`azurite`, `mongo`, `container-api-users`) devem estar `running`.

**4. Abra o Swagger**

http://localhost:8081/swagger/index.html

**5. Faça o primeiro login**

Veja [Usando a API](#usando-a-api). O usuário administrador de exemplo já existe no banco.

| Serviço | Endereço |
|---|---|
| Swagger da API | http://localhost:8081/swagger/index.html |
| MongoDB | `mongodb://localhost:27017` |
| Azurite (fila) | `http://localhost:10001/devstoreaccount1` (connection string `UseDevelopmentStorage=true`) |

**Comandos úteis**

```bash
docker compose down        # para os containers (mantém os dados do Mongo e do Azurite)
docker compose down -v     # para e apaga os volumes (Mongo e Azurite)
docker compose up --build -d api-users   # recompila só a API depois de alterar o código
```

**Usando uma conta real do Azure em vez do emulador**

Defina a variável antes de subir (nunca coloque a string real em arquivo versionado):

```bash
# Linux / macOS
export AZURE_STORAGE_CONNECTION_STRING="<connection-string-da-conta>"
# Windows (PowerShell)
$env:AZURE_STORAGE_CONNECTION_STRING = "<connection-string-da-conta>"

docker compose up --build -d
```

**Trocando a chave do JWT**

O compose usa uma chave de demonstração. Para usar a sua, defina `JWT_KEY` (mínimo de 16 caracteres) antes de subir:

```bash
export JWT_KEY="uma-chave-longa-e-aleatoria"      # PowerShell: $env:JWT_KEY = "..."
```

## Executando sem container (dotnet run)

Útil para depurar. A API roda na sua máquina e só o MongoDB e o Azurite usam Docker.

**1. Suba as dependências**

```bash
cd src
docker compose up -d mongo azurite
```

**2. Defina a chave do JWT**

No ambiente `Development` o `appsettings` vem com `Jwt:Key` vazio e a **API não consegue gerar token sem uma chave**. Guarde a sua nos *user secrets* (fora do repositório):

```bash
cd Fiap.Users.Api
dotnet user-secrets set "Jwt:Key" "uma-chave-longa-e-aleatoria"
```

A chave precisa ter **no mínimo 16 caracteres**.

**3. Rode a API**

Execute **a partir da pasta `Fiap.Users.Api`**: é dela que a API acha o banco `../Fiap.Users.Infra/users_data_base.db`.

```bash
dotnet run --launch-profile http
```

Swagger: http://localhost:5225/swagger. No Visual Studio, abra `Fiap.Users.sln`, defina `Fiap.Users.Api` como projeto de inicialização e pressione F5.

> Sem o MongoDB ou o Azurite no ar a API continua funcionando, mas aparecem erros de gravação no log.

## Usando a API

### 1. Fazer login e obter o token

O banco já traz um administrador de exemplo:

| Campo | Valor |
|---|---|
| Login (e-mail) | `douglas.loc@hotmail.com` |
| Senha | `Admin@123` |
| Perfil | `Administrador` |

Pelo Swagger, abra `POST /api/Auth` e envie:

```json
{
  "login": "douglas.loc@hotmail.com",
  "senha": "Admin@123"
}
```

A resposta traz o token (válido por 30 minutos):

```json
{ "token": "eyJhbGciOiJIUzI1NiIs..." }
```

Pelo terminal (no PowerShell use `curl.exe` em vez de `curl`):

```bash
curl -X POST http://localhost:8081/api/Auth \
  -H "Content-Type: application/json" \
  -d '{"login":"douglas.loc@hotmail.com","senha":"Admin@123"}'
```

### 2. Usar o token

No Swagger, clique em **Authorize** e cole o token **com a palavra `Bearer` na frente**:

```
Bearer eyJhbGciOiJIUzI1NiIs...
```

Pelo terminal, envie o cabeçalho `Authorization: Bearer <token>`.

### 3. Endpoints

| Método e rota | Acesso | Descrição |
|---|---|---|
| `POST /api/Auth` | Público | Login. Devolve o token JWT |
| `GET /api/Usuario` | Administrador | Lista usuários. Filtros: `ativado`, `offSet`, `limit` |
| `GET /api/Usuario/{id}` | Administrador | Busca um usuário |
| `POST /api/Usuario` | Administrador | Cadastra um usuário e publica `user-created-event` na fila |
| `PUT /api/Usuario/{id}` | Administrador | Altera nome, e-mail, senha e situação (`ativo`) |
| `GET /api/Evento` | Administrador | Consulta os eventos gravados no MongoDB |
| `GET /api/Ambiente/Variavel-Secret-V2` | Público | Diagnóstico das variáveis de ambiente (veja [Pontos de atenção](#pontos-de-atenção)) |

**Cadastrar um usuário** (`POST /api/Usuario`)

```json
{
  "nome": "Maria Silva",
  "email": "maria@exemplo.com",
  "senha": "Senha@123",
  "perfil": "Usuario"
}
```

Regras de validação:
- E-mail precisa ter `@` e `.`.
- Senha com **no mínimo 8 caracteres**, contendo letras, números e um caractere especial.
- `perfil`: `Administrador` ou `Usuario`.

Erros de validação voltam como `400` no formato `{"StatusCode":400,"Errors":["..."]}`. Token ausente ou inválido volta como `401`, e perfil sem permissão como `403`.

## Configuração

Em variáveis de ambiente, o `:` do `appsettings` vira `__` (por exemplo, `MongoDb:ConnectionString` vira `MongoDb__ConnectionString`).

| Variável | Descrição | Padrão |
|---|---|---|
| `ASPNETCORE_URLS` | Endereço de escuta da API | `http://+:8081` (container) |
| `ASPNETCORE_ENVIRONMENT` | Ambiente da aplicação | `Development` |
| `Jwt__Key` | Chave de assinatura dos tokens (mínimo de 16 caracteres) | **sem padrão**: defina sempre |
| `Jwt__Issuer` | Emissor do token | `Fiap.Cloud.Games` |
| `SQLITE_URL` | String de conexão do SQLite. Vazia, a API usa o `.db` da pasta `Fiap.Users.Infra` | `Data Source=/app/database/users_data_base.db` (container) |
| `ConnectionStrings__DefaultConnection` | String de conexão do SQLite (alternativa) | definida no `appsettings` e no Dockerfile |
| `AzureStorage__ConnectionString` | Connection string da conta de armazenamento das filas. Vazia, usa o Azurite (`UseDevelopmentStorage=true`) | vazia |
| `MongoDb__ConnectionString` | String de conexão do MongoDB | `mongodb://localhost:27017` |
| `MongoDb__Database` | Nome do banco no MongoDB | `fiap_users` |
| `MongoDb__EventosCollection` | Nome da coleção de eventos | `eventos_usuario` |

## Eventos no MongoDB

Cada ação importante gera um documento na coleção `eventos_usuario` (banco `fiap_users`):

| Tipo | Quando é gravado |
|---|---|
| `UsuarioCriado` | Após cadastrar um usuário |
| `UsuarioAlterado` | Após alterar um usuário |
| `LoginSucesso` | Login com credenciais corretas |
| `LoginFalha` | Login com usuário ou senha inválidos |

A coleção tem índices por data, por usuário e por tipo. O campo `Detalhes` tem formato livre. **A senha nunca é gravada.**

**Consultando pela API** (perfil `Administrador`)

```
GET /api/Evento?tipo=LoginFalha&idUsuario=1&email=maria@exemplo.com&de=2026-12-01&ate=2026-12-31&offSet=0&limit=50
```

Todos os filtros são opcionais. O `limit` aceita de 1 a 200 e o resultado vem do mais recente para o mais antigo.

**Consultando pelo terminal**

```bash
# Docker Compose
docker exec mongo mongosh fiap_users --quiet --eval "db.eventos_usuario.find().sort({DataHora:-1}).limit(5).toArray()"

# Kubernetes
kubectl exec deploy/mongodb-deployment -- mongosh fiap_users --quiet --eval "db.eventos_usuario.find().sort({DataHora:-1}).limit(5).toArray()"
```

**Consultando pelo MongoDB Compass (interface gráfica)**

1. Instale o [MongoDB Compass](https://www.mongodb.com/products/tools/compass).
2. No Docker Compose, conecte em `mongodb://localhost:27017`.
3. No Kubernetes, abra o túnel e conecte no mesmo endereço (use outra porta local, como `27018:27017`, se a 27017 já estiver ocupada):

   ```bash
   kubectl port-forward svc/mongodb-svc 27017:27017
   ```

4. Abra o banco `fiap_users` e a coleção `eventos_usuario`.

## Fila do Azure e Azure Function

Ao cadastrar um usuário, a API publica uma mensagem JSON na fila **`user-created-event`**:

```json
{
  "Key": "b6f3c0e2-...",
  "Event": "UserCreatedEvent",
  "Data": { "Nome": "Maria Silva", "Email": "maria@exemplo.com" }
}
```

A fila é criada automaticamente na primeira mensagem. Quem consome é a Azure Function de notificações, do repositório `fiap-notifications-function`, que precisa apontar para a **mesma conta de armazenamento** da API.

- **Local:** sem configurar nada, a API usa o **Azurite** (emulador). Para ver as mensagens, use o [Azure Storage Explorer](https://azure.microsoft.com/products/storage/storage-explorer/) conectado em *Local storage emulator*.
- **Azure:** informe a connection string real em `AzureStorage__ConnectionString`. Ela está no portal em *Conta de armazenamento → Segurança + rede → Chaves de acesso → Cadeia de conexão*.

## Docker: build e publicação da imagem

O `Dockerfile` usa **multi-stage build** (SDK 8.0 para compilar e runtime ASP.NET 8.0 na imagem final) e roda com o usuário não-root `app`, na porta `8081`. O banco `users_data_base.db` é copiado para dentro da imagem, em `/app/database`.

O contexto de build é a **pasta `src`** (a que contém `Fiap.Users.Api`, `Fiap.Users.Domain` e `Fiap.Users.Infra`):

```bash
cd src
docker build -f Fiap.Users.Api/Dockerfile -t <seu-usuario-dockerhub>/src-api-users:v4 .
docker login
docker push <seu-usuario-dockerhub>/src-api-users:v4
```

> No Windows, use `Fiap.Users.Api\Dockerfile` (barra invertida) se o terminal reclamar do caminho.

Use uma **tag nova a cada publicação** (`v1`, `v2`...). Com a mesma tag, o Kubernetes pode continuar usando a imagem antiga.

## Executando no Kubernetes

### Passo 1: Secret com a conta do Azure Storage

O Deployment lê a connection string da fila de um Secret que **não está versionado** (a string contém a chave da conta). Crie-o antes de aplicar os manifestos, senão o pod fica em `CreateContainerConfigError`.

A forma mais segura é copiar a string para a área de transferência (portal do Azure → *Chaves de acesso* → *Cadeia de conexão* → copiar) e ler dela:

```powershell
# Windows (PowerShell)
$cs = (Get-Clipboard -Raw).Trim()
kubectl create secret generic azure-storage-credentials --from-literal=connection-string="$cs"
Remove-Variable cs
```

```bash
# Linux / macOS (cole a string quando o terminal pedir)
read -rs CS
kubectl create secret generic azure-storage-credentials --from-literal=connection-string="$CS"
unset CS
```

> O nome da chave precisa ser exatamente `connection-string`, porque é ele que o `04-deployment-users.yaml` usa. Sem uma conta do Azure, crie o Secret com um valor qualquer (por exemplo `UseDevelopmentStorage=true`): como o envio é "melhor esforço", a API funciona e só registra no log que não conseguiu enviar para a fila.

### Passo 2: Ajuste a imagem

Em `k8s/04-deployment-users.yaml`, troque a imagem pela que você publicou (ou mantenha a do repositório, se ela for pública):

```yaml
image: <seu-usuario-dockerhub>/src-api-users:v1
```

### Passo 3: Aplique os manifestos

```bash
kubectl apply -f k8s/
kubectl get pods,svc
```

Os arquivos são aplicados em ordem alfabética (por isso os números): primeiro os Secrets e o ConfigMap, depois a API, o Service e o MongoDB.

| Arquivo | Recurso | Descrição |
|---|---|---|
| `01-secret-user-database.yaml` | Secret `users-data-base-credentials` | Caminho do banco SQLite (`SQLITE_URL`) |
| `02-configmap-users.yaml` | ConfigMap `users-key-config` | `JWT_KEY` (não é usado pelo Deployment atual) |
| `03-secret-users-key.yaml` | Secret `users-key-credentials` | Chave do JWT (`Jwt__Key`) |
| `04-deployment-users.yaml` | Deployment `users-api-deployment` | API na porta 8081, com readiness probe TCP |
| `05-svc-users-api.yaml` | Service `users-api` | `ClusterIP`, porta **8091** para o container 8081 |
| `06-mongodb.yaml` | Deployment `mongodb-deployment` e Service `mongodb-svc` | MongoDB 7 dentro do cluster, porta 27017 |
| *(criado no passo 1)* | Secret `azure-storage-credentials` | Connection string do Azure Storage |

### Passo 4: Verifique

```bash
kubectl get pods                                  # users-api e mongodb em 1/1 Running
kubectl logs deploy/users-api-deployment --tail=30
kubectl exec deploy/users-api-deployment -- printenv MongoDb__ConnectionString   # mongodb://mongodb-svc:27017
```

### Passo 5: Acesse da sua máquina

O Service é `ClusterIP`, então só existe dentro do cluster. Abra um túnel e deixe o terminal aberto:

```bash
kubectl port-forward svc/users-api 8091:8091
```

Swagger: http://127.0.0.1:8091/swagger/index.html

### Atualizando a API depois de uma alteração

```bash
cd src
docker build -f Fiap.Users.Api/Dockerfile -t <seu-usuario-dockerhub>/src-api-users:v2 .
docker push <seu-usuario-dockerhub>/src-api-users:v2
kubectl set image deployment/users-api-deployment container-users-api=<seu-usuario-dockerhub>/src-api-users:v2
kubectl rollout status deployment/users-api-deployment
```

Atualize também a tag no `04-deployment-users.yaml`, para um `kubectl apply` futuro não voltar para a imagem antiga.

### Removendo tudo

```bash
kubectl delete -f k8s/
kubectl delete secret azure-storage-credentials
```

### Comunicação entre serviços no cluster

Dentro do cluster os serviços se encontram pelo **nome do Service**:

| Serviço | Endereço no cluster | Porta do container |
|---|---|---|
| users-api | `http://users-api:8091` | 8081 |
| mongodb-svc | `mongodb-svc:27017` | 27017 |
| catalog-api | `http://catalog-api:8092` | 8082 |
| notifications-api | `http://notifications-api:9093` | 8083 |
| payments-api | `http://payments-api:8094` | 8084 |

> Para simular o fluxo completo da plataforma é preciso subir também as APIs de catálogo, pagamentos e notificações (cada uma em seu repositório).

## API Gateway (Kong), opcional

Se a API for exposta por um Kong, use estes dados:

| Item | Valor |
|---|---|
| Upstream do Service | `http://users-api:8091` (dentro do cluster) ou `http://host.docker.internal:8091` (Kong no Docker e `port-forward` ativo) |
| Rota | `Paths: /users-api`, com `strip_path` ligado |
| Plugin JWT, algoritmo | `HS256` |
| Plugin JWT, `key_claim_name` | `iss` (o **nome** da claim) |
| Credencial do consumer, `Key` | `Fiap.Cloud.Games` (o **valor** do `iss`, igual a `Jwt:Issuer`) |
| Credencial do consumer, `Secret` | o mesmo valor de `Jwt:Key` da API |
| Plugin JWT, `claims_to_verify` | `exp` |

Os endpoints de login (`/api/Auth`) normalmente ficam em uma rota **sem** o plugin JWT, para o cliente conseguir obter o token.

## Problemas comuns

| Sintoma | Causa provável | O que fazer |
|---|---|---|
| `POST /api/Auth` devolve **500** | `Jwt__Key` não definida (a API não gera token com chave vazia) | Defina `Jwt__Key` (mínimo de 16 caracteres): `JWT_KEY` no compose, `user-secrets` local ou o Secret no Kubernetes |
| Login funciona, mas as outras rotas dão **401** | Token expirado (30 min), ou enviado sem a palavra `Bearer` | Gere outro token e use `Bearer <token>` |
| **403** em `/api/Usuario` ou `/api/Evento` | O usuário tem perfil `Usuario` | Use um token de `Administrador` |
| `GET /api/Evento` devolve **500** | A API não alcança o MongoDB (timeout de 3 s) | Confira o pod do Mongo e `MongoDb__ConnectionString`. O log mostra `localhost:27017` quando a variável não foi definida |
| Log com `Falha ao gravar o evento ... Connection refused` | MongoDB fora do ar, ou a API apontando para `localhost` dentro do container | Suba o Mongo e defina `MongoDb__ConnectionString` |
| Log com `Falha ao enviar mensagem para a fila` | Azurite ou conta do Azure inacessíveis | Suba o Azurite (`docker compose up -d azurite`) ou confira `AzureStorage__ConnectionString` |
| Pod em `CreateContainerConfigError` | O Secret `azure-storage-credentials` não existe, ou a chave não se chama `connection-string` | Recrie o Secret como no passo 1 do Kubernetes |
| Pod em `ImagePullBackOff` | A imagem ou a tag não existe no Docker Hub, ou o repositório é privado | Confira o `docker push` e o nome da imagem no Deployment |
| `docker build`: `users_data_base.db: not found` | Build rodado fora da pasta `src`, ou `.db` ausente | Rode da pasta `src` e confira `src/Fiap.Users.Infra/users_data_base.db` |
| `docker build`: `COPY Fiap.Users.Api/...: not found` | Contexto de build errado | O último argumento do comando (o `.`) deve ser a pasta `src` |
| `kubectl apply -f k8s/...: path does not exist` | Comando rodado na pasta errada | Rode na raiz do repositório, a pasta que contém `k8s` |
| `Unable to listen on port ...: bind` | Porta em uso (port-forward antigo) | Encerre o processo `kubectl` anterior ou use outra porta local |
| `Endpoints` do Service como `<none>` | O pod não está `Ready` | `kubectl describe pod` e confira o selector `app: svc-users-api` |
| Erro de acesso ao banco SQLite | Caminho do `.db` incorreto | Rode o `dotnet run` dentro de `Fiap.Users.Api` e confira `SQLITE_URL` |
| `dotnet run` não acha o `dotnet-user-secrets` | Comando fora da pasta do projeto | `cd src/Fiap.Users.Api` e repita |
| PowerShell bloqueia scripts ao abrir | Política de execução | `Set-ExecutionPolicy -Scope CurrentUser -ExecutionPolicy RemoteSigned` |

## Pontos de atenção

Este é um projeto acadêmico. Antes de usar algo parecido em produção, revise:

- **Segredos no repositório:** a chave de demonstração do JWT (`A506DE7F-...`) está nos manifestos do Kubernetes e no código. Em produção, gere uma chave própria e crie o Secret por `kubectl create secret`, sem versionar. O ConfigMap `users-key-config` não é usado pelo Deployment e pode ser removido.
- **Connection string do Azure:** nunca versione a string real (ela dá acesso à conta). O `docker-compose.yml` só traz a chave pública conhecida do Azurite, que serve apenas ao emulador.
- **Usuário administrador de exemplo:** `douglas.loc@hotmail.com` / `Admin@123` vem no banco e é só para demonstração. Troque a senha ou crie outro administrador.
- **Senhas em texto puro:** a senha é gravada e comparada sem *hash* no SQLite. Para produção, use `PasswordHasher` ou BCrypt.
- **Endpoint de diagnóstico:** `GET /api/Ambiente/Variavel-Secret-V2` é público e devolve o valor de `Jwt:Key`. Remova a chave da resposta, ou o endpoint inteiro, antes de expor a API.
- **Dados não persistem no cluster:** o SQLite vai dentro da imagem e o MongoDB usa `emptyDir`. Os dados se perdem quando o pod é recriado. Para persistir, use PersistentVolumeClaim.
- **Ambiente `Development` fixo:** o Dockerfile e o Deployment definem `ASPNETCORE_ENVIRONMENT=Development`, o que mantém o Swagger ligado. Em produção, use `Production`.
- **Imagem com tag fixa:** evite `:latest` com `imagePullPolicy: Always`, que dificulta o rollback.
- **MongoDB sem senha:** adequado para o laboratório, já que só é acessível dentro do cluster ou pelo túnel. Não exponha a porta 27017 na internet.

## Licença

Veja o arquivo [LICENSE](LICENSE).
