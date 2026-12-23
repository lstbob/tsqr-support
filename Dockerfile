# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY nuget.config .

COPY TSQR.Support.slnx .
COPY src/TSQR.Support.Domain/ ./src/TSQR.Support.Domain/
COPY src/TSQR.Support.Application/ ./src/TSQR.Support.Application/
COPY src/TSQR.Support.Infrastructure/ ./src/TSQR.Support.Infrastructure/
COPY src/TSQR.Support.WebApi/ ./src/TSQR.Support.WebApi/

RUN --mount=type=secret,id=nuget_token \
    GITHUB_PACKAGES_TOKEN="$(cat /run/secrets/nuget_token)" \
    dotnet restore ./src/TSQR.Support.WebApi/TSQR.Support.WebApi.csproj
RUN dotnet publish ./src/TSQR.Support.WebApi/TSQR.Support.WebApi.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
RUN apt-get update && apt-get install -y curl --no-install-recommends && rm -rf /var/lib/apt/lists/*
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
ENV ASPNETCORE_ENVIRONMENT=Production

COPY --from=build /app/publish .

RUN mkdir -p /var/lib/tsqr-support/attachments && chown "$APP_UID" /var/lib/tsqr-support/attachments
ENV AttachmentStorage__RootPath=/var/lib/tsqr-support/attachments
VOLUME ["/var/lib/tsqr-support/attachments"]

USER $APP_UID

ENTRYPOINT ["dotnet", "TSQR.Support.WebApi.dll"]
