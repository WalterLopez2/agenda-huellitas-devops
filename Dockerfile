FROM mcr.microsoft.com/dotnet/sdk:10.0 AS compilacion
WORKDIR /src

COPY src/TelcoNet.Sms/TelcoNet.Sms.csproj src/TelcoNet.Sms/
COPY src/Huellitas.Web.Nucleo/Huellitas.Web.Nucleo.csproj src/Huellitas.Web.Nucleo/
COPY src/Huellitas.Web.Api/Huellitas.Web.Api.csproj src/Huellitas.Web.Api/
COPY src/Huellitas.Web.Worker/Huellitas.Web.Worker.csproj src/Huellitas.Web.Worker/
RUN dotnet restore src/Huellitas.Web.Api && dotnet restore src/Huellitas.Web.Worker

COPY src/ src/
RUN dotnet publish src/Huellitas.Web.Api -c Release --no-restore -o /publicado/api \
 && dotnet publish src/Huellitas.Web.Worker -c Release --no-restore -o /publicado/worker

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

ARG VERSION=local
ENV VERSION=$VERSION \
    MODO=todo \
    ConnectionStrings__Huellitas="Data Source=/datos/huellitas.db"

RUN mkdir /datos && chown "$APP_UID" /datos
COPY --from=compilacion /publicado .
COPY iniciar.sh .

USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["sh", "/app/iniciar.sh"]
