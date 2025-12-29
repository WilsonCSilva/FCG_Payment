# Tech Challenge - Fase 3 - FIAP Cloud Games (FCG)

---

# Payment Service

A imagem Docker foi armazenada no repositório Azure, com banco de dados SQL 2022 e monitoramento integrado com New Relic.

Para comunicação entre os serviços, foi implementada API Gateway.

Foi implementada busca utilizando Elasticsearch para os endpoints:

```
GET /api/pagamentos/elastic/quantidadePedidos/{usuarioId}

GET /api/pagamentos/elastic/mediaPedidosValor/{usuarioId}
```

---
# Elasticsearch no repositório da Azure
![Payment Service](./Elasticsearch.png)

---
# Arquitetura do projeto

[Link do diagrama no Miro][meu-link]

[meu-link]: https://miro.com/app/board/uXjVJ-wFans=/?share_link_id=378414990451

---
# Video de apresentação

[Video de apresentação][meu-link2]

[meu-link2]: https://drive.google.com/file/d/14EqIMJST4bRlVy8WaSLgxsd1abimTlAb/view?usp=sharing 

---
# Payment Service
![Payment Service](./SwaggerPaymentService.png)

---
# Pipeline Multistage
```
trigger:
  branches:
    include:
      - '*'

variables:
  buildConfiguration: 'Release'
  buildPlatform: 'Any CPU'
  solution: 'FCG_Payment.slnx'
  project: 'FCG_Payment/FCG_Payment.csproj'
  dockerRegistryServiceConnection: '4c503e53-f264-4952-85de-85891bf99082'
  imageRepository: 'fcgpayment'
  containerRegistry: 'fiapfcgacr.azurecr.io'
  dockerfilePath: '$(Build.SourcesDirectory)/FCG_Payment/Dockerfile'
  tag: '$(Build.BuildId)'
  vmImageName: 'ubuntu-latest'

stages:
# ===============================
# STAGE 1 CI - BUILD
# ===============================
- stage: Build
  displayName: 'Build and Test .NET 9 App'
  jobs:
  - job: Build
    pool:
      vmImage: $(vmImageName)
    steps:
    - task: UseDotNet@2
      displayName: 'Instalar .NET 9 SDK'
      inputs:
        packageType: 'sdk'
        version: '9.0.x'
        installationPath: $(Agent.ToolsDirectory)/dotnet

    - task: NuGetToolInstaller@1
      displayName: 'Instalar NuGet'
  
    - task: DotNetCoreCLI@2
      displayName: 'Restaurar pacotes .NET'
      inputs:
        command: 'restore'
        projects: '**/*.slnx'

    - task: DotNetCoreCLI@2
      displayName: 'Compilar projeto'
      inputs:
        command: 'build'
        projects: '$(project)'
        arguments: '--configuration $(buildConfiguration)'

    - task: DotNetCoreCLI@2
      displayName: 'Publicar artefato'
      inputs:
        command: 'publish'
        publishWebProjects: false
        projects: '$(project)'
        arguments: '--configuration $(buildConfiguration) --output $(Build.ArtifactStagingDirectory)/publish'
        zipAfterPublish: true

    - publish: '$(Build.ArtifactStagingDirectory)/publish'
      displayName: 'Publicar artefato para próxima stage'
      artifact: drop

# ===============================
# STAGE 2 CD - DOCKER BUILD & PUSH
# ===============================
- stage: Docker
  displayName: 'Build e Push Docker Image'
  dependsOn: Build
  condition: succeeded()
  jobs:
  - job: Docker
    pool:
      vmImage: $(vmImageName)
    steps:
    - download: current
      artifact: drop

    - task: Docker@2
      displayName: 'Build e Push para o Azure Container Registry'
      inputs:
        command: buildAndPush
        repository: $(imageRepository)
        dockerfile: $(dockerfilePath)
        containerRegistry: $(dockerRegistryServiceConnection)
        tags: |
          latest
          $(tag)
```

---
# Pipeline executada
![Pipeline executada](./pipeline_payment.png)

