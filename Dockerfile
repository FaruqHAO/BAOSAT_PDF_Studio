FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Application/Application.csproj src/Application/
COPY src/Client/BAOSAT_PDF_Studio.csproj src/Client/
COPY src/Infrastructure/Infrastructure.csproj src/Infrastructure/
COPY src/Web/BaosatPdf.csproj src/Web/
RUN dotnet restore src/Web/BaosatPdf.csproj
COPY . .
RUN dotnet publish src/Web/BaosatPdf.csproj -c Release --no-restore -o /output

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /output .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "BaosatPdf.dll"]
