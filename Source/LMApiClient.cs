using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Verse;

namespace RimGPT
{
    public class LMApiClient
    {
        public bool IsGenerating { get; private set; }
        public string PendingStory { get; set; }
        public string PendingReply { get; set; }

        private string GetChatApiUrl()
        {
            string baseUrl = ModMain.Instance.Settings.apiEndpoint.TrimEnd('/');
            return $"{baseUrl}/chat/completions";
        }

        private string GetModelsUrl()
        {
            string baseUrl = ModMain.Instance.Settings.apiEndpoint.TrimEnd('/');
            return $"{baseUrl}/models";
        }

        private void ApplyAuth(HttpClient client)
        {
            string key = ModMain.Instance.Settings.apiKey?.Trim();
            if (!string.IsNullOrEmpty(key))
            {
                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", key);
            }
        }

        public async Task GenerateDailyDigestAsync(string systemPrompt, string userPrompt)
        {
            if (IsGenerating) return;
            IsGenerating = true;
            PendingStory = null;
            try
            {
                string result = await GenerateStoryAsync(systemPrompt, userPrompt).ConfigureAwait(false);
                PendingStory = result;
                Log.Message($"[RimGPT] Daily digest generated ({result?.Length ?? 0} chars)");
            }
            catch (Exception ex)
            {
                Log.Error($"[RimGPT] Daily digest failed: {ex.Message}");
            }
            finally
            {
                IsGenerating = false;
            }
        }

        public async Task GenerateChatReplyAsync(string systemPrompt, string conversationHistory)
        {
            if (IsGenerating) return;
            IsGenerating = true;
            PendingReply = null;
            try
            {
                string result = await GenerateStoryAsync(systemPrompt, conversationHistory).ConfigureAwait(false);
                PendingReply = result;
                Log.Message($"[RimGPT] Chat reply received ({result?.Length ?? 0} chars)");
            }
            catch (Exception ex)
            {
                Log.Error($"[RimGPT] Chat reply failed: {ex.Message}");
                PendingReply = $"Ошибка: {ex.Message}";
            }
            finally
            {
                IsGenerating = false;
            }
        }

        private async Task<string> GenerateStoryAsync(string systemPrompt, string userPrompt)
        {
            try
            {
                using (var client = new HttpClient())
                {
                    ApplyAuth(client);

                    var request = new
                    {
                        model = ModMain.Instance.Settings.modelName,
                        messages = new object[]
                        {
                            new { role = "system", content = systemPrompt },
                            new { role = "user", content = userPrompt }
                        },
                        temperature = ModMain.Instance.Settings.temperature
                    };

                    var json = JsonConvert.SerializeObject(request);
                    string apiUrl = GetChatApiUrl();
                    Log.Message($"[RimGPT] API Request: POST {apiUrl} | model={ModMain.Instance.Settings.modelName} | body({json.Length} chars)");

                    if (string.IsNullOrEmpty(ModMain.Instance.Settings.apiEndpoint?.Trim()))
                    {
                        Log.Error("[RimGPT] API endpoint is empty! Check settings.");
                        return "Ошибка: не указан адрес API";
                    }

                    var httpContent = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

                    var response = await client.PostAsync(apiUrl, httpContent).ConfigureAwait(false);
                    Log.Message($"[RimGPT] API Response: {(int)response.StatusCode} {response.StatusCode}");
                    response.EnsureSuccessStatusCode();

                    var responseBody = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    var responseObj = JObject.Parse(responseBody);

                    var choices = responseObj["choices"] as JArray;
                    if (choices != null && choices.Count > 0)
                    {
                        var msg = choices[0]["message"];
                        if (msg != null)
                        {
                            var cnt = msg["content"];
                            if (cnt != null)
                                return cnt.ToString();
                        }
                    }

                    return "";
                }
            }
            catch (Exception ex)
            {
                Log.Error($"[RimGPT] API Error: {ex.Message}");
                return "Ошибка подключения к ИИ. Проверьте настройки сервера.";
            }
        }

        public async Task<List<string>> GetModelsAsync()
        {
            var models = new List<string>();
            try
            {
                using (var client = new HttpClient())
                {
                    ApplyAuth(client);
                    var response = await client.GetAsync(GetModelsUrl());
                    if (response.IsSuccessStatusCode)
                    {
                        var body = await response.Content.ReadAsStringAsync();
                        var obj = JObject.Parse(body);
                        var data = obj["data"] as JArray;
                        if (data != null)
                        {
                            foreach (var item in data)
                            {
                                var id = item["id"]?.ToString();
                                if (!string.IsNullOrEmpty(id))
                                    models.Add(id);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error($"[RimGPT] Failed to load models: {ex.Message}");
            }
            return models;
        }

        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                using (var client = new HttpClient())
                {
                    ApplyAuth(client);

                    var request = new
                    {
                        model = ModMain.Instance.Settings.modelName,
                        messages = new[] { new { role = "user", content = "hi" } }
                    };

                    var json = JsonConvert.SerializeObject(request);
                    var httpContent = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

                    var response = await client.PostAsync(GetChatApiUrl(), httpContent);
                    return response.IsSuccessStatusCode;
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
