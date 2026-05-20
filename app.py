import io
import json
import os
import urllib.error
import urllib.request
import uuid

import azure.cognitiveservices.speech as speechsdk
import streamlit as st


st.set_page_config(page_title="Azure Speech Voice Studio", page_icon="🔊", layout="centered")


def get_config_value(name: str) -> str:
    value = st.secrets.get(name)
    if value:
        return value
    return os.getenv(name, "")


def build_speech_config() -> speechsdk.SpeechConfig:
    speech_key = get_config_value("AZURE_SPEECH_KEY")
    speech_region = get_config_value("AZURE_SPEECH_REGION")

    if not speech_key or not speech_region:
        raise ValueError(
            "Set AZURE_SPEECH_KEY and AZURE_SPEECH_REGION in Streamlit secrets or environment variables."
        )

    speech_config = speechsdk.SpeechConfig(subscription=speech_key, region=speech_region)
    speech_config.set_speech_synthesis_output_format(
        speechsdk.SpeechSynthesisOutputFormat.Riff24Khz16BitMonoPcm
    )
    return speech_config


def translate_text_to_languages(text: str, languages: list[str]) -> dict[str, str]:
    """
    Translate text to multiple target languages.
    Returns a dict mapping language codes to translated texts.
    """
    translator_key = get_config_value("AZURE_TRANSLATOR_KEY")
    translator_endpoint = get_config_value("AZURE_TRANSLATOR_ENDPOINT") or "https://api.cognitive.microsofttranslator.com"
    translator_region = get_config_value("AZURE_TRANSLATOR_REGION")

    if not translator_key:
        raise ValueError(
            "Set AZURE_TRANSLATOR_KEY in Streamlit secrets or environment variables to enable translation."
        )

    endpoint = translator_endpoint.rstrip("/")
    target_langs = "&to=".join(languages)
    url = f"{endpoint}/translate?api-version=3.0&to={target_langs}"
    headers = {
        "Ocp-Apim-Subscription-Key": translator_key,
        "Content-Type": "application/json",
        "X-ClientTraceId": str(uuid.uuid4()),
    }
    if translator_region:
        headers["Ocp-Apim-Subscription-Region"] = translator_region

    body = json.dumps([{"text": text}]).encode("utf-8")
    request = urllib.request.Request(url=url, data=body, headers=headers, method="POST")

    try:
        with urllib.request.urlopen(request, timeout=20) as response:
            payload = json.loads(response.read().decode("utf-8"))
    except urllib.error.HTTPError as exc:
        details = exc.read().decode("utf-8", errors="ignore")
        raise RuntimeError(f"Translator request failed ({exc.code}): {details}") from exc
    except urllib.error.URLError as exc:
        raise RuntimeError(f"Translator request failed: {exc.reason}") from exc

    try:
        translations = {}
        for i, lang_code in enumerate(languages):
            translations[lang_code] = payload[0]["translations"][i]["text"]
        return translations
    except (IndexError, KeyError, TypeError) as exc:
        raise RuntimeError("Translator returned an unexpected response.") from exc


@st.cache_data(show_spinner=False)
def load_voices(locales: tuple[str, ...]) -> list[dict[str, str]]:
    speech_config = build_speech_config()
    synthesizer = speechsdk.SpeechSynthesizer(speech_config=speech_config, audio_config=None)

    voice_items_by_short_name: dict[str, dict[str, str]] = {}
    locale_list = locales or ("",)

    for locale in locale_list:
        result = synthesizer.get_voices_async(locale).get()

        if result.reason != speechsdk.ResultReason.VoicesListRetrieved:
            raise RuntimeError(f"Azure Speech did not return a voice list for locale '{locale}'.")

        for voice in result.voices:
            voice_items_by_short_name[voice.short_name] = {
                "short_name": voice.short_name,
                "display_name": voice.local_name or voice.short_name,
                "locale": voice.locale,
                "gender": str(voice.gender).split(".")[-1],
            }

    voice_items = list(voice_items_by_short_name.values())

    voice_items.sort(key=lambda item: (item["locale"], item["display_name"]))
    return voice_items


