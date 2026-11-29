# translate-basic-for-mobile

Un exemple d’application mobile de traduction, construit avec une application **C# .NET MAUI**, une API **C# ASP.NET Core** intégrée à Azure Translator et des bibliothèques natives **C/C++**.

> Il s’agit d’une plateforme initiale exécutable et extensible, mais pas d’un système de traduction entièrement hors ligne. Les capacités de traduction dépendent d’Azure Translator et des langues prises en charge par ce service.

## Structure du projet

```text
src/
  TranslateBasic.Api/       API ASP.NET Core ; conserve la clé Azure côté serveur
  TranslateBasic.Mobile/    Application .NET MAUI pour Android/iOS/macOS
native/
  C/                        Fonctions C pour traiter les espaces ASCII
  Cpp/                      Wrapper C++ appelant la bibliothèque C
```

## Exécuter l’API

Installez le SDK .NET 8. Créez une ressource Azure Translator et configurez les variables d’environnement suivantes sur la machine exécutant l’API :

```bash
# Linux/macOS
export AZURE_TRANSLATOR_KEY="<votre-clé>"
export AZURE_TRANSLATOR_REGION="<région-de-votre-ressource>"
export AZURE_TRANSLATOR_ENDPOINT="https://api.cognitive.microsofttranslator.com/translate"
dotnet run --project src/TranslateBasic.Api --urls http://0.0.0.0:5080
```

PowerShell :

```powershell
$env:AZURE_TRANSLATOR_KEY = "<votre-clé>"
$env:AZURE_TRANSLATOR_REGION = "<région-de-votre-ressource>"
$env:AZURE_TRANSLATOR_ENDPOINT = "https://api.cognitive.microsofttranslator.com/translate"
dotnet run --project src/TranslateBasic.Api --urls http://0.0.0.0:5080
```

Ne validez jamais la clé Azure dans Git et ne l’intégrez pas dans l’application mobile. L’API doit utiliser HTTPS en production ; la commande HTTP ci-dessus est destinée uniquement au développement local.

## Exécuter l’application mobile

Ouvrez `src/TranslateBasic.Mobile/TranslateBasic.Mobile.csproj` dans Visual Studio avec la charge de travail .NET MAUI installée. Sélectionnez Android ou iOS, puis lancez l’application. Configurez dans l’application l’URL de l’API afin qu’elle pointe vers le serveur API :

- Émulateur Android : `http://10.0.2.2:5080`
- Téléphone physique : `http://<adresse-IP-LAN-de-la-machine-API>:5080`

Pour les versions de publication, utilisez une URL API HTTPS adaptée. Cet exemple ne stocke pas la clé Azure sur l’appareil.

## API

`POST /translate`

```json
{
  "text": "Xin chao",
  "sourceLanguage": "vi",
  "targetLanguage": "en"
}
```

Utilisez `auto` comme `sourceLanguage` pour demander à Azure de détecter automatiquement la langue source. Exemple de résultat :

```json
{ "translatedText": "Hello" }
```

## Compiler la bibliothèque C/C++

CMake et un compilateur C/C++ sont nécessaires :

```bash
cmake -S native -B native/build
cmake --build native/build
```

La bibliothèque C++ utilise la fonction de suppression des espaces de la bibliothèque C. Il s’agit d’un exemple natif autonome qui n’est pas encore relié à l’application MAUI.

## Limitations et améliorations futures

- Les langues prises en charge et la qualité des traductions dépendent d’Azure Translator.
- C et C++ fournissent actuellement des exemples natifs de traitement de chaînes ; les appels de traduction sont gérés par l’API C#.
- Les évolutions possibles comprennent la reconnaissance vocale, la synthèse vocale, l’historique des traductions, l’authentification, la limitation du débit et les tests automatisés.
