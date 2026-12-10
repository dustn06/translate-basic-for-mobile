import AVFoundation
import Foundation
import Speech

/// Small Swift Package component for adding speech-to-text input to an iOS client.
/// Add microphone and speech-recognition usage descriptions to the host app's Info.plist.
@MainActor
public final class SpeechToTextService: NSObject {
    public enum SpeechError: LocalizedError {
        case recognizerUnavailable
        case permissionDenied
        case alreadyRecording
        case audioEngineFailure(String)

        public var errorDescription: String? {
            switch self {
            case .recognizerUnavailable: return "Speech recognition is not available for this language or device."
            case .permissionDenied: return "Allow microphone and speech recognition access in Settings."
            case .alreadyRecording: return "Speech recognition is already running."
            case .audioEngineFailure(let message): return message
            }
        }
    }

    private let audioEngine = AVAudioEngine()
    private var recognitionRequest: SFSpeechAudioBufferRecognitionRequest?
    private var recognitionTask: SFSpeechRecognitionTask?
    private var recognizer: SFSpeechRecognizer?
    private var isRecording = false

    public override init() { super.init() }

    /// Requests the system permissions required for on-device microphone dictation.
    public func requestPermissions() async throws {
        let speechStatus = await withCheckedContinuation { continuation in
            SFSpeechRecognizer.requestAuthorization { continuation.resume(returning: $0) }
        }
        guard speechStatus == .authorized else { throw SpeechError.permissionDenied }

        let microphoneGranted = await withCheckedContinuation { continuation in
            AVAudioSession.sharedInstance().requestRecordPermission { continuation.resume(returning: $0) }
        }
        guard microphoneGranted else { throw SpeechError.permissionDenied }
    }

    /// Starts recognition for a BCP-47 locale, such as "en-US" or "vi-VN".
    /// Results are delivered on the main actor; partial results can update a live transcript.
    public func start(localeIdentifier: String,
                      onResult: @escaping (String, Bool) -> Void,
                      onError: @escaping (Error) -> Void) async throws {
        guard !isRecording else { throw SpeechError.alreadyRecording }
        try await requestPermissions()

        guard let recognizer = SFSpeechRecognizer(locale: Locale(identifier: localeIdentifier)), recognizer.isAvailable else {
            throw SpeechError.recognizerUnavailable
        }
        self.recognizer = recognizer
        recognitionTask?.cancel()
        recognitionTask = nil

        let session = AVAudioSession.sharedInstance()
        try session.setCategory(.record, mode: .measurement, options: .duckOthers)
        try session.setActive(true, options: .notifyOthersOnDeactivation)

        let request = SFSpeechAudioBufferRecognitionRequest()
        request.shouldReportPartialResults = true
        recognitionRequest = request
        let inputNode = audioEngine.inputNode
        let format = inputNode.outputFormat(forBus: 0)
        inputNode.installTap(onBus: 0, bufferSize: 1024, format: format) { buffer, _ in
            request.append(buffer)
        }

        audioEngine.prepare()
        do {
            try audioEngine.start()
        } catch {
            inputNode.removeTap(onBus: 0)
            recognitionRequest = nil
            try? session.setActive(false)
            throw SpeechError.audioEngineFailure(error.localizedDescription)
        }
        isRecording = true

        recognitionTask = recognizer.recognitionTask(with: request) { [weak self] result, error in
            Task { @MainActor in
                guard let self else { return }
                if let result {
                    onResult(result.bestTranscription.formattedString, result.isFinal)
                    if result.isFinal { self.stop() }
                }
                if let error {
                    self.stop()
                    onError(error)
                }
            }
        }
    }

    public func stop() {
        guard isRecording else { return }
        audioEngine.stop()
        audioEngine.inputNode.removeTap(onBus: 0)
        recognitionRequest?.endAudio()
        recognitionRequest = nil
        recognitionTask?.cancel()
        recognitionTask = nil
        isRecording = false
        try? AVAudioSession.sharedInstance().setActive(false, options: .notifyOthersOnDeactivation)
    }

    deinit {
        audioEngine.stop()
        recognitionTask?.cancel()
    }
}
