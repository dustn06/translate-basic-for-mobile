# Native iOS speech module (Swift)

This Swift Package provides microphone dictation using Apple's Speech and AVFoundation frameworks. It can be added to an iOS host app in Xcode via **File → Add Package Dependencies** using this repository's `native/Swift` directory, or built as a package from that directory.

Add these permission descriptions to the host app's `Info.plist` before calling `SpeechToTextService`:

```xml
<key>NSMicrophoneUsageDescription</key>
<string>Record speech so the app can transcribe text for translation.</string>
<key>NSSpeechRecognitionUsageDescription</key>
<string>Convert speech to text so it can be translated.</string>
```

Call `start(localeIdentifier:onResult:onError:)` with a locale such as `en-US` or `vi-VN`. The iOS Speech framework determines available recognition locales; availability and whether recognition runs on-device depend on the device, locale, and iOS configuration. Stop capture with `stop()`.

The current .NET MAUI app does not automatically compile Swift source files. This is a separate native iOS package that needs a host-app bridge (for example, an XCFramework/binding or a native iOS host integration) before it can be called from MAUI. It does not provide AI itself; AI translation guidance is an optional server-side Azure OpenAI integration documented in the root README.
