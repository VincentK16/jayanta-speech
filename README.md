# Azure AI Speech Streamlit App

This project is a Streamlit web app that translates user text into multiple language variations using Azure AI Translator (enabled by default) and then converts your chosen translation into speech using the Azure AI Speech SDK. The app also loads the available Azure voices into a dropdown so the user can choose which voice to use.

## Prerequisites

- Python 3.10+
- An Azure AI Speech resource
- An Azure AI Translator resource
- Your Azure Speech key and region
- Your Azure Translator key and region

## Setup

1. Create a virtual environment.
2. Install dependencies:

```bash
pip install -r requirements.txt
```

3. Create `.streamlit/secrets.toml` from `.streamlit/secrets.toml.example` and fill in your Azure values:

```toml
AZURE_SPEECH_KEY = "your-speech-key"
AZURE_SPEECH_REGION = "your-speech-region"
AZURE_TRANSLATOR_KEY = "your-translator-key"
AZURE_TRANSLATOR_REGION = "your-translator-region"
AZURE_TRANSLATOR_ENDPOINT = "https://api.cognitive.microsofttranslator.com"
```

You can also set the same values as environment variables instead.

## Run

```bash
streamlit run app.py
```

## Features

- Text input box for speech synthesis
- Translation variations to 7 languages (English, Spanish, French, Hindi, German, Chinese, Japanese)
- Interactive radio selector to choose which translation to synthesize
- Expandable language cards to preview each translation
- Azure voice dropdown loaded from the Speech service
- Locale filter for narrowing the voice list
- In-browser audio playback
- WAV download button