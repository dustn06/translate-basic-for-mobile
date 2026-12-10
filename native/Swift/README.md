# Native iOS speech module (Swift)

This Swift Package provides microphone dictation using Apple's Speech and AVFoundation frameworks. The Objective-C-compatible `TranslateBasicSpeechBridge` wraps the package service for a .NET iOS binding. The MAUI app exposes a **Nói để nhập** button when the generated binding is present.

## Build and enable the MAUI binding

The XCFramework must be built on macOS with Xcode. From the repository root run:

```bash
bash native/Swift/scripts/build-xcframework.sh
```

This creates `native/Swift/artifacts/TranslateBasicSpeech.xcframework` for iOS devices and simulators. Then build the MAUI app for iOS on a Mac with the .NET iOS workload:

```bash
dotnet build src/TranslateBasic.Mobile/TranslateBasic.Mobile.csproj -f net8.0-ios
```

The MAUI project conditionally references `src/TranslateBasic.SpeechBinding` when that XCFramework exists. Without it, Android, Mac Catalyst, and ordinary MAUI builds remain independent of the iOS binding. Generated artifacts are intentionally not committed; build the framework locally or in a macOS CI job before producing the iOS app.

The host app's `Platforms/iOS/Info.plist` declares `NSMicrophoneUsageDescription` and `NSSpeechRecognitionUsageDescription`. The user must grant both permissions, and Apple Speech recognition availability varies by locale, device, and network conditions.

## Using the package directly in Xcode

The Swift Package can also be added to an iOS host app in Xcode via **File → Add Package Dependencies** using this repository URL and the `native/Swift` package path.

The public service supports BCP-47 locale identifiers such as `en-US` and `vi-VN`. Results include partial and final transcripts. The iOS Speech framework determines available locales and whether recognition runs on-device or uses Apple's service.
