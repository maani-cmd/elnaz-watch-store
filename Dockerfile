# Stage 1: Build & Publish
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Elnaz.slnx ./
COPY Elnaz.Web/Elnaz.Web.csproj Elnaz.Web/
COPY Elnaz.Tests/Elnaz.Tests.csproj Elnaz.Tests/
RUN dotnet restore Elnaz.Web/Elnaz.Web.csproj

COPY Elnaz.Web/ Elnaz.Web/
RUN dotnet publish Elnaz.Web/Elnaz.Web.csproj -c Release -o /app/publish /p:UseAppHost=false

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .
USER $APP_UID

ENTRYPOINT ["dotnet", "Elnaz.Web.dll"]
