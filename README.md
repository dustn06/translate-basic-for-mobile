# translate-basic-for-mobile

A mobile translation app built with **.NET MAUI**, an **ASP.NET Core API**, Azure Translator, and native C/C++ utilities. The repository also includes a TypeScript-powered responsive web interface served by the API.

> Translation availability depends on the configured provider and its subscription. This project does not use Google Translate and does not promise parity with Google's language list. The web app loads the provider's current translation languages dynamically.

## Project structure

```text
src/
  TranslateBasic.Api/       ASP.NET Core API and hosted web client
    web/src/app.ts          TypeScript web application source
    wwwroot/                Static web client served by ASP.NET Core
  TranslateBasic.Mobile/    .NET MAUI app for Android/iOS/Mac Catalyst
native/
  C/                        Native C text utilities
  Cpp/                      C++ wrapper and smoke test
```

## Run the API and web app

Install the .NET 8 SDK. Create an Azure Translator resource and configure the following environment variables on the API host:

```bash
export AZURE_TRANSLATOR_KEY="<your-key>"
export AZURE_TRANSLATOR_REGION="<your-resource-region>"
export AZURE_TRANSLATOR_ENDPOINT="https://api.cognitive.microsofttranslator.com/translate"
dotnet run --project src/TranslateBasic.Api --urls http://0.0.0.0:5080
```

Open `http://localhost:5080` to use the web interface. `GET /languages` returns the translation languages offered by Azure Translator, and `POST /translate` performs translations. `auto` is supported for source-language detection. The Azure key remains on the server and is never sent to the browser or mobile client.

Optional: set `AZURE_TRANSLATOR_LANGUAGES_ENDPOINT` if your deployment uses a custom Azure-compatible languages endpoint. The endpoint must expose the Azure Translator `languages` response format.

## TypeScript web client

The checked-in static app runs without a Node.js server. TypeScript source is in `src/TranslateBasic.Api/web/src/app.ts`, and the browser-ready output is served from `src/TranslateBasic.Api/wwwroot/app.js`. To rebuild after editing the TypeScript source:

```bash
cd src/TranslateBasic.Api/web
npm install
npm run build
```

The responsive interface includes dynamic provider-supported language selection, source auto-detection, language swap, local recent-history storage, copy, speech synthesis, character limits, and keyboard translation (`Ctrl/⌘ + Enter`). History is stored in the browser's local storage.

## Run the mobile app

Open `src/TranslateBasic.Mobile/TranslateBasic.Mobile.csproj` in Visual Studio with the .NET MAUI workload installed. Select Android, iOS, or Mac Catalyst and run the app. Use `http://10.0.2.2:5080` for the Android emulator or the API host's LAN address on a physical device. Use HTTPS for production deployments.

## API example

`POST /translate`

```json
{
  "text": "Xin chao",
  "sourceLanguage": "auto",
  "targetLanguage": "en"
}
```

Example response:

```json
{ "translatedText": "Hello" }
```

## Build native C/C++ utilities

Requires CMake and a C/C++ compiler:

```bash
cmake -S native -B native/build
cmake --build native/build
```

The C++ wrapper uses the C whitespace helper. These native examples are not yet integrated with the MAUI app.
