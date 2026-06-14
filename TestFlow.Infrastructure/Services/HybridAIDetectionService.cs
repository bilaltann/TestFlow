using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using TestFlow.Application.Services;
using System.Collections.Generic;

namespace TestFlow.Infrastructure.Services
{
    public class HybridAIDetectionService : IHybridAIDetectionService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<HybridAIDetectionService> _logger;

        public HybridAIDetectionService(HttpClient httpClient, ILogger<HybridAIDetectionService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            _httpClient.BaseAddress = new Uri("http://localhost:8001/");
        }

        public async Task<HybridAIResult> DetectAsync(string code)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync("analyze", new { code = code });
                response.EnsureSuccessStatusCode();

                var result = await response.Content.ReadFromJsonAsync<UnifiedResponse>();

                if (result?.success == true)
                {
                    return new HybridAIResult
                    {
                        FinalAIPercentage = result.final_score,
                        Verdict = result.label,
                        CodeBERTLabel = $"Score: {result.codebert?.ai_score} | PPL: {result.codebert?.perplexity}",
                        StylometryLabel = $"Score: {result.stylometry?.ai_score} | Indicators: {result.stylometry?.indicators}/{result.stylometry?.total_checks}",
                        PatternLabel = $"Score: {result.patterns?.ai_score} | Matches: {result.patterns?.matches}/{result.patterns?.total_patterns}",
                        Reasons = new List<string> { result.method ?? "", result.message ?? "" }
                    };
                }
                
                return new HybridAIResult
                {
                    FinalAIPercentage = 0,
                    Verdict = "ERROR",
                    CodeBERTLabel = "ERROR",
                    StylometryLabel = "ERROR",
                    PatternLabel = "ERROR",
                    Reasons = new List<string> { "Python servisi success:false döndürdü veya json parçalanamadı." }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Hybrid AI Detection (Unified) error");
                return new HybridAIResult
                {
                    FinalAIPercentage = 0,
                    Verdict = "ERROR",
                    CodeBERTLabel = "ERROR",
                    StylometryLabel = "ERROR",
                    PatternLabel = "ERROR",
                    Reasons = new List<string> { ex.Message }
                };
            }
        }

        private class UnifiedResponse
        {
            public bool success { get; set; }
            public double final_score { get; set; }
            public string? label { get; set; }
            public string? confidence { get; set; }
            public string? message { get; set; }
            public string? method { get; set; }
            public CodebertDetails? codebert { get; set; }
            public StylometryDetails? stylometry { get; set; }
            public PatternDetails? patterns { get; set; }
        }

        private class CodebertDetails
        {
            public double perplexity { get; set; }
            public double ai_score { get; set; }
            public int tokens { get; set; }
            public bool is_turkish { get; set; }
        }

        private class StylometryDetails
        {
            public double ai_score { get; set; }
            public int indicators { get; set; }
            public int total_checks { get; set; }
        }
        private class PatternDetails
        {
            public double ai_score { get; set; }
            public int matches { get; set; }
            public int total_patterns { get; set; }
        }
    }
}
