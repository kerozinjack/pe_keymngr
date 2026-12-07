FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
ENV TZ=Europe/Budapest
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["PeKeyMngr/PeKeyMngr.csproj", "./"]
RUN dotnet restore "PeKeyMngr.csproj"
COPY . .
WORKDIR "/src/"
RUN dotnet build "./PeKeyMngr/PeKeyMngr.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./PeKeyMngr/PeKeyMngr.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
USER root
RUN mkdir /app/Data
RUN chown -R $APP_UID:$APP_UID /app/Data
RUN mkdir /app/Reports
RUN chown -R $APP_UID:$APP_UID /app/Reports
RUN apt update
ENV DEBIAN_FRONTEND=noninteractive
RUN apt install -y curl tzdata xz-utils ca-certificates fonts-dejavu-core fonts-inter \
    && curl -fsSL https://github.com/typst/typst/releases/download/v0.15.1/typst-x86_64-unknown-linux-musl.tar.xz \
       | tar -xJ --strip-components=1 -C /usr/local/bin typst-x86_64-unknown-linux-musl/typst
USER $APP_UID

ENTRYPOINT ["dotnet", "PeKeyMngr.dll"]
