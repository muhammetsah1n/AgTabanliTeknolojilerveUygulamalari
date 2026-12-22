# Dijital Ajanda — yayın imajı (Render). Kodlar klasöründen derlenir:
#   docker build -t dijital-ajanda Kodlar
# Gerekli ortam değişkenleri: DATABASE_URL (ya da ConnectionStrings__DefaultConnection), Admin__Email, Admin__Sifre,
# Smtp__Host, Smtp__Kullanici, Smtp__Sifre. Render PORT değişkenini kendisi verir.

# 1) Derleme: paketler önce geri yüklenir (proje dosyası değişmedikçe bu katman önbellekten gelir)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS derleme
WORKDIR /kaynak
COPY src/DijitalAjanda.Web/DijitalAjanda.Web.csproj src/DijitalAjanda.Web/
RUN dotnet restore src/DijitalAjanda.Web/DijitalAjanda.Web.csproj
COPY src/ src/
RUN dotnet publish src/DijitalAjanda.Web/DijitalAjanda.Web.csproj -c Release -o /yayin --no-restore

# 2) Çalıştırma: yalnızca ASP.NET Core çalışma ortamı (SDK yok, imaj küçük)
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=derleme /yayin .
# Sticker yükleme klasörü; uygulama root olmayan "app" kullanıcısıyla çalışır, klasöre yazabilmeli
RUN mkdir -p /app/wwwroot/uploads && chown -R $APP_UID /app/wwwroot/uploads
USER $APP_UID
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "DijitalAjanda.Web.dll"]
