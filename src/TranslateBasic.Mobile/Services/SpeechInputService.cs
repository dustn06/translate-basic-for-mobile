using Foundation;
#if IOS && SWIFT_SPEECH_BINDING
using TranslateBasicSpeechBinding;
#endif

namespace TranslateBasic.Mobile.Services;

/// Provides dictation through the native Swift package when its XCFramework binding is built.
public sealed class SpeechInputService
{
#if IOS && SWIFT_SPEECH_BINDING
    private SwiftSpeechBridge? _bridge;
    public bool IsAvailable => true;

    public void Start(string localeIdentifier, Action<string, bool> onResult, Action<string> onError)
    {
        _bridge ??= new SwiftSpeechBridge();
        _bridge.Start(localeIdentifier,
            (text, isFinal) => onResult(text.ToString(), isFinal.BoolValue),
            error => onError(error.LocalizedDescription ?? "Speech recognition failed."));
    }

    public void Stop() => _bridge?.Stop();
#else
    public bool IsAvailable => false;
    public void Start(string localeIdentifier, Action<string, bool> onResult, Action<string> onError) =>
        throw new PlatformNotSupportedException("Build the Swift XCFramework and the iOS binding project to enable native dictation.");
    public void Stop() { }
#endif
}
