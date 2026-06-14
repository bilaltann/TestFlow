using System.Text.Json.Serialization;

namespace TestFlow.Application.DTOs.AiDetector
{
    public class AiDetectionResultDto
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }
        
        [JsonPropertyName("perplexity")]
        public double? Perplexity { get; set; }
        
        [JsonPropertyName("ai_probability")]
        public double? AiProbability { get; set; }
        
        [JsonPropertyName("ai_label")]
        public string? AiLabel { get; set; }
        
        [JsonPropertyName("confidence")]
        public string? Confidence { get; set; }
        
        [JsonPropertyName("message")]
        public string? Message { get; set; }
        
        [JsonPropertyName("tokens_count")]
        public int? TokensCount { get; set; }
    }
}
