type Language = { code: string; name: string; nativeName?: string | null };
type Translation = { translatedText: string };
type HistoryItem = {
  source: string;
  target: string;
  sourceName: string;
  targetName: string;
  text: string;
  translatedText: string;
  createdAt: number;
};

const byId = <T extends HTMLElement>(id: string): T => {
  const element = document.getElementById(id);
  if (!element) throw new Error(`Missing page element: ${id}`);
  return element as T;
};

const sourceSelect = byId<HTMLSelectElement>("source-language");
const targetSelect = byId<HTMLSelectElement>("target-language");
const input = byId<HTMLTextAreaElement>("source-text");
const output = byId<HTMLDivElement>("translated-text");
const translateButton = byId<HTMLButtonElement>("translate-button");
const status = byId<HTMLParagraphElement>("status");
const historyList = byId<HTMLDivElement>("history-list");
const charCount = byId<HTMLSpanElement>("char-count");
const HISTORY_KEY = "translate-basic-history-v1";
const MAX_CHARACTERS = 5000;
let languages: Language[] = [];

function readHistory(): HistoryItem[] {
  try {
    const parsed: unknown = JSON.parse(localStorage.getItem(HISTORY_KEY) ?? "[]");
    return Array.isArray(parsed) ? (parsed as HistoryItem[]) : [];
  } catch {
    return [];
  }
}

function languageLabel(language: Language): string {
  return language.nativeName && language.nativeName !== language.name
    ? `${language.name} · ${language.nativeName}`
    : language.name;
}

function fillLanguages(): void {
  const currentSource = sourceSelect.value;
  const currentTarget = targetSelect.value;
  sourceSelect.replaceChildren(new Option("Detect language", "auto"));
  targetSelect.replaceChildren();

  for (const language of languages) {
    sourceSelect.add(new Option(languageLabel(language), language.code));
    targetSelect.add(new Option(languageLabel(language), language.code));
  }

  sourceSelect.value = languages.some((language) => language.code === currentSource) ? currentSource : "auto";
  targetSelect.value = languages.some((language) => language.code === currentTarget) ? currentTarget : "vi";
  if (!targetSelect.value && targetSelect.options.length > 0) targetSelect.selectedIndex = 0;
}

function setStatus(message: string, isError = false): void {
  status.textContent = message;
  status.classList.toggle("error", isError);
}

function renderHistory(): void {
  const items = readHistory();
  historyList.replaceChildren();
  if (items.length === 0) {
    const empty = document.createElement("p");
    empty.className = "history-empty";
    empty.textContent = "Your recent translations will appear here.";
    historyList.append(empty);
    return;
  }

  for (const item of items.slice(0, 8)) {
    const button = document.createElement("button");
    button.className = "history-item";
    button.type = "button";
    const heading = document.createElement("span");
    heading.className = "history-languages";
    heading.textContent = `${item.sourceName} → ${item.targetName}`;
    const text = document.createElement("span");
    text.className = "history-preview";
    text.textContent = item.text;
    button.append(heading, text);
    button.addEventListener("click", () => {
      input.value = item.text;
      sourceSelect.value = item.source;
      targetSelect.value = item.target;
      output.textContent = item.translatedText;
      updateCharacterCount();
      setStatus("Loaded a translation from your recent history.");
    });
    historyList.append(button);
  }
}

function updateCharacterCount(): void {
  charCount.textContent = `${input.value.length.toLocaleString()} / ${MAX_CHARACTERS.toLocaleString()}`;
  translateButton.disabled = input.value.trim().length === 0 || input.value.length > MAX_CHARACTERS || languages.length === 0;
}

async function loadLanguages(): Promise<void> {
  try {
    const response = await fetch("/languages");
    if (!response.ok) throw new Error("Could not load supported languages.");
    languages = (await response.json()) as Language[];
    fillLanguages();
    updateCharacterCount();
    setStatus(`${languages.length} languages available from your translation provider.`);
  } catch {
    setStatus("Could not load languages. Check the API connection and try again.", true);
  }
}

async function translate(): Promise<void> {
  const text = input.value.trim();
  if (!text || text.length > MAX_CHARACTERS) return;
  const source = sourceSelect.value;
  const target = targetSelect.value;
  translateButton.disabled = true;
  translateButton.classList.add("loading");
  setStatus("Translating…");
  output.textContent = "Your translation will appear here.";

  try {
    const response = await fetch("/translate", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ text, sourceLanguage: source, targetLanguage: target }),
    });
    if (!response.ok) {
      const problem = (await response.json().catch(() => ({}))) as { detail?: string; error?: string };
      throw new Error(problem.detail ?? problem.error ?? "Translation failed. Please try again.");
    }
    const result = (await response.json()) as Translation;
    output.textContent = result.translatedText;
    const sourceLanguage = languages.find((language) => language.code === source);
    const targetLanguage = languages.find((language) => language.code === target);
    const history = readHistory();
    history.unshift({
      source,
      target,
      sourceName: source === "auto" ? "Detected" : sourceLanguage?.name ?? source,
      targetName: targetLanguage?.name ?? target,
      text,
      translatedText: result.translatedText,
      createdAt: Date.now(),
    });
    localStorage.setItem(HISTORY_KEY, JSON.stringify(history.slice(0, 30)));
    renderHistory();
    setStatus("Translation complete.");
  } catch (error) {
    setStatus(error instanceof Error ? error.message : "Translation failed.", true);
  } finally {
    translateButton.classList.remove("loading");
    updateCharacterCount();
  }
}

byId<HTMLButtonElement>("swap-languages").addEventListener("click", () => {
  if (sourceSelect.value === "auto") {
    setStatus("Choose a source language before swapping.");
    return;
  }
  const previous = sourceSelect.value;
  sourceSelect.value = targetSelect.value;
  targetSelect.value = previous;
});

byId<HTMLButtonElement>("copy-button").addEventListener("click", async () => {
  const text = output.textContent?.trim() ?? "";
  if (!text || text === "Your translation will appear here.") return;
  try {
    await navigator.clipboard.writeText(text);
    setStatus("Translation copied to clipboard.");
  } catch {
    setStatus("Clipboard access is unavailable in this browser.", true);
  }
});

byId<HTMLButtonElement>("speak-button").addEventListener("click", () => {
  const text = output.textContent?.trim() ?? "";
  if (!text || text === "Your translation will appear here.") return;
  if (!("speechSynthesis" in window)) {
    setStatus("Speech is not supported by this browser.", true);
    return;
  }
  const utterance = new SpeechSynthesisUtterance(text);
  const code = targetSelect.value;
  utterance.lang = code;
  speechSynthesis.cancel();
  speechSynthesis.speak(utterance);
});

byId<HTMLButtonElement>("clear-history").addEventListener("click", () => {
  localStorage.removeItem(HISTORY_KEY);
  renderHistory();
  setStatus("Translation history cleared.");
});

translateButton.addEventListener("click", () => void translate());
input.addEventListener("input", updateCharacterCount);
input.addEventListener("keydown", (event: KeyboardEvent) => {
  if ((event.ctrlKey || event.metaKey) && event.key === "Enter") void translate();
});

renderHistory();
updateCharacterCount();
void loadLanguages();
