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
  TranslateBasic.SpeechBinding/ iOS binding for the Swift speech XCFramework
native/
  C/, Cpp/                  Native text utilities
  Swift/                    Swift Package and Objective-C bridge for iOS speech
Dockerfile                  Container image for the API and web client
compose.yaml                Local container orchestration
```

## Run with Docker Compose

Install Docker with the Compose plugin. Provide the required Azure Translator credentials through your shell or a local `.env` file in the repository root. Do not commit `.env` or provider keys.

```dotenv
AZURE_TRANSLATOR_KEY=your-translator-key
AZURE_TRANSLATOR_REGION=your-resource-region
# Optional: enables the AI help button when all three Azure OpenAI values are configured.
AZURE_OPENAI_ENDPOINT=https://your-resource.openai.azure.com/
AZURE_OPENAI_DEPLOYMENT=your-deployment-name
AZURE_OPENAI_KEY=your-server-side-key
```

Start the API and web client:

```bash
docker compose up --build
```

Open `http://localhost:5080`. To use another host port, set `TRANSLATE_PORT` (for example, `TRANSLATE_PORT=8085 docker compose up --build`). The container listens on port 8080 internally and runs as the non-root application user supplied by the official .NET runtime image.

The compose configuration requires `AZURE_TRANSLATOR_KEY` and `AZURE_TRANSLATOR_REGION`. AI credentials are optional; without them, the `/assist` endpoint responds that AI assistance is not configured. For production, provide secrets through your deployment platform's secret manager instead of a committed `.env` file, terminate HTTPS at a trusted reverse proxy or platform ingress, and restrict network access as appropriate.

To build and run without Compose:

```bash
docker build -f Dockerfile -t translate-basic-api .
docker run --rm -p 5080:8080 \
  -e AZURE_TRANSLATOR_KEY="$AZURE_TRANSLATOR_KEY" \
  -e AZURE_TRANSLATOR_REGION="$AZURE_TRANSLATOR_REGION" \
  translate-basic-api
```

## Run the API without Docker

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

The **AI help** button asks for a concise explanation of nuance and natural alternatives for the current translation using an Azure OpenAI deployment. Configure these environment variables on the API server:

```bash
export AZURE_OPENAI_ENDPOINT="https://<resource-name>.openai.azure.com/"
export AZURE_OPENAI_DEPLOYMENT="<deployment-name>"
export AZURE_OPENAI_KEY="<server-side-key>"
# Optional; default: 2024-10-21
export AZURE_OPENAI_API_VERSION="2024-10-21"
```

If not configured, `/assist` returns `503` and the UI explains that AI help is unavailable. Translation text sent to AI is processed by the configured AI provider. Avoid submitting confidential content unless your provider and deployment are approved for it. AI output can be inaccurate and should be checked for important uses.

## Swift iOS speech module

The Swift Speech package now includes an Objective-C-compatible bridge and a .NET iOS binding project. On macOS with Xcode, run `bash native/Swift/scripts/build-xcframework.sh`, then build the MAUI app for `net8.0-ios`. The MAUI project automatically enables the binding when the generated XCFramework exists. The native **Nói để nhập** control requests speech and microphone access and places recognized text in the source field. See `native/Swift/README.md` for build details and platform limitations. The generated XCFramework is a local build artifact and is not committed.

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
