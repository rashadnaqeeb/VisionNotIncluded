using System;
using System.Collections.Generic;
using OniAccess.Events;

namespace OniAccess.Tests {
	/// <summary>A settings layer for the event tests: it remembers the categories made, in order,
	/// and holds each switch's value so a test can flip it.</summary>
	internal sealed class FakeEventSettings: IEventSettings {
		public readonly List<string> Categories = new List<string>();
		public readonly Dictionary<string, string> Labels = new Dictionary<string, string>();
		public readonly Dictionary<string, int> Order = new Dictionary<string, int>();
		public readonly Dictionary<string, bool> Values = new Dictionary<string, bool>();

		public void EnsureCategory(string path, Func<string> label, int sortPriority) {
			if (Categories.Contains(path)) return;
			Categories.Add(path);
			Labels[path] = label();
			Order[path] = sortPriority;
		}

		public Func<bool> AddBool(string categoryPath, string key, Func<string> label, bool defaultValue) {
			if (!Categories.Contains(categoryPath)) throw new InvalidOperationException("no category " + categoryPath);
			string path = categoryPath + "." + key;
			Labels[path] = label();
			Values[path] = defaultValue;
			return () => Values[path];
		}
	}

	internal static class EventTestKit {
		public static readonly EventGroup Colony = new EventGroup("colony", () => "Colony", 1);
		public static readonly EventGroup Duplicants = new EventGroup("duplicants", () => "Duplicants", 2);

		public static EventDef Def(string key, EventGroup group = null, bool defaultOn = true, int priority = 0, double repeatSeconds = 0)
			=> new EventDef(key, group ?? Colony, () => key, defaultOn, priority, repeatSeconds);

		/// <summary>The shim's Assert.Equal takes one type for both sides; this compares a list with
		/// the lines expected of it.</summary>
		public static void AssertLines(IEnumerable<string> actual, params string[] expected)
			=> Xunit.Assert.Equal<IEnumerable<string>>(expected, actual);
	}
}
