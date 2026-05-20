# Azure AI Speech C# Web App

A C# ASP.NET Core web application that translates user text into multiple language variations using Azure AI Translator and converts your chosen translation into speech using the Azure AI Speech SDK. The app also loads the available Azure voices into a dropdown so you can choose which voice to use.

## Prerequisites

- .NET 8 SDK or later
- An Azure AI Speech resource
- An Azure AI Translator resource
- Your Azure Speech key and region
- Your Azure Translator key and region

## Setup

### 1. Configure Azure Credentials

Edit `appsettings.json` and replace the placeholder values:

```json
{
  "AzureSpeech": {
    "Key": "your-speech-key",
    "Region": "your-speech-region"
  },
  "AzureTranslator": {
    "Key": "your-translator-key",
    "Endpoint": "https://api.cognitive.microsofttranslator.com",
    "Region": "your-translator-region"
  }
}
```

Alternatively, use environment variables or User Secrets for sensitive values.

### 2. Build and Run

```bash
cd AzureSpeechApp
dotnet build
dotnet run
```

The app will start at `https://localhost:5001` (HTTPS) or `http://localhost:5000` (HTTP).

## Features

- **Text input box** for speech synthesis
- **Translation variations** to 7 languages (English, Spanish, French, Hindi, German, Chinese, Japanese)
- **Interactive radio selector** to choose which translation to synthesize
- **Expandable language cards** to preview each translation
- **Azure voice dropdown** loaded from the Speech service
- **Locale filter** for narrowing the voice list
- **In-browser audio playback** with HTML5 audio element
- **WAV download button** for saving synthesized audio

## Architecture

- **SpeechService.cs** - Handles Azure Speech SDK integration for voice retrieval and speech synthesis
- **TranslatorService.cs** - Handles Azure AI Translator integration for multi-language translation
- **Index.cshtml.cs** - Page model with form handling and business logic
- **Index.cshtml** - Razor UI with Bootstrap styling

## Project Structure

```
AzureSpeechApp/
├── Services/
│   ├── SpeechService.cs
│   └── TranslatorService.cs
├── Pages/
│   ├── Index.cshtml
│   ├── Index.cshtml.cs
│   └── Shared/
│       └── _Layout.cshtml
├── wwwroot/
├── appsettings.json
├── appsettings.Development.json
└── Program.cs
```

## Dependencies

- `Microsoft.CognitiveServices.Speech` (1.42.0+) - Azure Speech SDK
- `Azure.AI.Translation.Text` (1.0.0+) - Azure Translator SDK
- ASP.NET Core 8.0

## Troubleshooting

- **"Set AzureSpeech:Key and AzureSpeech:Region in configuration"** - Ensure you've filled in valid credentials in `appsettings.json`.
- **"Set AzureTranslator:Key in configuration"** - Ensure Translator credentials are configured.
- **No voices appear** - Check that your Speech region is correct and your subscription has voices for the requested locales.
- **Translation fails** - Verify your Translator endpoint URL and check that the Translator resource is accessible.

## License

MIT
