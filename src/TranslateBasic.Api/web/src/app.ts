type Language = { code: string; name: string; nativeName?: string | null };
type Translation = { translatedText: string };
type AssistResponse = { advice: string };
type HistoryItem = { source: string; target: string; sourceName: string; targetName: string; text: string; translatedText: string; createdAt: number };
type SpeechRecognitionResultLike = { isFinal: boolean; 0: { transcript: string } };
type SpeechRecognitionEventLike = { resultIndex: number; results: ArrayLike<SpeechRecognitionResultLike> };
type SpeechRecognitionLike = { lang: string; interimResults: boolean; continuous: boolean; onresult: ((event: SpeechRecognitionEventLike) => void) | null; onerror: ((event: { error: string }) => void) | null; onend: (() => void) | null; start(): void; stop(): void };
type SpeechWindow = Window & { SpeechRecognition?: new () => SpeechRecognitionLike; webkitSpeechRecognition?: new () => SpeechRecognitionLike };
const byId = <T extends HTMLElement>(id: string): T => { const element = document.getElementById(id); if (!element) throw new Error(`Missing page element: ${id}`); return element as T; };
const sourceSelect = byId<HTMLSelectElement>("source-language");
const targetSelect = byId<HTMLSelectElement>("target-language");
const input = byId<HTMLTextAreaElement>("source-text");
const cards = byId<HTMLDivElement>("translated-text");
const translateButton = byId<HTMLButtonElement>("translate-button");
const status = byId<HTMLParagraphElement>("status");
const historyList = byId<HTMLDivElement>("history-list");
const charCount = byId<HTMLSpanElement>("char-count");
const assistantPanel = byId<HTMLElement>("assistant-panel");
const assistantOutput = byId<HTMLDivElement>("assistant-output");
const HISTORY_KEY = "translate-basic-history-v1";
const MAX_CHARACTERS = 5000;
let languages: Language[] = [];
let recognition: SpeechRecognitionLike | null = null;

