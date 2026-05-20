using AzureSpeechApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AzureSpeechApp.Pages;

public class IndexModel : PageModel
{
    private readonly SpeechService _speechService;
    private readonly TranslatorService _translatorService;

    [BindProperty]
    public string InputText { get; set; } = "Hello from Azure AI Speech and Streamlit.";

    [BindProperty]
    public string SelectedVoice { get; set; } = "";

    [BindProperty]
    public bool EnableTranslations { get; set; } = true;

    [BindProperty]
    public string SelectedTranslationLanguage { get; set; } = "en";

    [BindProperty]
    public string VoiceLocales { get; set; } = "en-US,hi-IN";

    public List<VoiceInfo> AvailableVoices { get; set; } = new();
    public Dictionary<string, string> Translations { get; set; } = new();
    public byte[]? GeneratedAudio { get; set; }
    public bool ShowAudio { get; set; } = false;

    private readonly Dictionary<string, string> _languageNames = new()
    {
        { "en", "English" },
        { "es", "Spanish" },
        { "fr", "French" },
        { "hi", "Hindi" },
        { "de", "German" },
        { "zh-Hans", "Chinese (Simplified)" },
        { "ja", "Japanese" }
    };

    public IndexModel(SpeechService speechService, TranslatorService translatorService)
    {
        _speechService = speechService;
        _translatorService = translatorService;
    }

    public async Task OnGetAsync()
    {
        try
        {
            var locales = VoiceLocales.Split(',').Select(l => l.Trim()).Where(l => !string.IsNullOrEmpty(l)).ToArray();
            AvailableVoices = await _speechService.GetVoicesAsync(locales);
            if (AvailableVoices.Any())
                SelectedVoice = AvailableVoices.First().ShortName;
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", $"Error loading voices: {ex.Message}");
        }
    }

    public async Task<IActionResult> OnPostGenerateSpeechAsync()
    {
        try
        {
            // Load voices first
            var locales = VoiceLocales.Split(',').Select(l => l.Trim()).Where(l => !string.IsNullOrEmpty(l)).ToArray();
            AvailableVoices = await _speechService.GetVoicesAsync(locales);

            if (string.IsNullOrEmpty(InputText))
            {
                ModelState.AddModelError("InputText", "Please enter text to synthesize.");
                return Page();
            }

            var textForSpeech = InputText;

            if (EnableTranslations)
            {
                try
                {
                    var languages = new[] { "en", "es", "fr", "hi", "de", "zh-Hans", "ja" };
                    Translations = await _translatorService.TranslateTextAsync(InputText, languages);
                    
                    if (!Translations.ContainsKey(SelectedTranslationLanguage))
                        SelectedTranslationLanguage = "en";
                    
                    textForSpeech = Translations[SelectedTranslationLanguage];
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Translation error: {ex.Message}");
                    return Page();
                }
            }

            // Generate speech
            GeneratedAudio = await _speechService.SynthesizeTextAsync(textForSpeech, SelectedVoice);
            ShowAudio = true;
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", $"Error generating speech: {ex.Message}");
        }

        return Page();
    }

    public async Task<IActionResult> OnPostLoadTranslationsAsync()
    {
        try
        {
            var languages = new[] { "en", "es", "fr", "hi", "de", "zh-Hans", "ja" };
            Translations = await _translatorService.TranslateTextAsync(InputText, languages);
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", $"Translation error: {ex.Message}");
        }

        // Reload voices
        var locales = VoiceLocales.Split(',').Select(l => l.Trim()).Where(l => !string.IsNullOrEmpty(l)).ToArray();
        AvailableVoices = await _speechService.GetVoicesAsync(locales);

        return Page();
    }

    public Dictionary<string, string> GetLanguageNames() => _languageNames;
}
