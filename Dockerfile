# ---------- 1) Derleme aşaması: SDK'lı büyük imaj ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Önce sadece .csproj dosyalarını kopyalayıp restore et.
# Kod değişse bile paketler değişmediyse Docker bu adımı önbellekten kullanır → çok daha hızlı build
COPY FinanceTracker/FinanceTracker.csproj FinanceTracker/
COPY FinanceTracker.Application/FinanceTracker.Application.csproj FinanceTracker.Application/
COPY FinanceTracker.Domain/FinanceTracker.Domain.csproj FinanceTracker.Domain/
COPY FinanceTracker.Infrastructure/FinanceTracker.Infrastructure.csproj FinanceTracker.Infrastructure/
RUN dotnet restore FinanceTracker/FinanceTracker.csproj

# Sonra tüm kodu kopyala ve yayınla
COPY . .
RUN dotnet publish FinanceTracker/FinanceTracker.csproj -c Release -o /app/publish --no-restore

# ---------- 2) Çalışma aşaması: sadece runtime içeren küçük imaj ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .

# Güvenlik: uygulama root olarak değil, yetkisiz bir kullanıcıyla çalışsın
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "FinanceTracker.dll"]