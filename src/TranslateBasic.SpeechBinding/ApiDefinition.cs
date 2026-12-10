using Foundation;
using ObjCRuntime;
using UIKit;

namespace TranslateBasicSpeechBinding;

[BaseType(typeof(NSObject), Name = "TranslateBasicSpeechBridge")]
interface SwiftSpeechBridge
{
    [Export("startWithLocaleIdentifier:onResult:onError:")]
    void Start(string localeIdentifier, Action<NSString, NSNumber> onResult, Action<NSError> onError);

    [Export("stop")]
    void Stop();
}
