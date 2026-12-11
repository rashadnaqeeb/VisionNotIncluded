#if DEBUG
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using OniAccess.UI.Graph;

namespace OniAccess.Dev {
	/// <summary>
	/// Measures what "a screen declares its contents fresh on every render"
	/// costs, on a long list built from live game data: one line per codex entry
	/// and sub-entry, each with a label read from the live entry, declared and
	/// rendered through the same builder and graph the navigator uses.
	///
	///   GET /measure?runs=N   (default 200) a flat list, then the same lines as
	///                         closed groups by codex category, where only the
	///                         headers are declared.
	/// The numbers are per render: the time to declare the screen and recover
	/// focus, and the managed memory one render allocates.
	/// </summary>
	internal static class RebuildMeter {
		public static string Run(string query) {
			var q = DevServer.Query(query);
			int runs = q.TryGetValue("runs", out string r) && int.TryParse(r, out int n) && n > 0 ? n : 200;
			var entries = CodexCache.entries;
			if (entries == null || entries.Count == 0)
				return "[not ready] the codex is not loaded yet; load a colony first\n";

			var sb = new StringBuilder();
			sb.Append("codex entries: ").Append(entries.Count).Append('\n');
			Measure(sb, "flat list, one line per entry and sub-entry", runs, () => Flat(entries));
			Measure(sb, "grouped by category, groups closed", runs, () => Grouped(entries, null));
			var open = new HashSet<ControlId>();
			Measure(sb, "grouped by category, every group open", runs, () => Grouped(entries, open), open);
			return sb.ToString();
		}

		private static GraphRender Flat(Dictionary<string, CodexEntry> entries) {
			var b = new GraphBuilder();
			b.BeginStop("codex");
			foreach (var pair in entries) {
				var entry = pair.Value;
				b.AddLabel(ControlId.Referenced(entry, pair.Key), () => entry.name);
				var subs = entry.subEntries;
				for (int i = 0; i < subs.Count; i++) {
					var sub = subs[i];
					b.AddLabel(ControlId.Referenced(sub, pair.Key + "/" + sub.id), () => sub.name);
				}
			}
			return b.Build();
		}

		private static GraphRender Grouped(Dictionary<string, CodexEntry> entries, HashSet<ControlId> open) {
			var b = new GraphBuilder(open ?? new HashSet<ControlId>());
			b.BeginStop("codex");
			// Group the entries by their category as the codex does.
			var byCategory = new Dictionary<string, List<KeyValuePair<string, CodexEntry>>>();
			foreach (var pair in entries) {
				string category = pair.Value.category ?? "";
				if (!byCategory.TryGetValue(category, out var list)) byCategory[category] = list = new List<KeyValuePair<string, CodexEntry>>();
				list.Add(pair);
			}
			foreach (var group in byCategory) {
				string category = group.Key;
				var id = ControlId.Structural("category:" + category);
				if (open != null) open.Add(id);
				b.BeginGroup(id, new NodeVtable {
					Announcements = new[] { new NodeAnnouncement(() => category, kind: AnnouncementKinds.Label) },
				});
				if (b.IsOpen(id)) {
					foreach (var pair in group.Value) {
						var entry = pair.Value;
						b.AddLabel(ControlId.Referenced(entry, pair.Key), () => entry.name);
					}
				}
				b.EndGroup();
			}
			return b.Build();
		}

		private static void Measure(StringBuilder sb, string what, int runs, Func<GraphRender> build, HashSet<ControlId> openGroups = null) {
			var state = new GraphState();
			if (openGroups != null)
				foreach (var id in openGroups) state.OpenGroups.Add(id);
			var graph = new KeyGraph(build, state);
			// Warm up: the first renders compile the code and place the cursor.
			for (int i = 0; i < 5; i++) graph.Rerender();
			int nodes = graph.Current == null ? 0 : graph.Current.Order.Count;

			var times = new double[runs];
			GC.Collect();
			int collections = GC.CollectionCount(0);
			long before = GC.GetTotalMemory(false);
			var timer = new Stopwatch();
			for (int i = 0; i < runs; i++) {
				timer.Restart();
				graph.Rerender();
				timer.Stop();
				times[i] = timer.Elapsed.TotalMilliseconds;
			}
			long after = GC.GetTotalMemory(false);
			bool collected = GC.CollectionCount(0) != collections;

			// What arriving on the last line would speak: the label is read live here.
			timer.Restart();
			string spoken = graph.Current == null || nodes == 0 ? "" : GraphAnnouncer.ComposeFull(graph.Current.Order[nodes - 1]);
			timer.Stop();

			Array.Sort(times);
			double sum = 0;
			foreach (double t in times) sum += t;
			sb.Append(what).Append(":\n");
			sb.Append("  lines declared: ").Append(nodes).Append('\n');
			sb.Append("  ms per render: mean ").Append((sum / runs).ToString("0.000"))
				.Append(", median ").Append(times[runs / 2].ToString("0.000"))
				.Append(", worst ").Append(times[runs - 1].ToString("0.000")).Append(" (").Append(runs).Append(" renders)\n");
			sb.Append("  memory per render: ");
			if (collected) sb.Append("not measured, a collection ran during the loop\n");
			else sb.Append(((after - before) / (double)runs / 1024.0).ToString("0.0")).Append(" KB\n");
			sb.Append("  composing one line's speech: ").Append(timer.Elapsed.TotalMilliseconds.ToString("0.000")).Append(" ms (\"").Append(spoken).Append("\")\n");
		}
	}
}
#endif
