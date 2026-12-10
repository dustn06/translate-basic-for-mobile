# translate-basic-for-mobile

A mobile translation app built with **.NET MAUI**, an **ASP.NET Core API**, Azure Translator, and native C/C++ utilities. The repository also contains a TypeScript-powered responsive web interface and a standalone Swift iOS speech module.

> Translation availability depends on the configured provider and subscription. This app uses Azure Translator, not Google Translate, and does not guarantee parity with Google's language list. The web client loads the provider's currently supported translation languages dynamically.

## Project structure

```text
src/
  TranslateBasic.Api/       ASP.NET Core API and hosted web client
    web/src/app.ts          TypeScript web application source
    wwwroot/                Static web client served by ASP.NET Core
  TranslateBasic.Mobile/    .NET MAUI app for Android/iOS/Mac Catalyst
native/
  C/, Cpp/                  Native text utilities
  Swift/                    Swift Package for native iOS speech recognition
```

## Run the API and web app

Install the .NET 8 SDK. Create an Azure Translator resource and configure the API host:

```bash
export AZURE_TRANSLATOR_KEY="<your-key>"
export AZURE_TRANSLATOR_REGION="<your-resource-region>"
export AZURE_TRANSLATOR_ENDPOINT="https://api.cognitive.microsofttranslator.com/translate"
dotnet run --project src/TranslateBasic.Api --urls http://0.0.0.0:5080
```

Open `http://localhost:5080`. `GET /languages` exposes the provider's translation language list, and `POST /translate` performs translations. Use `auto` as source language for provider-side detection. Never put provider keys in the browser or commit them to Git.

## TypeScript web UI, speech input, and history

The web client source is `src/TranslateBasic.Api/web/src/app.ts`; its checked-in JavaScript is `src/TranslateBasic.Api/wwwroot/app.js`. Rebuild it with Node.js and TypeScript:

```bash
cd src/TranslateBasic.Api/web
npm install
npm run build
```

The responsive interface includes dynamic language selection, source auto-detection, language swap, recent history in browser local storage, copy, speech playback, dictation through the browser Web Speech API, and keyboard translation (`Ctrl/⌘ + Enter`). Microphone input requires browser support and permission; speech recognition generally requires HTTPS or localhost.

## Optional AI translation assistance

The **AI help** button asks for a concise explanation of nuance and natural alternatives for the current translation using an Azure OpenAI deployment. Configure these environment variables on the API server; the API key is never sent to the browser:

```bash
export AZURE_OPENAI_ENDPOINT="https://<resource-name>.openai.azure.com/"
export AZURE_OPENAI_DEPLOYMENT="<deployment-name>"
export AZURE_OPENAI_KEY="<server-side-key>"
# Optional; default: 2024-10-21
export AZURE_OPENAI_API_VERSION="2024-10-21"
```

If not configured, `/assist` returns `503` and the UI explains that AI help is unavailable. Translation text sent to AI is processed by the configured AI provider. Avoid submitting confidential content unless your provider and deployment are approved for it. AI output can be inaccurate and should be checked for important uses.

## Swift iOS speech module

A standalone Swift Package using Apple Speech and AVFoundation is in `native/Swift`. It needs `NSMicrophoneUsageDescription` and `NSSpeechRecognitionUsageDescription` in the iOS host app's `Info.plist`. See `native/Swift/README.md` for integration details. The current MAUI project does not compile Swift files automatically; a native bridge or iOS host integration is still needed before the package is callable from MAUI.

## Run the mobile app

Open `src/TranslateBasic.Mobile/TranslateBasic.Mobile.csproj` in Visual Studio with the .NET MAUI workload installed. Select Android, iOS, or Mac Catalyst and run. Use `http://10.0.2.2:5080` for an Android emulator or the API host's LAN address on a physical device. Use HTTPS for production.

## API example

`POST /translate`

```json
{ "text": "Xin chao", "sourceLanguage": "auto", "targetLanguage": "en" }
```

Response: `{ "translatedText": "Hello" }`

## Build native C/C++ utilities

Requires CMake and a C/C++ compiler:

```bash
cmake -S native -B native/build
cmake --build native/build
```
