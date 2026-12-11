# marhala 1: el SDK kamil, ashan nbni el API la Linux
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src
COPY ["./", "."]
ARG TARGETARCH
RUN DOTNET_ARCH=$([ "$TARGETARCH" = "amd64" ] && echo "x64" || echo "$TARGETARCH") && \
    dotnet publish "Api/Api.csproj" \
    -c Release \
    -o /app/publish \
    --runtime linux-musl-${DOTNET_ARCH} \
    --self-contained true \
    /p:PublishSingleFile=true

# marhala 2: image saghira fiha el API el mabni bas, bidun el SDK
FROM mcr.microsoft.com/dotnet/runtime-deps:10.0-alpine
WORKDIR /app
COPY --from=build /app/publish .
# el saa fi Fly UTC, w el sharika fi Denmark: kida el yom sah hatta baad nus el leil
RUN apk add --no-cache tzdata
ENV TZ=Europe/Copenhagen
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
# mish ka root: lau hadd dakhal el container ma yaqdar yaamil kol haja
USER app
EXPOSE 8080

ENTRYPOINT ["./Api"]
