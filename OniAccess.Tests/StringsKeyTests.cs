using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Xunit;

namespace OniAccess.Tests {
	/// <summary>
	/// Translations are matched to the mod's strings by key alone, so a key
	/// that moves, is renamed or changes its English loses its translation in
	/// every language without a trace. strings_template.pot at the repo root is
	/// the template the game generated from the last release; every key in it
	/// must still be in the code with the same English, or be listed in
	/// strings-removed.txt with a reason. Keys that exist only in the code are
	/// new strings and are allowed.
	/// </summary>
	public class StringsKeyTests {
		private const string TemplateName = "strings_template.pot";
		private static readonly string RemovedListPath = Path.Combine("OniAccess.Tests", "strings-removed.txt");

		[Fact]
		public void EveryTemplateKeyIsInCodeUnchangedOrListedAsRemoved() {
			string root = RepoRoot();
			var template = ParseTemplate(File.ReadAllLines(Path.Combine(root, TemplateName), Encoding.UTF8));
			var removed = ParseRemovedList(File.ReadAllLines(Path.Combine(root, RemovedListPath), Encoding.UTF8));
			var code = TemplateStrings(typeof(STRINGS.ONIACCESS));

			Assert.NotEmpty(template);
			var problems = Check(template, code, removed.Keys);
			Assert.True(problems.Count == 0,
				problems.Count + " problem(s) between " + TemplateName + ", the code and " + RemovedListPath + ":\n"
				+ string.Join("\n", problems));
		}

		// The game gives every LocString a key, but writes only the public
		// static ones in public classes to the template, so any other kind can
		// never be translated.
		[Fact]
		public void EveryLocStringReachesTheTemplate() {
			var inTemplate = TemplateStrings(typeof(STRINGS.ONIACCESS));
			var unreachable = AllLocStringKeys(typeof(STRINGS.ONIACCESS)).Where(k => !inTemplate.ContainsKey(k)).ToList();
			Assert.True(unreachable.Count == 0,
				"LocStrings that are not public static with a value, in public classes:\n" + string.Join("\n", unreachable));
		}

		[Fact]
		public void TemplateParserJoinsContinuationLinesAndUnescapes() {
			var template = ParseTemplate(new[] {
				"msgid \"\"",
				"msgstr \"\"",
				"\"Application: Oxygen Not Included\"",
				"",
				"#. STRINGS.X.ONE",
				"msgctxt \"STRINGS.X.ONE\"",
				"msgid \"say \\\"hi\\\"\\nback\\\\slash\"",
				"msgstr \"\"",
				"",
				"#. STRINGS.X.TWO",
				"msgctxt \"STRINGS.X.TWO\"\r",
				"msgid \"\"\r",
				"\"first \"\r",
				"\"second\"\r",
				"msgstr \"\"\r",
				"\"ignored\"\r",
				"\r",
			});
			Assert.Equal(2, template.Count);
			Assert.Equal("say \"hi\"\nback\\slash", template["STRINGS.X.ONE"]);
			Assert.Equal("first second", template["STRINGS.X.TWO"]);
		}

		[Fact]
		public void CheckReportsMissingAndChangedKeysButNotNewOnes() {
			var template = Strings("K.GONE", "gone", "K.CHANGED", "old words", "K.SAME", "same");
			var code = Strings("K.CHANGED", "new words", "K.SAME", "same", "K.NEW", "new");
			var problems = Check(template, code, new string[0]);
			Assert.Equal(2, problems.Count);
			Assert.StartsWith("K.CHANGED: the English changed", problems[0]);
			Assert.StartsWith("K.GONE: missing in the code", problems[1]);
		}

		[Fact]
		public void RemovedListExcusesAKeyAndStaleLinesFail() {
			var template = Strings("K.GONE", "gone", "K.CHANGED", "old words", "K.SAME", "same");
			var code = Strings("K.CHANGED", "new words", "K.SAME", "same");
			Assert.Empty(Check(template, code, new[] { "K.GONE", "K.CHANGED" }));

			var problems = Check(template, code, new[] { "K.GONE", "K.CHANGED", "K.SAME", "K.TYPO" });
			Assert.Equal(2, problems.Count);
			Assert.StartsWith("K.SAME: listed in", problems[0]);
			Assert.StartsWith("K.TYPO: listed in", problems[1]);
		}

		// The game's template writer replaces typographic quotes and the
		// ellipsis character, so the template's English is not always the
		// code's, character for character.
		[Fact]
		public void CheckComparesEnglishAsTheGameWritesIt() {
			var template = Strings("K.A", "don't \"stop\"...");
			var code = Strings("K.A", "don’t “stop”…");
			Assert.Empty(Check(template, code, new string[0]));
		}

