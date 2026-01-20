using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using ZenQueue.Shared.Domain;
using ZenQueue.Shared.Services;

namespace ZenQueue.Infrastructure.Services
{
    public class OllamaLLMAssistService : ILLMAssistService
    {
        private readonly HttpClient _http;
        private readonly ISettingsService _settings;
        private readonly IStorageService _storage;

        public OllamaLLMAssistService(HttpClient http, ISettingsService settings, IStorageService storage)
        {
            _http = http;
            _settings = settings;
            _storage = storage;
        }

        /// <summary>
        /// Check if Ollama server is available at the configured endpoint
        /// </summary>
        public async Task<bool> IsAvailableAsync(CancellationToken ct)
        {
            try
            {
                var baseUrl = await _settings.GetLlmBaseUrlAsync();
                if (string.IsNullOrEmpty(baseUrl)) return false;

                var tagsUrl = $"{baseUrl.TrimEnd('/')}/api/tags";
                var response = await _http.GetAsync(tagsUrl, ct);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Get AI suggestion for an email using Ollama LLM
        /// </summary>
        public async Task<LLMSuggestion?> GetSuggestionAsync(Guid emailId, CancellationToken ct)
        {
            try
            {
                // Get email from storage
                var email = await _storage.GetEmailAsync(emailId, ct);
                if (email == null) return null;

                // Get LLM base URL
                var baseUrl = await _settings.GetLlmBaseUrlAsync();
                if (string.IsNullOrEmpty(baseUrl)) return null;

                // Prepare analysis prompt
                var prompt = BuildAnalysisPrompt(email);

                // Call Ollama generate endpoint
                var suggestion = await CallOllamaAsync(baseUrl, prompt, email, ct);

                // Save suggestion to database
                if (suggestion != null)
                {
                    await _storage.AddLLMSuggestionAsync(suggestion, ct);
                }

                return suggestion;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"LLM suggestion error: {ex}");
                return null;
            }
        }

        /// <summary>
        /// Build a detailed prompt for Ollama to analyze the email
        /// </summary>
        private string BuildAnalysisPrompt(Email email)
        {
            return $@"Analyze the following email and provide:
1. A concise summary (1-2 sentences)
2. The Eisenhower quadrant (Important/Not Important, Urgent/Not Urgent)
3. Suggested actions as JSON array

Email Details:
From: {email.Sender}
Subject: {email.Subject}
Body: {email.BodyPreview}

Respond in the following JSON format:
{{
  ""summary"": ""<summary here>"",
  ""quadrant"": ""DoNow|Schedule|Delegate|Eliminate"",
  ""actions"": [""action1"", ""action2""]
}}

Provide ONLY valid JSON, no additional text.";
        }

        /// <summary>
        /// Call Ollama's generate endpoint and parse the response
        /// </summary>
        private async Task<LLMSuggestion?> CallOllamaAsync(string baseUrl, string prompt, Email email, CancellationToken ct)
        {
            try
            {
                var endpoint = $"{baseUrl.TrimEnd('/')}/api/generate";
                
                var request = new OllamaGenerateRequest
                {
                    Model = "mistral", // Default model; can be configurable
                    Prompt = prompt,
                    Stream = false,
                    Temperature = 0.5
                };

                var jsonContent = JsonSerializer.Serialize(request);
                var httpContent = new StringContent(jsonContent, Encoding.UTF8, "application/json");

                var response = await _http.PostAsync(endpoint, httpContent, ct);
                response.EnsureSuccessStatusCode();

                var responseText = await response.Content.ReadAsStringAsync(ct);
                var ollamaResponse = JsonSerializer.Deserialize<OllamaGenerateResponse>(responseText);

                if (ollamaResponse?.Response == null) return null;

                // Parse the JSON response from Ollama
                var analysisJson = ExtractJsonFromResponse(ollamaResponse.Response);
                if (analysisJson == null) return null;

                var analysis = JsonSerializer.Deserialize<EmailAnalysis>(analysisJson);
                if (analysis == null) return null;

                // Map to domain model
                var suggestion = new LLMSuggestion
                {
                    EmailId = email.Id,
                    Summary = analysis.Summary ?? "No summary available",
                    SuggestedQuadrant = ParseQuadrant(analysis.Quadrant),
                    SuggestedActionsJson = JsonSerializer.Serialize(analysis.Actions ?? Array.Empty<string>()),
                    ModelName = "ollama-mistral",
                    CreatedAt = DateTimeOffset.UtcNow
                };

                return suggestion;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ollama API error: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Extract JSON object from Ollama's response (which may include text)
        /// </summary>
        private string? ExtractJsonFromResponse(string response)
        {
            try
            {
                // Find the JSON object boundaries
                var startIdx = response.IndexOf('{');
                var endIdx = response.LastIndexOf('}');

                if (startIdx < 0 || endIdx < 0) return null;

                var jsonStr = response.Substring(startIdx, endIdx - startIdx + 1);
                
                // Validate it's valid JSON
                JsonDocument.Parse(jsonStr);
                
                return jsonStr;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Parse quadrant string to enum
        /// </summary>
        private Quadrant? ParseQuadrant(string? quadrantStr)
        {
            if (string.IsNullOrEmpty(quadrantStr)) return null;

            return quadrantStr.ToLower() switch
            {
                "donow" => Quadrant.DoNow,
                "schedule" => Quadrant.Schedule,
                "delegate" => Quadrant.Delegate,
                "eliminate" => Quadrant.Eliminate,
                _ => null
            };
        }

        // DTO classes for Ollama API communication
        private class OllamaGenerateRequest
        {
            [JsonPropertyName("model")]
            public string Model { get; set; } = string.Empty;

            [JsonPropertyName("prompt")]
            public string Prompt { get; set; } = string.Empty;

            [JsonPropertyName("stream")]
            public bool Stream { get; set; }

            [JsonPropertyName("temperature")]
            public double Temperature { get; set; }
        }

        private class OllamaGenerateResponse
        {
            [JsonPropertyName("response")]
            public string? Response { get; set; }

            [JsonPropertyName("model")]
            public string? Model { get; set; }

            [JsonPropertyName("done")]
            public bool Done { get; set; }
        }

        private class EmailAnalysis
        {
            [JsonPropertyName("summary")]
            public string? Summary { get; set; }

            [JsonPropertyName("quadrant")]
            public string? Quadrant { get; set; }

            [JsonPropertyName("actions")]
            public string[]? Actions { get; set; }
        }
    }
}

