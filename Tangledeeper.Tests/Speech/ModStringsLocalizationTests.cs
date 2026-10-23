using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Tangledeeper.Speech;
using Xunit;

namespace Tangledeeper.Tests.Speech {
    /// <summary>
    /// Keeps the translation tables honest against <see cref="ModStrings"/>. Every phrase is spoken in
    /// every language by sweeping all public members with sample arguments (ints 1 and 2, so the
    /// singular forms are reached too). That catches a key missing from a table (the player would hear
    /// English mid-sentence), a stale key no member asks for (a renamed phrase whose translation is now
    /// dead), and a template whose <c>{0}</c> placeholders differ from the English one (a crash, or a
    /// number or name dropped from the sentence).
    /// </summary>
    public class ModStringsLocalizationTests {
        public static IEnumerable<object[]> Languages() {
            yield return new object[] { "es_spain" };
            yield return new object[] { "de_germany" };
            yield return new object[] { "jp_japan" };
            yield return new object[] { "zh_cn" };
        }

        // Spoken through T/F but deliberately the same in every language: language names are each in
        // their own language.
        private static readonly HashSet<string> NotLooked = new HashSet<string> { "LanguageName" };

        [Theory]
        [MemberData(nameof(Languages))]
        public void EveryPhraseIsTranslated(string language) {
            Dictionary<string, string> english = Sweep("en_us");
            Dictionary<string, string> table = ModStrings.Table(language);
            Assert.NotNull(table);

            List<string> missing = english.Keys.Where(k => !table.ContainsKey(k)).OrderBy(k => k).ToList();
            Assert.True(missing.Count == 0, language + " is missing: " + string.Join(", ", missing));
        }

        [Theory]
        [MemberData(nameof(Languages))]
        public void NoTranslationIsStale(string language) {
            Dictionary<string, string> english = Sweep("en_us");
            List<string> stale = ModStrings.Table(language).Keys
                .Where(k => !english.ContainsKey(k)).OrderBy(k => k).ToList();
            Assert.True(stale.Count == 0, language + " has keys no phrase uses: " + string.Join(", ", stale));
        }

        [Theory]
        [MemberData(nameof(Languages))]
        public void PlaceholdersMatchTheEnglish(string language) {
            Dictionary<string, string> english = Sweep("en_us");
            Dictionary<string, string> table = ModStrings.Table(language);
            var wrong = new List<string>();
            foreach (KeyValuePair<string, string> kv in english) {
                string translated;
                if (table.TryGetValue(kv.Key, out translated) && Placeholders(translated) != Placeholders(kv.Value)) {
                    wrong.Add(kv.Key + " (\"" + translated + "\")");
                }
            }
            Assert.True(wrong.Count == 0, language + " placeholders differ: " + string.Join("; ", wrong));
        }

        [Theory]
        [MemberData(nameof(Languages))]
        public void EveryPhraseSpeaksInTheLanguage(string language) {
            // Sweeping in the language itself must not throw (a bad template would) and must not
            // produce an empty phrase.
            Sweep(language);
        }

        [Fact]
        public void EnglishIsTheFallback() {
            ModStrings.LanguageOverride = "xx_unknown";
            try {
                Assert.Equal("selected", ModStrings.Selected);
                Assert.Equal("3 right, 2 up", Tangledeeper.Gameplay.GridDirection.Offset(3, 2));
            } finally {
                ModStrings.LanguageOverride = null;
            }
        }

        [Fact]
        public void SpanishReordersAComposedPhrase() {
            ModStrings.LanguageOverride = "es_spain";
            try {
                Assert.Equal("habilidades de Bandido", ModStrings.JobAbilitiesRow("Bandido"));
            } finally {
                ModStrings.LanguageOverride = null;
            }
        }

        // The set of placeholder indices in a template, e.g. "{0}{1}".
        private static string Placeholders(string template) {
            return string.Concat(Regex.Matches(template, @"\{(\d+)\}").Cast<Match>()
                .Select(m => m.Groups[1].Value).Distinct().OrderBy(v => v));
        }

        // Speak every public member of ModStrings in a language; returns key -> English text/template
        // for every phrase looked up.
        private static Dictionary<string, string> Sweep(string language) {
            ModStrings.LanguageOverride = language;
            ModStrings.KeysSeen = new Dictionary<string, string>();
            try {
                const BindingFlags flags = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;
                foreach (PropertyInfo p in typeof(ModStrings).GetProperties(flags)) {
                    if (p.Name == nameof(ModStrings.Language)) {
                        continue;
                    }
                    AssertSpoken(p.Name, (string)p.GetValue(null));
                }
                foreach (MethodInfo m in typeof(ModStrings).GetMethods(flags)) {
                    if (m.IsSpecialName || m.ReturnType != typeof(string) || NotLooked.Contains(m.Name)) {
                        continue;
                    }
                    foreach (object[] args in Arguments(m.GetParameters())) {
                        AssertSpoken(m.Name, (string)m.Invoke(null, args));
                    }
                }
                return ModStrings.KeysSeen;
            } finally {
                ModStrings.LanguageOverride = null;
                ModStrings.KeysSeen = null;
            }
        }

        private static void AssertSpoken(string member, string text) {
            Assert.False(string.IsNullOrWhiteSpace(text), member + " spoke nothing");
        }

        // Every combination of sample values for the parameters.
        private static IEnumerable<object[]> Arguments(ParameterInfo[] parameters) {
            IEnumerable<object[]> combos = new[] { new object[0] };
            foreach (ParameterInfo p in parameters) {
                object[] samples = Samples(p.ParameterType);
                combos = combos.SelectMany(c => samples.Select(s => c.Concat(new[] { s }).ToArray())).ToList();
            }
            return combos;
        }

        private static object[] Samples(Type type) {
            if (type == typeof(int)) {
                return new object[] { 1, 2 };
            }
            if (type == typeof(bool)) {
                return new object[] { true, false };
            }
            if (type == typeof(string)) {
                return new object[] { "Name" };
            }
            throw new NotSupportedException("No sample for a " + type.Name + " parameter");
        }
    }
}
