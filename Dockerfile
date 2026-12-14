# syntax=docker/dockerfile:1

FROM node:22-alpine AS client
WORKDIR /build
COPY client/package.json client/package-lock.json ./
RUN npm ci
COPY client/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS server
WORKDIR /src
COPY Chess/Chess.csproj Chess/
RUN dotnet restore Chess/Chess.csproj
COPY Chess/ Chess/
RUN dotnet publish Chess/Chess.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=server /app/publish .
COPY --from=client /build/dist ./wwwroot
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Chess.dll"]