		[Fact]
		public void RemovedListNeedsAKeyATabAndAReason() {
			var removed = ParseRemovedList(new[] { "# header", "", "K.A\tmerged into K.B", "K.C\tgone with its screen\r" });
			Assert.Equal(2, removed.Count);
			Assert.Equal("merged into K.B", removed["K.A"]);
			Assert.Equal("gone with its screen", removed["K.C"]);

			AssertFormatError(() => ParseRemovedList(new[] { "K.A" }));
			AssertFormatError(() => ParseRemovedList(new[] { "K.A\t " }));
			AssertFormatError(() => ParseRemovedList(new[] { "K.A\tone", "K.A\ttwo" }));
		}

		// The shim has no Assert.Throws.
		private static void AssertFormatError(System.Action parse) {
			try {
				parse();
			} catch (FormatException) {
				return;
			}
			Assert.True(false, "expected a FormatException");
		}

		private static Dictionary<string, string> Strings(params string[] keysAndEnglish) {
			var result = new Dictionary<string, string>(StringComparer.Ordinal);
			for (int i = 0; i < keysAndEnglish.Length; i += 2)
				result.Add(keysAndEnglish[i], keysAndEnglish[i + 1]);
			return result;
		}

		// ---- The check ----

		/// <summary>
		/// Every disagreement between the template, the code and the list of
		/// removed keys, one line each, ordered by key.
		/// </summary>
		internal static List<string> Check(IDictionary<string, string> template, IDictionary<string, string> code, ICollection<string> removed) {
			var listed = new HashSet<string>(removed, StringComparer.Ordinal);
			var problems = new List<string>();
			foreach (var entry in template) {
				bool present = code.TryGetValue(entry.Key, out string english);
				bool unchanged = present && AsTheTemplateWritesIt(english) == entry.Value;
				bool isListed = listed.Contains(entry.Key);
				if (unchanged && isListed)
					problems.Add(entry.Key + ": listed in " + RemovedListPath + ", but it is still in the code with the same English. Delete its line.");
				else if (!present && !isListed)
					problems.Add(entry.Key + ": missing in the code, so its translations are lost. Restore the key, or list it in "
						+ RemovedListPath + " with the reason.");
				else if (present && !unchanged && !isListed)
					problems.Add(entry.Key + ": the English changed, so its translations are blanked. Template: \"" + entry.Value
						+ "\". Code: \"" + english + "\". Restore the English, or list the key in " + RemovedListPath + " with the reason.");
			}
			foreach (string key in listed)
				if (!template.ContainsKey(key))
					problems.Add(key + ": listed in " + RemovedListPath + ", but it is not in " + TemplateName + ". Delete its line.");
			problems.Sort(StringComparer.Ordinal);
			return problems;
		}

		/// <summary>The lossy replacements of the game's Localization.WriteStringsTemplate.</summary>
		private static string AsTheTemplateWritesIt(string english) {
			return english
				.Replace("’", "'")
				.Replace("“", "\"")
				.Replace("”", "\"")
				.Replace("…", "...");
		}

		// ---- The code's strings ----

		/// <summary>
		/// Key and English of every LocString the game writes to the template,
		/// collected the way Localization.MakeRuntimeLocStringTree does: public
		/// static fields with a value, in public nested classes, keyed
		/// Namespace.Class.Class.FIELD.
		/// </summary>
		private static Dictionary<string, string> TemplateStrings(Type root) {
			var result = new Dictionary<string, string>(StringComparer.Ordinal);
			CollectTemplateStrings(root, root.Namespace + "." + root.Name, result);
			return result;
		}

		private static void CollectTemplateStrings(Type type, string path, Dictionary<string, string> result) {
			foreach (FieldInfo field in type.GetFields()) {
				if (field.FieldType != typeof(LocString) || !field.IsStatic) continue;
				var value = (LocString)field.GetValue(null);
				if (value != null) result.Add(path + "." + field.Name, value.text);
			}
			foreach (Type nested in type.GetNestedTypes())
				CollectTemplateStrings(nested, path + "." + nested.Name, result);
		}

		/// <summary>
		/// The key of every LocString field of any visibility, the set
		/// LocString.CreateLocStringKeys walks (which also meets, and refuses,
		/// instance fields).
		/// </summary>
		private static List<string> AllLocStringKeys(Type root) {
			var result = new List<string>();
			CollectAllLocStringKeys(root, root.Namespace + "." + root.Name, result);
			return result;
		}

		private static void CollectAllLocStringKeys(Type type, string path, List<string> result) {
			const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
			foreach (FieldInfo field in type.GetFields(all | BindingFlags.DeclaredOnly))
				if (field.FieldType == typeof(LocString)) result.Add(path + "." + field.Name);
			foreach (Type nested in type.GetNestedTypes(all))
				CollectAllLocStringKeys(nested, path + "." + nested.Name, result);
		}