def synthesize_text(text: str, voice_name: str) -> bytes:
    speech_config = build_speech_config()
    speech_config.speech_synthesis_voice_name = voice_name
    synthesizer = speechsdk.SpeechSynthesizer(speech_config=speech_config, audio_config=None)

    result = synthesizer.speak_text_async(text).get()

    if result.reason == speechsdk.ResultReason.SynthesizingAudioCompleted:
        return result.audio_data

    if result.reason == speechsdk.ResultReason.Canceled:
        details = result.cancellation_details
        message = f"Speech synthesis canceled: {details.reason}"
        if details.error_details:
            message = f"{message}. {details.error_details}"
        raise RuntimeError(message)

    raise RuntimeError(f"Unexpected synthesis result: {result.reason}")


def format_voice_label(voice: dict[str, str]) -> str:
    return f"{voice['display_name']} ({voice['short_name']} | {voice['locale']} | {voice['gender']})"


def main() -> None:
    st.title("Azure AI Speech Voice Studio")
    st.write("Enter text, choose an Azure AI Speech voice, and generate audio directly in the browser.")

    with st.sidebar:
        st.header("Configuration")
        locale_input = st.text_input(
            "Filter voices by locale",
            value="en-US,hi-IN",
            help="Use one or more BCP-47 locales separated by commas, such as en-US,hi-IN. Leave blank for all voices.",
        )
        if st.button("Refresh voices", use_container_width=True):
            load_voices.clear()

    locale_values = tuple([item.strip() for item in locale_input.split(",") if item.strip()])

    try:
        voices = load_voices(locale_values)
    except Exception as exc:
        st.error(str(exc))
        st.info("Add your Azure Speech key and region first, then refresh the page.")
        return

    if not voices:
        st.warning("No voices were returned for the selected locale.")
        return

    voice_map = {format_voice_label(voice): voice for voice in voices}

    selected_label = st.selectbox("Voice", options=list(voice_map.keys()))
    selected_voice = voice_map[selected_label]

    default_text = "Hello from Azure AI Speech and Streamlit."
    text = st.text_area("Text to speak", value=default_text, height=180, max_chars=5000)
    
    enable_translations = st.toggle(
        "Show translation variations",
        value=True,
        help="Uses Azure AI Translator to show your text in multiple languages for speech synthesis.",
    )
    
    translation_languages = ["en", "es", "fr", "hi", "de", "zh-Hans", "ja"]
    language_names = {"en": "English", "es": "Spanish", "fr": "French", "hi": "Hindi", "de": "German", "zh-Hans": "Chinese (Simplified)", "ja": "Japanese"}

    col1, col2 = st.columns(2)
    with col1:
        st.caption(f"Voice short name: {selected_voice['short_name']}")
    with col2:
        st.caption(f"Locale: {selected_voice['locale']}")

    if st.button("Generate speech", type="primary", use_container_width=True):
        if not text.strip():
            st.warning("Enter some text to synthesize.")
            return

        text_for_speech = text.strip()
        selected_translation_lang = "en"
        
        if enable_translations:
            with st.spinner("Generating translation variations..."):
                try:
                    translations = translate_text_to_languages(text_for_speech, translation_languages)
                except Exception as exc:
                    st.error(str(exc))
                    return
            
            st.subheader("Translation Variations")
            translation_options = {language_names[lang]: lang for lang in translation_languages}
            selected_lang_name = st.radio(
                "Choose which translation to synthesize:",
                options=list(translation_options.keys()),
                index=0,
                horizontal=False,
            )
            selected_translation_lang = translation_options[selected_lang_name]
            
            for lang in translation_languages:
                lang_name = language_names[lang]
                translated = translations.get(lang, text_for_speech)
                with st.expander(f"{lang_name}"):
                    st.write(translated)
            
            text_for_speech = translations.get(selected_translation_lang, text_for_speech)

        with st.spinner("Synthesizing audio..."):
            try:
                audio_bytes = synthesize_text(text_for_speech, selected_voice["short_name"])
            except Exception as exc:
                st.error(str(exc))
                return

        st.success("Audio generated.")
        st.audio(io.BytesIO(audio_bytes), format="audio/wav")
        st.download_button(
            label="Download WAV",
            data=audio_bytes,
            file_name="speech.wav",
            mime="audio/wav",
            use_container_width=True,
        )


if __name__ == "__main__":
    main()