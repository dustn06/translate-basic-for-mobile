import AVFoundation
import Foundation
import Speech

/// Objective-C compatible entry point for the .NET iOS binding project.
/// The host app must provide microphone and speech-recognition usage descriptions.
@objc(TranslateBasicSpeechBridge)
public final class TranslateBasicSpeechBridge: NSObject {
    private let service = SpeechToTextService()

    @objc(startWithLocaleIdentifier:onResult:onError:)
    public func start(
        localeIdentifier: String,
        onResult: @escaping (NSString, NSNumber) -> Void,
        onError: @escaping (NSError) -> Void
    ) {
        Task { @MainActor in
            do {
                try await service.start(
                    localeIdentifier: localeIdentifier,
                    onResult: { text, isFinal in onResult(text as NSString, NSNumber(value: isFinal)) },
                    onError: { error in onError(error as NSError) }
                )
            } catch {
                onError(error as NSError)
            }
        }
    }

    @objc public func stop() {
        Task { @MainActor in service.stop() }
    }
}
