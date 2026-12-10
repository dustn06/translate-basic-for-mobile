# Android floating translator (prototype)

This feature branch adds an in-app edge dock and a mobile assistant interface under `src/TranslateBasic.Mobile/Resources/Raw/translator/`. The interface is split across seven JavaScript modules: `app.js`, `dock.js`, `camera.js`, `documents.js`, `speech.js`, `screen.js`, and `translate.js`.

## Current capabilities

- Edge dock and quick-action popup for screen, camera, speech, and documents.
- Android system camera/file chooser handoff. The user selects each image or document; the app does not request broad storage access.
- On-device browser OCR (Tesseract.js, downloads its engine/language data on first use), text extraction from searchable PDF and DOCX/TXT/Markdown.
- Calls the existing `/translate` endpoint; speech support depends on Android WebView's Web Speech API availability.
- Screen sharing is only attempted where WebView exposes `getDisplayMedia`; Android asks the user to confirm. Otherwise the UI directs the user to capture a screenshot manually.

## Important platform limitation

This version's dock is inside the app. It does **not** draw over other apps, use Android's Accessibility Service, or continuously capture another app's screen. Those require a separate native Android foreground/overlay service and explicit Android system settings/consent. Android WebView support for screen capture and speech recognition varies by device. Do not treat this prototype as system-wide AssistiveTouch.

## Run

Build and run the MAUI Android project, configure the API URL in the assistant settings (the emulator default is `http://10.0.2.2:5080`), and start the API with Azure Translator configured. OCR and PDF/DOCX parsing load libraries from public CDNs and therefore need network access.
