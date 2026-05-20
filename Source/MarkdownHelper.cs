using System.Text;
using System.Text.RegularExpressions;

namespace RimGPT
{
    public static class MarkdownHelper
    {
        private static readonly Regex tagsRegex = new Regex("<[^>]+>"); // Выдирает все HTML-теги

        public static string ToRichText(string text)
        {
            // Превращает **жирный** в <b>жирный</b>. Без визуальных редакторов, только хардкор.
            if (string.IsNullOrEmpty(text)) return text;

            var sb = new StringBuilder(text.Length + 100);

            for (int i = 0; i < text.Length; i++)
            {
                // Horizontal rule: *** or --- (check first to avoid conflict with bold)
                if ((i + 2 < text.Length && text[i] == '-' && text[i + 1] == '-' && text[i + 2] == '-') ||
                    (i + 2 < text.Length && text[i] == '*' && text[i + 1] == '*' && text[i + 2] == '*'))
                {
                    sb.Append("\n<color=#666666>────────────────────</color>\n");
                    char c = text[i];
                    while (i < text.Length && text[i] == c) i++;
                    if (i < text.Length && text[i] == ' ') i++;
                    continue;
                }

                // Headers: ### / ## / #
                if (text[i] == '#' && (i == 0 || text[i - 1] == '\n'))
                {
                    int level = 0;
                    while (i < text.Length && text[i] == '#') { level++; i++; }
                    while (i < text.Length && text[i] == ' ') i++;

                    int startPos = i;
                    while (i < text.Length && text[i] != '\n') { i++; }
                    string headerText = text.Substring(startPos, i - startPos);

                    int size = level == 1 ? 30 : level == 2 ? 26 : 23;
                    sb.Append($"\n<size={size}><b>{headerText}</b></size>\n");
                    continue;
                }

                // Bold+Italic: ***text***
                if (i + 2 < text.Length && text[i] == '*' && text[i + 1] == '*' && text[i + 2] == '*')
                {
                    sb.Append("<b><i>");
                    i += 3;
                    while (i + 2 < text.Length && !(text[i] == '*' && text[i + 1] == '*' && text[i + 2] == '*'))
                        sb.Append(text[i++]);
                    sb.Append("</i></b>");
                    i += 2;
                    continue;
                }

                // Bold: **text**
                if (i + 1 < text.Length && text[i] == '*' && text[i + 1] == '*')
                {
                    sb.Append("<b>");
                    i += 2;
                    while (i + 1 < text.Length && !(text[i] == '*' && text[i + 1] == '*'))
                        sb.Append(text[i++]);
                    sb.Append("</b>");
                    i += 1;
                    continue;
                }

                // Italic: *text*
                if (text[i] == '*' && (i == 0 || text[i - 1] == ' ' || text[i - 1] == '\n'))
                {
                    sb.Append("<i>");
                    i++;
                    int start = i;
                    while (i < text.Length && text[i] != '*') sb.Append(text[i++]);
                    // If no closing * found, treat as literal
                    if (i >= text.Length) { sb.Append("*"); break; }
                    sb.Append("</i>");
                    continue;
                }

                // Inline code: `code`
                if (text[i] == '`')
                {
                    sb.Append("<color=#8888cc>");
                    i++;
                    while (i < text.Length && text[i] != '`') sb.Append(text[i++]);
                    sb.Append("</color>");
                    continue;
                }

                // Unordered list: - item
                if (text[i] == '-' && (i == 0 || text[i - 1] == '\n') && i + 1 < text.Length && text[i + 1] == ' ')
                {
                    sb.Append("•  ");
                    i++;
                    continue;
                }

                sb.Append(text[i]);
            }

            return sb.ToString().TrimStart('\n');
        }

        public static string StripTags(string text)
        {
            return tagsRegex.Replace(text, "");
        }
    }
}