function readHistory(): HistoryItem[] { try { const parsed: unknown = JSON.parse(localStorage.getItem(HISTORY_KEY) ?? "[]"); return Array.isArray(parsed) ? parsed as HistoryItem[] : []; } catch { return []; } }
function setStatus(message: string, isError = false): void { status.textContent = message; status.classList.toggle("error", isError); }
function languageLabel(language: Language): string { return language.nativeName && language.nativeName !== language.name ? `${language.name} · ${language.nativeName}` : language.name; }
function fillLanguages(): void {
  const oldSource = sourceSelect.value; const oldTarget = targetSelect.value;
  sourceSelect.replaceChildren(new Option("Detect language", "auto")); targetSelect.replaceChildren();
  for (const language of languages) { sourceSelect.add(new Option(languageLabel(language), language.code)); targetSelect.add(new Option(languageLabel(language), language.code)); }
  sourceSelect.value = languages.some(language => language.code === oldSource) ? oldSource : "auto";
  targetSelect.value = languages.some(language => language.code === oldTarget) ? oldTarget : "vi";
  if (!targetSelect.value && targetSelect.options.length) targetSelect.selectedIndex = 0;
}
function sentenceParts(text: string): string[] { return text.match(/[^.!?。！？\n]+[.!?。！？]?|\n+/gu)?.map(part => part.trim()).filter(Boolean) ?? [text]; }
function clearCards(message: string): void { const empty = document.createElement("p"); empty.className = "empty-state"; empty.textContent = message; cards.replaceChildren(empty); }
function addPhraseCard(original: string, translated: string, index: number): void {
  const card = document.createElement("article"); card.className = "phrase-card";
  const source = document.createElement("div"); source.className = "phrase-original"; source.textContent = original;
  const target = document.createElement("div"); target.className = "phrase-translation"; target.textContent = translated;
  const footer = document.createElement("div"); footer.className = "phrase-card-footer";
  const button = document.createElement("button"); button.className = "grammar-button"; button.type = "button"; button.dataset.cardIndex = String(index); button.textContent = "✦ Grammar tip";
  footer.append(button); card.append(source, target, footer); cards.append(card);
}
function renderPhraseCards(sourceText: string, translatedText: string): void {
  const sourceSentences = sentenceParts(sourceText); const targetSentences = sentenceParts(translatedText);
  cards.replaceChildren(); assistantPanel.hidden = true;
  // Avoid implying sentence alignment if providers return a different segmentation.
  if (sourceSentences.length === targetSentences.length) sourceSentences.forEach((source, index) => addPhraseCard(source, targetSentences[index], index));
  else addPhraseCard(sourceText, translatedText, 0);
}
function getTranslatedText(): string { return [...cards.querySelectorAll<HTMLElement>(".phrase-translation")].map(element => element.textContent ?? "").join(" ").trim(); }
function renderHistory(): void {
  const items = readHistory(); historyList.replaceChildren();
  if (!items.length) { const empty = document.createElement("p"); empty.className = "history-empty"; empty.textContent = "Your recent translations will appear here."; historyList.append(empty); return; }
  for (const item of items.slice(0, 8)) {
    const button = document.createElement("button"); button.className = "history-item"; button.type = "button";
    const heading = document.createElement("span"); heading.className = "history-languages"; heading.textContent = `${item.sourceName} → ${item.targetName}`;
    const preview = document.createElement("span"); preview.className = "history-preview"; preview.textContent = item.text;
    button.append(heading, preview); button.addEventListener("click", () => { input.value = item.text; sourceSelect.value = item.source; targetSelect.value = item.target; renderPhraseCards(item.text, item.translatedText); updateCharacterCount(); setStatus("Loaded a translation from your recent history."); }); historyList.append(button);
  }
}
function updateCharacterCount(): void { charCount.textContent = `${input.value.length.toLocaleString()} / ${MAX_CHARACTERS.toLocaleString()}`; translateButton.disabled = !input.value.trim() || input.value.length > MAX_CHARACTERS || languages.length === 0; }
async function loadLanguages(): Promise<void> {
  try { const response = await fetch("/languages"); if (!response.ok) throw new Error(); languages = await response.json() as Language[]; fillLanguages(); updateCharacterCount(); setStatus(`${languages.length} languages available from your translation provider.`); }
  catch { setStatus("Could not load languages. Check the API connection and try again.", true); }
}
async function translate(): Promise<void> {
  const text = input.value.trim(); if (!text || text.length > MAX_CHARACTERS) return;
  const source = sourceSelect.value; const target = targetSelect.value; translateButton.disabled = true; translateButton.classList.add("loading"); assistantPanel.hidden = true; setStatus("Translating…"); clearCards("Translating your text…");
  try {
    const response = await fetch("/translate", { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ text, sourceLanguage: source, targetLanguage: target }) });
    if (!response.ok) { const problem = await response.json().catch(() => ({})) as { detail?: string; error?: string }; throw new Error(problem.detail ?? problem.error ?? "Translation failed. Please try again."); }
    const result = await response.json() as Translation; renderPhraseCards(text, result.translatedText);
    const sourceLang = languages.find(language => language.code === source); const targetLang = languages.find(language => language.code === target); const history = readHistory();
    history.unshift({ source, target, sourceName: source === "auto" ? "Detected" : sourceLang?.name ?? source, targetName: targetLang?.name ?? target, text, translatedText: result.translatedText, createdAt: Date.now() });
    try { localStorage.setItem(HISTORY_KEY, JSON.stringify(history.slice(0, 30))); } catch { /* Storage may be disabled or full. */ }
    renderHistory(); setStatus("Translation complete. Tap a phrase card for a grammar tip.");
  } catch (error) { clearCards("Translation could not be completed."); setStatus(error instanceof Error ? error.message : "Translation failed.", true); }
  finally { translateButton.classList.remove("loading"); updateCharacterCount(); }
}
function startDictation(): void {
  if (recognition) { recognition.stop(); return; }
  const Speech = (window as SpeechWindow).SpeechRecognition ?? (window as SpeechWindow).webkitSpeechRecognition;
  if (!Speech) { setStatus("Speech input is unavailable in this browser. Try a supported browser over HTTPS.", true); return; }
  const engine = new Speech(); recognition = engine; engine.lang = sourceSelect.value === "auto" ? navigator.language : sourceSelect.value; engine.interimResults = true; engine.continuous = false;
  const button = byId<HTMLButtonElement>("dictation-button"); button.classList.add("listening"); setStatus("Listening… speak now.");
  engine.onresult = event => { let finalText = ""; let interim = ""; for (let i = event.resultIndex; i < event.results.length; i++) { const result = event.results[i]; if (result.isFinal) finalText += result[0].transcript; else interim += result[0].transcript; } if (finalText) input.value = `${input.value}${input.value ? " " : ""}${finalText}`; if (interim) setStatus(`Hearing: ${interim}`); updateCharacterCount(); };
  engine.onerror = event => setStatus(`Speech recognition error: ${event.error}. Check microphone permission.`, true);
  engine.onend = () => { recognition = null; button.classList.remove("listening"); updateCharacterCount(); if (!status.classList.contains("error")) setStatus("Speech input finished."); };
  try { engine.start(); } catch { recognition = null; button.classList.remove("listening"); setStatus("Could not start speech recognition. Check microphone permission.", true); }
}
async function askAssistant(sourceText: string, translatedText: string): Promise<void> {
  assistantPanel.hidden = false; assistantOutput.textContent = "Thinking…";
  try {
    const response = await fetch("/assist", { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ text: sourceText, translatedText, sourceLanguage: sourceSelect.value, targetLanguage: targetSelect.value }) });
    if (!response.ok) { const problem = await response.json().catch(() => ({})) as { detail?: string; error?: string }; throw new Error(problem.detail ?? problem.error ?? "AI assistance is not available."); }
    const result = await response.json() as AssistResponse; assistantOutput.textContent = result.advice; setStatus("AI grammar tip is ready.");
  } catch (error) { assistantOutput.textContent = error instanceof Error ? error.message : "AI assistance is not available."; setStatus("AI assistant could not complete this request.", true); }
  assistantPanel.scrollIntoView({ behavior: "smooth", block: "nearest" });
}
byId<HTMLButtonElement>("swap-languages").addEventListener("click", () => { if (sourceSelect.value === "auto") { setStatus("Choose a source language before swapping."); return; } const old = sourceSelect.value; sourceSelect.value = targetSelect.value; targetSelect.value = old; });
byId<HTMLButtonElement>("paste-button").addEventListener("click", async () => { try { input.value = await navigator.clipboard.readText(); updateCharacterCount(); input.focus(); setStatus("Text pasted from clipboard."); } catch { setStatus("Clipboard access is unavailable. Paste using your device keyboard instead.", true); } });
byId<HTMLButtonElement>("copy-button").addEventListener("click", async () => { const text = getTranslatedText(); if (!text) { setStatus("Translate some text first."); return; } try { await navigator.clipboard.writeText(text); setStatus("Translation copied to clipboard."); } catch { setStatus("Clipboard access is unavailable in this browser.", true); } });
byId<HTMLButtonElement>("speak-button").addEventListener("click", () => { const text = getTranslatedText(); if (!text) { setStatus("Translate some text first."); return; } if (!("speechSynthesis" in window)) { setStatus("Speech playback is not supported by this browser.", true); return; } const utterance = new SpeechSynthesisUtterance(text); utterance.lang = targetSelect.value; speechSynthesis.cancel(); speechSynthesis.speak(utterance); });
byId<HTMLButtonElement>("dictation-button").addEventListener("click", startDictation);
cards.addEventListener("click", event => { const button = (event.target as HTMLElement).closest<HTMLButtonElement>(".grammar-button"); if (!button) return; const card = button.closest<HTMLElement>(".phrase-card"); if (!card) return; const sourceText = card.querySelector<HTMLElement>(".phrase-original")?.textContent ?? ""; const translatedText = card.querySelector<HTMLElement>(".phrase-translation")?.textContent ?? ""; void askAssistant(sourceText, translatedText); });
byId<HTMLButtonElement>("close-assistant").addEventListener("click", () => { assistantPanel.hidden = true; });
byId<HTMLButtonElement>("clear-history").addEventListener("click", () => { localStorage.removeItem(HISTORY_KEY); renderHistory(); setStatus("Translation history cleared."); });
translateButton.addEventListener("click", () => void translate()); input.addEventListener("input", updateCharacterCount); input.addEventListener("keydown", event => { if ((event.ctrlKey || event.metaKey) && event.key === "Enter") void translate(); });
renderHistory(); updateCharacterCount(); void loadLanguages();
