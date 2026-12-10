// swift-tools-version: 5.9
import PackageDescription

let package = Package(
    name: "TranslateBasicSpeech",
    platforms: [.iOS(.v16)],
    products: [.library(name: "TranslateBasicSpeech", type: .dynamic, targets: ["TranslateBasicSpeech"])],
    targets: [.target(name: "TranslateBasicSpeech", path: "Sources/TranslateBasicSpeech")]
)
