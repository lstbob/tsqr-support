FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Build tsqr-common from source (avoids GitHub Packages auth)
COPY --from=common . ./tsqr-common
RUN rm -f ./tsqr-common/nuget.config && \
    dotnet pack ./tsqr-common/src/TSQR.Common/TSQR.Common.csproj -c Release -o /tmp/nupkg

COPY nuget.config .
RUN dotnet nuget remove source github-lstbob && \
    dotnet nuget add source /tmp/nupkg --name local-common
COPY TSQR.Support.slnx .
COPY src/TSQR.Support.Domain/ ./src/TSQR.Support.Domain/
COPY src/TSQR.Support.Application/ ./src/TSQR.Support.Application/
COPY src/TSQR.Support.Infrastructure/ ./src/TSQR.Support.Infrastructure/
COPY src/TSQR.Support.WebApi/ ./src/TSQR.Support.WebApi/

RUN dotnet restore ./src/TSQR.Support.WebApi/TSQR.Support.WebApi.csproj
RUN dotnet publish ./src/TSQR.Support.WebApi/TSQR.Support.WebApi.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
RUN apt-get update && apt-get install -y curl --no-install-recommends && rm -rf /var/lib/apt/lists/*
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
ENV ASPNETCORE_ENVIRONMENT=Production

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "TSQR.Support.WebApi.dll"]
