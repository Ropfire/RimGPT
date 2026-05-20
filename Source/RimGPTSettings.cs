using UnityEngine;
using Verse;
using RimWorld;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace RimGPT
{
    public class RimGPTSettings : ModSettings
    {
        public enum AIProvider
        {
            Local,
            OpenAI,
            Anthropic
        }

        public AIProvider provider = AIProvider.Local;
        public string apiKey = "";
        public string apiEndpoint = "http://localhost:1234/v1";
        public string modelName = "llama3";
        public float temperature = 0.7f;
        public string systemPrompt = "Вы — Летописец RimWorld. Описывайте события в готическом, атмосферном стиле.";
        public string advisorPrompt = "Вы — Советник колонии RimWorld. Отвечайте на вопросы игрока, анализируйте состояние колонии и давайте стратегические советы. Используйте данные о колонии (пешки, ресурсы, настроение) для обоснования своих рекомендаций.";

        private List<string> cachedModels = new List<string>();
        private bool modelsLoaded;
        private bool modelsLoading;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref provider, "aiProvider", AIProvider.Local);
            Scribe_Values.Look(ref apiKey, "apiKey", "");
            Scribe_Values.Look(ref apiEndpoint, "apiEndpoint", "http://localhost:1234/v1");
            Scribe_Values.Look(ref modelName, "modelName", "llama3");
            Scribe_Values.Look(ref temperature, "temperature", 0.7f);
            Scribe_Values.Look(ref systemPrompt, "systemPrompt", "Вы — Летописец RimWorld. Описывайте события в готическом, атмосферном стиле.");
            Scribe_Values.Look(ref advisorPrompt, "advisorPrompt", "Вы — Советник колонии RimWorld. Отвечайте на вопросы игрока, анализируйте состояние колонии и давайте стратегические советы. Используйте данные о колонии (пешки, ресурсы, настроение) для обоснования своих рекомендаций.");
        }

        public void DoSettingsWindowContents(Rect inRect)
        {
            Listing_Standard listingStandard = new Listing_Standard();
            listingStandard.Begin(inRect);

            // Provider dropdown
            listingStandard.Label("Провайдер ИИ");
            Rect dropdownRect = listingStandard.GetRect(30f);
            dropdownRect.width = 200f;

            string providerText;
            if (provider == AIProvider.Local)
                providerText = "Локальный (LM Studio/Ollama)";
            else if (provider == AIProvider.OpenAI)
                providerText = "OpenAI";
            else
                providerText = "Anthropic";

            if (Widgets.ButtonText(dropdownRect, providerText))
            {
                provider = (AIProvider)(((int)provider + 1) % 3);
            }

            listingStandard.Gap();

            // Model text field
            listingStandard.Label("Модель");
            Rect modelRect = listingStandard.GetRect(30f);
            modelName = Widgets.TextField(modelRect, modelName);

            // Refresh models button next to the field
            Rect refreshRect = new Rect(modelRect.xMax + 10f, modelRect.y, 150f, 30f);
            if (Widgets.ButtonText(refreshRect, "Обновить список"))
            {
                Task.Run(async () => await LoadModelsAsync());
            }

            listingStandard.Gap();

            // Endpoint (only for Local)
            if (provider == AIProvider.Local)
            {
                listingStandard.Label("Адрес API (Endpoint)");
                Rect endpointRect = listingStandard.GetRect(30f);
                apiEndpoint = Widgets.TextField(endpointRect, apiEndpoint);
                listingStandard.Gap();
            }

            // API Key (for all providers)
            listingStandard.Label("API Ключ");
            Rect keyRect = listingStandard.GetRect(30f);
            apiKey = Widgets.TextField(keyRect, apiKey);

            listingStandard.Gap();

            // Test connection button
            Rect testBtnRect = listingStandard.GetRect(30f);
            testBtnRect.width = 150f;
            if (Widgets.ButtonText(testBtnRect, "Проверить связь"))
            {
                Task.Run(async () => await TestConnectionAsync());
            }

            listingStandard.Gap();
            listingStandard.Gap();

            // Temperature
            listingStandard.Label($"Температура: {temperature:F2}");
            temperature = listingStandard.Slider(temperature, 0f, 1f);

            listingStandard.Gap();
            listingStandard.Gap();

            // System Prompt
            listingStandard.Label("Системный промпт (летописец)");
            Rect promptRect = listingStandard.GetRect(100f);
            systemPrompt = Widgets.TextArea(promptRect, systemPrompt);

            listingStandard.Gap();
            listingStandard.Gap();

            listingStandard.Label("Промпт советника");
            Rect advisorRect = listingStandard.GetRect(100f);
            advisorPrompt = Widgets.TextArea(advisorRect, advisorPrompt);

            listingStandard.End();
        }

        private async Task LoadModelsAsync()
        {
            if (modelsLoading) return;
            modelsLoading = true;

            var client = new LMApiClient();
            var result = await client.GetModelsAsync();
            cachedModels = result;
            modelsLoaded = true;
            modelsLoading = false;

            if (cachedModels.Count > 0 && !cachedModels.Contains(modelName))
            {
                modelName = cachedModels[0];
            }
        }

        private async Task TestConnectionAsync()
        {
            var client = new LMApiClient();
            bool success = await client.TestConnectionAsync();
            if (success)
            {
                Log.Message("[RimGPT] Связь с ИИ успешно установлена!");
            }
            else
            {
                Log.Error("[RimGPT] Ошибка подключения к ИИ. Проверьте адрес и ключ.");
            }
        }
    }
}
