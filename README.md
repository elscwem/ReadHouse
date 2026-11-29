# ReadHouse
Webová aplikace pro čtení knih v angličtině a učení nové slovní zásoby.

## Přihlášení přes Google

1. V Google Cloud Console vytvoř OAuth 2.0 Client ID typu **Web application** a přidej autorizovaný redirect URI `https://localhost:<port>/signin-google` (port zjistíš v `Properties/launchSettings.json`).
2. Nastav přihlašovací údaje pomocí uživatelských tajemství z adresáře projektu:

   ```powershell
   dotnet user-secrets init
   dotnet user-secrets set "Authentication:Google:ClientId" "TVE_GOOGLE_CLIENT_ID"
   dotnet user-secrets set "Authentication:Google:ClientSecret" "TVE_GOOGLE_CLIENT_SECRET"
   ```

   Alternativně lze použít proměnné prostředí `Authentication__Google__ClientId` a `Authentication__Google__ClientSecret`.
3. Spusť aplikaci přes HTTPS a otevři `/Login`.

Tajné údaje OAuth neukládej do verzovaného `appsettings.json`.
