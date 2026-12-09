using System.Text.Json.Serialization;

namespace Translator.Models;

public sealed class ApiYaniti
{
    [JsonPropertyName("responseData")]
    public CeviriVerisi? Veri { get; set; }

    [JsonPropertyName("responseStatus")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int Durum { get; set; }

    [JsonPropertyName("quotaFinished")]
    public bool KotaDoldu { get; set; }
}

public sealed class CeviriVerisi
{
    [JsonPropertyName("translatedText")]
    public string? Metin { get; set; }
}
