using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace QuickAI
{
    // A display-only view of the saved ID. Unknown deployments keep their original spelling.
    internal sealed class ModelCaption
    {
        internal readonly string Name, Accent;
        internal readonly bool DeepSeek;
        internal string Text { get { return Accent.Length == 0 ? Name : Name + " " + Accent; } }

        private ModelCaption(string name, string accent = "", bool deepSeek = false)
        {
            Name = name;
            Accent = accent;
            DeepSeek = deepSeek;
        }

        private const RegexOptions Options = RegexOptions.CultureInvariant | RegexOptions.IgnoreCase;
        private static readonly Regex Gpt = new Regex(
            @"^gpt-(\d+(?:\.\d+)*o?)(?:-(astra))?(?:-(ultra|pro|mini|nano|flash))?$", Options);
        private static readonly Regex Seek = new Regex(
            @"^deepseek(?:-([vr]\d+(?:\.\d+)*))?(?:-(flash|pro|chat|reasoner|lite))?$", Options);
        private static readonly Regex Astra = new Regex(
            @"^astra-(\d+(?:\.\d+)*)(?:-(ultra|pro|mini))?$", Options);

        private static string Edition(Group group)
        {
            return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(group.Value.ToLowerInvariant());
        }

        internal static ModelCaption FromId(string id)
        {
            string raw = (id ?? "").Trim();
            int slash = raw.LastIndexOf('/');
            string value = slash >= 0 && slash + 1 < raw.Length ? raw.Substring(slash + 1) : raw;
            Match match = Gpt.Match(value);
            if (match.Success)
            {
                string name = "GPT-" + match.Groups[1].Value.ToLowerInvariant();
                string family = Edition(match.Groups[2]), edition = Edition(match.Groups[3]);
                if (edition.Length == 0) return new ModelCaption(name, family);
                return new ModelCaption(family.Length > 0 ? name + " " + family : name, edition);
            }
            match = Seek.Match(value);
            if (match.Success)
            {
                string version = match.Groups[1].Value.ToUpperInvariant(), edition = Edition(match.Groups[2]);
                if (edition.Length == 0) return new ModelCaption("DeepSeek", version, true);
                return new ModelCaption(version.Length > 0 ? "DeepSeek " + version : "DeepSeek", edition, true);
            }
            match = Astra.Match(value);
            if (match.Success)
            {
                string version = match.Groups[1].Value, edition = Edition(match.Groups[2]);
                return edition.Length > 0 ? new ModelCaption("Astra " + version, edition) : new ModelCaption("Astra", version);
            }
            return new ModelCaption(value);
        }
    }
}