		// ---- The files ----

		/// <summary>
		/// The first folder at or above the test assembly that holds the
		/// template, so the test does not depend on the working directory.
		/// </summary>
		private static string RepoRoot() {
			string start = Path.GetDirectoryName(typeof(StringsKeyTests).Assembly.Location);
			for (var dir = new DirectoryInfo(start); dir != null; dir = dir.Parent)
				if (File.Exists(Path.Combine(dir.FullName, TemplateName))) return dir.FullName;
			throw new FileNotFoundException("No " + TemplateName + " in " + start + " or any folder above it.");
		}

		/// <summary>
		/// Key (msgctxt) and English (msgid) of every entry of a .pot file.
		/// A field may continue on following quoted lines; the escapes are the
		/// three the game writes. The header entry, which has no msgctxt, is
		/// skipped.
		/// </summary>
		internal static Dictionary<string, string> ParseTemplate(string[] lines) {
			var result = new Dictionary<string, string>(StringComparer.Ordinal);
			var fields = new Dictionary<string, StringBuilder>();
			StringBuilder current = null;
			int entryLine = 0;

			void Flush() {
				if (fields.Count == 0) return;
				fields.TryGetValue("msgid", out StringBuilder msgid);
				if (fields.TryGetValue("msgctxt", out StringBuilder msgctxt)) {
					if (msgid == null) throw new FormatException("line " + entryLine + ": an entry with a msgctxt and no msgid");
					string key = Unescape(msgctxt.ToString());
					if (result.ContainsKey(key)) throw new FormatException("line " + entryLine + ": a second entry for " + key);
					result.Add(key, Unescape(msgid.ToString()));
				} else if (msgid == null || msgid.Length > 0) {
					throw new FormatException("line " + entryLine + ": an entry with no msgctxt that is not the header");
				}
				fields.Clear();
				current = null;
			}

			for (int i = 0; i < lines.Length; i++) {
				string line = lines[i].TrimEnd('\r');
				if (line.Length == 0) {
					Flush();
				} else if (line[0] == '#') {
					current = null;
				} else if (line[0] == '"') {
					if (current == null) throw new FormatException("line " + (i + 1) + ": a continuation line with no field before it");
					current.Append(Quoted(line, i));
				} else {
					int space = line.IndexOf(' ');
					string name = space < 0 ? line : line.Substring(0, space);
					if (name != "msgctxt" && name != "msgid" && name != "msgstr")
						throw new FormatException("line " + (i + 1) + ": not a .pot line: " + line);
					if (fields.ContainsKey(name)) throw new FormatException("line " + (i + 1) + ": a second " + name + " in one entry");
					if (fields.Count == 0) entryLine = i + 1;
					current = new StringBuilder(Quoted(line.Substring(name.Length).TrimStart(' '), i));
					fields.Add(name, current);
				}
			}
			Flush();
			return result;
		}

		private static string Quoted(string text, int lineIndex) {
			if (text.Length < 2 || text[0] != '"' || text[text.Length - 1] != '"')
				throw new FormatException("line " + (lineIndex + 1) + ": expected a quoted string, got: " + text);
			return text.Substring(1, text.Length - 2);
		}

		private static string Unescape(string escaped) {
			var result = new StringBuilder(escaped.Length);
			for (int i = 0; i < escaped.Length; i++) {
				char c = escaped[i];
				if (c != '\\') {
					result.Append(c);
					continue;
				}
				i++;
				if (i == escaped.Length) throw new FormatException("a backslash at the end of: " + escaped);
				switch (escaped[i]) {
					case '\\': result.Append('\\'); break;
					case '"': result.Append('"'); break;
					case 'n': result.Append('\n'); break;
					default: throw new FormatException("unknown escape \\" + escaped[i] + " in: " + escaped);
				}
			}
			return result.ToString();
		}

		/// <summary>Key and reason of every line of strings-removed.txt.</summary>
		internal static Dictionary<string, string> ParseRemovedList(string[] lines) {
			var result = new Dictionary<string, string>(StringComparer.Ordinal);
			for (int i = 0; i < lines.Length; i++) {
				string line = lines[i].TrimEnd('\r');
				if (line.Trim().Length == 0 || line[0] == '#') continue;
				int tab = line.IndexOf('\t');
				string key = tab < 0 ? "" : line.Substring(0, tab).Trim();
				string reason = tab < 0 ? "" : line.Substring(tab + 1).Trim();
				if (key.Length == 0 || reason.Length == 0)
					throw new FormatException(RemovedListPath + " line " + (i + 1) + ": expected a key, a tab and a reason, got: " + line);
				if (result.ContainsKey(key))
					throw new FormatException(RemovedListPath + " line " + (i + 1) + ": a second line for " + key);
				result.Add(key, reason);
			}
			return result;
		}
	}
}