---
# Azure ACR/ACI
![Azure ACR/ACI](./conteiner.png)

---
# Azure SQL Server
![Azure SQL Server](./AzureSQLCloud.png)

---
# Dockerfile

##Imagem Docker melhorada
Instalamos apenas as dependências mínimas para o New Relic (apt-get install -y --no-install-recommends). A versão slim do sdk e aspnet não está disponível na versão 9. 

## Estrutura de estágios (Multi-stage Build)
O Dockerfile utiliza uma abordagem de build em múltiplos estágios. O primeiro estágio, chamado build, é responsável por compilar e publicar a aplicação. O segundo estágio, chamado final, é usado para rodar a aplicação em ambiente de produção com apenas os arquivos essenciais.

## Imagem base do build
No estágio build, é utilizada a imagem mcr.microsoft.com/dotnet/sdk:9.0, que contém o SDK do .NET 9. Essa imagem oferece todas as ferramentas necessárias para compilar e publicar a aplicação.

## Restauração e publicação da aplicação
Primeiramente, o arquivo .csproj é copiado e as dependências são restauradas automaticamente. Em seguida, todo o código-fonte é copiado e a aplicação é publicada no modo Release, com os artefatos finais sendo salvos em /app/publish.

## Imagem base de runtime
O estágio final utiliza a imagem mcr.microsoft.com/dotnet/aspnet:9.0, que contém apenas os componentes necessários para executar aplicações ASP.NET em produção, sem o SDK completo.

## Instalação do New Relic Agent
Durante o estágio final, o Dockerfile instala o agente do New Relic para monitoramento da aplicação. Isso envolve a adição do repositório da New Relic, a instalação do agente via apt, e a configuração das variáveis.

## Configuração de ambiente para o New Relic
São definidas diversas variáveis de ambiente que ativam o profiler do .NET, apontam para a biblioteca do New Relic, e fornecem a chave de licença e o nome da aplicação para o monitoramento.

## Transferência dos artefatos compilados
Os arquivos publicados no estágio de build são copiados para o diretório de trabalho /app no contêiner final, permitindo que a aplicação possa ser executada sem as ferramentas de desenvolvimento.

## Exposição na porta 80
A aplicação expõe a porta 80, que é a padrão para aplicações web, permitindo que o tráfego HTTP externo seja direcionado ao contêiner.

## Definição do ponto de entrada
A instrução ENTRYPOINT define que, ao iniciar o contêiner, será executado o comando dotnet FCG_Payment.dll, iniciando assim a aplicação .NET.

```
dockerfile
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /app

COPY ["FCG_Payment.csproj", "./"]
RUN dotnet restore "FCG_Payment.csproj"

COPY . ./
RUN dotnet publish "FCG_Payment.csproj" -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

RUN apt-get update && \
    apt-get install -y --no-install-recommends \
        wget \
        ca-certificates \
        gnupg \
    && echo 'deb http://apt.newrelic.com/debian/ newrelic non-free' \
        | tee /etc/apt/sources.list.d/newrelic.list \
    && wget https://download.newrelic.com/548C16BF.gpg \
    && apt-key add 548C16BF.gpg \
    && apt-get update \
    && apt-get install -y --no-install-recommends newrelic-dotnet-agent \
    && rm -rf /var/lib/apt/lists/*

ENV CORECLR_ENABLE_PROFILING=1 \
CORECLR_PROFILER={36032161-FFC0-4B61-B559-F6C5D41BAE5A} \
CORECLR_NEWRELIC_HOME=/usr/local/newrelic-dotnet-agent \
CORECLR_PROFILER_PATH=/usr/local/newrelic-dotnet-agent/libNewRelicProfiler.so \
NEW_RELIC_LICENSE_KEY=acc9c2c99d1fa184923b990ed2b609c2FFFFNRAL \
NEW_RELIC_APP_NAME="dotnet-newrelic"

COPY --from=build /app/publish . 

EXPOSE 80

ENTRYPOINT ["dotnet", "FCG_Payment.dll"] 
```