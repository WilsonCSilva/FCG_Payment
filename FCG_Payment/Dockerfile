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

ENV ASPNETCORE_URLS=http://+:80

COPY --from=build /app/publish . 

EXPOSE 80

ENTRYPOINT ["dotnet", "FCG_Payment.dll"] 
