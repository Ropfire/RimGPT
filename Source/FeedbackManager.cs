using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using Verse;

namespace RimGPT
{
    public enum FeedbackType
    {
        Like,
        Dislike
    }

    public class FeedbackEntry
    {
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public string SourceType { get; set; } = "";
        public FeedbackType Type { get; set; }
        public string TargetID { get; set; } = "";
        public string ContextPreview { get; set; } = "";
    }

    public interface IFeedbackExporter
    {
        bool IsAvailable { get; }
        Task<FeedbackExportResult> SubmitFeedbackAsync(FeedbackEntry entry);
        Task<FeedbackStats> GetStatsAsync();
    }

    public struct FeedbackExportResult
    {
        public bool Success;
        public string Message;
    }

    public struct FeedbackStats
    {
        public int TotalLikes;
        public int TotalDislikes;
        public int TotalEntries;
    }

    public class FeedbackServiceStub : IFeedbackExporter
    {
        private static readonly string logPath;
        private static readonly System.Random _rng = new System.Random();

        static FeedbackServiceStub()
        {
            string folder = Path.Combine(Application.persistentDataPath, "RimGPT");
            logPath = Path.Combine(folder, "feedback_export.log");
        }

        public bool IsAvailable => true;

        public async Task<FeedbackExportResult> SubmitFeedbackAsync(FeedbackEntry entry)
        {
            await Task.Delay(_rng.Next(200, 500)).ConfigureAwait(false);

            try
            {
                string line = $"[{entry.Timestamp:O}] {entry.SourceType} | {entry.Type} | Target={entry.TargetID} | \"{entry.ContextPreview}\"";
                Directory.CreateDirectory(Path.GetDirectoryName(logPath));
                File.AppendAllText(logPath, line + Environment.NewLine);
                return new FeedbackExportResult { Success = true, Message = "OK" };
            }
            catch (Exception ex)
            {
                Log.Error($"[RimGPT] FeedbackServiceStub: {ex.Message}");
                return new FeedbackExportResult { Success = false, Message = ex.Message };
            }
        }

        public async Task<FeedbackStats> GetStatsAsync()
        {
            await Task.Delay(100).ConfigureAwait(false);
            return LorebookManager.GetFeedbackStats();
        }
    }

    public static class FeedbackManager
    {
        private static IFeedbackExporter _exporter = new FeedbackServiceStub();

        public static IFeedbackExporter Exporter => _exporter;

        public static void SetExporter(IFeedbackExporter exporter)
        {
            _exporter = exporter ?? new FeedbackServiceStub();
        }

        public static void Rate(string targetId, string sourceType, FeedbackType type, string contextPreview)
        {
            var entry = new FeedbackEntry
            {
                TargetID = targetId,
                SourceType = sourceType,
                Type = type,
                ContextPreview = contextPreview?.Length > 200
                    ? contextPreview.Substring(0, 200)
                    : contextPreview ?? ""
            };
            LorebookManager.AddFeedback(entry);

            Task.Run(async () =>
            {
                try
                {
                    await _exporter.SubmitFeedbackAsync(entry);
                    Log.Message($"[RimGPT] Feedback exported: {type} {sourceType} #{targetId}");
                }
                catch (Exception ex)
                {
                    Log.Error($"[RimGPT] Feedback export failed: {ex.Message}");
                }
            });
        }

        public static void ClearRating(string targetId)
        {
            LorebookManager.RemoveFeedback(targetId);
        }

        public static FeedbackType? GetFeedback(string targetId)
        {
            return LorebookManager.GetFeedback(targetId);
        }

        public static FeedbackStats GetStats()
        {
            return LorebookManager.GetFeedbackStats();
        }
    }
}
