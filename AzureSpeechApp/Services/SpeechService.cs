using Microsoft.CognitiveServices.Speech;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AzureSpeechApp.Services;

public class SpeechService
{
    private readonly string _speechKey;
    private readonly string _speechRegion;

    public SpeechService(IConfiguration configuration)
    {
        _speechKey = configuration["AzureSpeech:Key"] ?? "";
        _speechRegion = configuration["AzureSpeech:Region"] ?? "";
    }

    private SpeechConfig BuildSpeechConfig()
    {
        if (string.IsNullOrEmpty(_speechKey) || string.IsNullOrEmpty(_speechRegion))
            throw new InvalidOperationException("Set AzureSpeech:Key and AzureSpeech:Region in configuration.");

        var config = SpeechConfig.FromSubscription(_speechKey, _speechRegion);
        config.SetSpeechSynthesisOutputFormat(SpeechSynthesisOutputFormat.Riff24Khz16BitMonoPcm);
        return config;
    }

    public async Task<List<VoiceInfo>> GetVoicesAsync(string[] locales)
    {
        var config = BuildSpeechConfig();
        var synthesizer = new SpeechSynthesizer(config, null);

        var voicesByShortName = new Dictionary<string, VoiceInfo>();
        var localesToQuery = locales.Length == 0 ? new[] { "" } : locales;

        foreach (var locale in localesToQuery)
        {
            var result = await synthesizer.GetVoicesAsync(locale);
            if (result.Reason != ResultReason.VoicesListRetrieved)
                throw new InvalidOperationException($"Failed to retrieve voices for locale '{locale}'.");

            foreach (var voice in result.Voices)
            {
                if (!voicesByShortName.ContainsKey(voice.ShortName))
                {
                    voicesByShortName[voice.ShortName] = new VoiceInfo
                    {
                        ShortName = voice.ShortName,
                        DisplayName = voice.LocalName ?? voice.ShortName,
                        Locale = voice.Locale,
                        Gender = voice.Gender.ToString()
                    };
                }
            }
        }

        var voices = voicesByShortName.Values.ToList();
        voices.Sort((a, b) => a.Locale.CompareTo(b.Locale) == 0 ? a.DisplayName.CompareTo(b.DisplayName) : a.Locale.CompareTo(b.Locale));
        return voices;
    }

    public async Task<byte[]> SynthesizeTextAsync(string text, string voiceName)
    {
        var config = BuildSpeechConfig();
        config.SpeechSynthesisVoiceName = voiceName;

        var synthesizer = new SpeechSynthesizer(config, null);
        var result = await synthesizer.SpeakTextAsync(text);

        if (result.Reason == ResultReason.SynthesizingAudioCompleted)
            return result.AudioData;

        if (result.Reason == ResultReason.Canceled)
        {
            var details = result.Properties.GetProperty(PropertyId.SpeechServiceResponse_JsonErrorDetails);
            throw new InvalidOperationException($"Speech synthesis canceled: {details}");
        }

        throw new InvalidOperationException($"Unexpected synthesis result: {result.Reason}");
    }
}

public class VoiceInfo
{
    public string ShortName { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Locale { get; set; } = "";
    public string Gender { get; set; } = "";

    public string FormattedLabel => $"{DisplayName} ({ShortName} | {Locale} | {Gender})";
}
