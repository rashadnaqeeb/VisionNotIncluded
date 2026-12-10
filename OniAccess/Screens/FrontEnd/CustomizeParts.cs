using System;
using System.Text;
using Database;
using Klei.CustomSettings;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// The parts of the destination screen besides the destination itself: the
	/// game's settings panel (Customize), and the Scramble DLCs and Story Traits
	/// tabs, one at a time as the game shows them.
	///
	/// The game redraws a row a frame after it is changed (its panel refreshes
	/// on its next update), so a value spoken in answer to a key is read from
	/// the game's settings, which change at once, with the same function the
	/// row uses to draw itself. A check box is read as the game shows it and
	/// spoken when it changes.
	/// </summary>
	internal static class CustomizeParts {
		internal static void Build(GraphBuilder b, ColonyDestinationSelectScreen view, int tab, object stopKey) {
			b.BeginStop(stopKey);
			switch (tab) {
				case 3:
					b.PushContext(STRINGS.UI.FRONTEND.COLONYDESTINATIONSCREEN.MIXING_SETTINGS_HEADER);
					int before = b.NodeCount;
					Mixing(b, view.mixingPanel);
					if (b.NodeCount == before)
						b.Line("mixing.none", () => STRINGS.UI.FRONTEND.COLONYDESTINATIONSCREEN.MIXING_NO_OPTIONS);
					break;
				default:
					b.PushContext(STRINGS.UI.FRONTEND.COLONYDESTINATIONSCREEN.STORY_TRAITS_HEADER);
					Stories(b, view);
					break;
			}
			b.PopContext();
		}

		// ---- Settings ----

		/// <summary>The game's settings panel, opened by Customize.</summary>
		internal static void Settings(GraphBuilder b, ColonyDestinationSelectScreen view, object stopKey) {
			b.BeginStop(stopKey);
			b.PushContext(STRINGS.UI.FRONTEND.NEWGAMESETTINGS.HEADER);
			SettingsRows(b, view.newGameSettingsPanel);
			b.PopContext();
		}

		private static void SettingsRows(GraphBuilder b, NewGameSettingsPanel panel) {
			foreach (var widget in panel.widgets) {
				if (!Press.Shown(widget)) continue;
				switch (widget) {
					case CustomGameSettingListWidget list:
						ListRow(b, list);
						break;
					case CustomGameSettingToggleWidget toggle:
						ToggleRow(b, toggle);
						break;
					case CustomGameSettingSeed seed:
						SeedRow(b, seed);
						break;
				}
			}
		}

		// A row's name as the game shows it; before the row has been laid out, the setting's own name.
		private static string RowName(LocText label, SettingConfig config) {
			string name = Spoken.Text(label);
			if (!Spoken.IsBlank(name)) return name;
			if (!string.IsNullOrEmpty(config.label)) return config.label;
			return string.IsNullOrEmpty(config.id) ? (string)STRINGS.ONIACCESS.INFO.SETTING : config.id;
		}

		// "Label, value". Left and Right press the row's own arrows; at an end
		// the game refuses and the same value is said again. The game marks a
		// setting this asteroid does not support as not available.
		private static void ListRow(GraphBuilder b, CustomGameSettingListWidget row) {
			Func<bool> available = () => row.config.IsAvailableForCluster(CustomGameSettings.Instance.GetCurrentClusterLayout());
			Func<string> value = () => available() ? row.getCallback(row.config).label : (string)STRINGS.UI.FRONTEND.CUSTOMGAMESETTINGSSCREEN.SETTINGS.UNAVAILABLE.NAME;
			Func<string> valueTip = () => available() ? row.getCallback(row.config).tooltip : (string)STRINGS.UI.FRONTEND.CUSTOMGAMESETTINGSSCREEN.SETTINGS.UNAVAILABLE.TOOLTIP;
			var node = Cycler(() => RowName(row.Label, row.config), value, valueTip, () => Spoken.Tooltip(row.ToolTip),
				row.CycleLeft, row.CycleRight, available);
			b.AddItem(ControlNodes.Id(row), node);
		}

		// "Label, enabled" or "disabled", as the row's check box shows it. Enter presses the check box.
		private static void ToggleRow(GraphBuilder b, CustomGameSettingToggleWidget row) {
			var node = CheckBox(() => RowName(row.Label, row.config), row.Toggle, () => Spoken.Tooltip(row.ToggleToolTip),
				() => Spoken.Tooltip(row.ToolTip));
			b.AddItem(ControlNodes.Id(row), node);
		}

		// "Label, seed". Enter presses the row's randomize button and says the new seed.
		private static void SeedRow(GraphBuilder b, CustomGameSettingSeed row) {
			Func<string> label = () => {
				string name = Spoken.Text(row.Label);
				return Spoken.IsBlank(name) ? (string)STRINGS.ONIACCESS.PANELS.SEED : name;
			};
			var node = ControlNodes.Button(row.RandomizeButton, label).WithValue(() => row.Input.text);
			var refused = node.StateText;
			node.StateText = () => refused() ?? row.Input.text;
			b.AddItem(ControlNodes.Id(row), node);
		}

		// ---- Scramble DLCs ----

		// The game's sections (DLC content, asteroid remix, biome remix), each
		// under its title. A section whose content the player has folded, or
		// that says it has nothing to offer, is left out, and so is a row the
		// game locks for this asteroid.
		private static void Mixing(GraphBuilder b, MixingContentPanel panel) {
			var sections = panel.contentPanel.transform;
			for (int s = 0; s < sections.childCount; s++) {
				var section = sections.GetChild(s);
				if (!section.gameObject.activeSelf) continue;
				var content = section.Find("Content");
				// Not a section: the padding between sections, and the warning the
				// game shows over them, which is read as it is.
				if (content == null) {
					b.Line(section);
					continue;
				}
				if (!content.gameObject.activeSelf) continue;
				var grid = content.Find("Grid");
				int shown = 0;
				for (int i = 0; i < grid.childCount; i++)
					if (grid.GetChild(i).gameObject.activeSelf) shown++;
				if (shown == 0 && content.Find("LabelNoOptions").gameObject.activeSelf) continue;

				b.PushContext(SectionTitle(section.Find("Title").Find("Title Text").GetComponent<LocText>()));
				for (int i = 0; i < grid.childCount; i++) {
					var row = grid.GetChild(i).GetComponent<CustomGameSettingWidget>();
					if (row == null || !row.gameObject.activeSelf) continue;
					var checkbox = row.transform.Find("Checkbox");
					if (checkbox != null) {
						if (!checkbox.Find("OverlayDisabled").gameObject.activeSelf) DlcRow(b, row, checkbox.GetComponent<MultiToggle>());
						continue;
					}
					var cycler = row.transform.Find("Cycler");
					if (cycler != null && !cycler.Find("OverlayDisabled").gameObject.activeSelf) MixingRow(b, row, cycler);
				}
				b.PopContext();
			}
		}

		// The game writes a section's title with SetText, which leaves the
		// prefab's placeholder in the label's text until it is laid out.
		private static string SectionTitle(LocText title) {
			string text = Spoken.Text(title);
			if (!Spoken.IsBlank(text) && !text.StartsWith("_")) return text;
			return Strings.Get(new StringKey(title.key));
		}

		private static Func<string> RowLabel(CustomGameSettingWidget row) {
			var label = row.transform.Find("Label").GetComponent<LocText>();
			return () => Spoken.Text(label);
		}

		// A DLC to remix in: "name, enabled" or "disabled". Enter presses its check box.
		private static void DlcRow(GraphBuilder b, CustomGameSettingWidget row, MultiToggle checkbox) {
			var labelTip = row.transform.Find("Label").GetComponent<ToolTip>();
			b.AddItem(ControlNodes.Id(row), CheckBox(RowLabel(row), checkbox, () => Spoken.Tooltip(checkbox.GetComponent<ToolTip>()),
				() => Spoken.Tooltip(labelTip)));
		}

		// An asteroid or biome remix: "name, value". Left and Right press the row's arrows.
		private static void MixingRow(GraphBuilder b, CustomGameSettingWidget row, Transform cycler) {
			// The game names each row after the setting it shows (MixingContentPanel.Add*Widget).
			var config = CustomGameSettings.Instance.MixingSettings[row.gameObject.name];
			Func<SettingLevel> level = () => CustomGameSettings.Instance.GetCurrentMixingSettingLevel(config);
			var labelTip = row.transform.Find("Label").GetComponent<ToolTip>();
			var node = Cycler(RowLabel(row), () => level().label, () => level().tooltip, () => Spoken.Tooltip(labelTip),
				cycler.Find("Arrow_Left").GetComponent<KButton>(), cycler.Find("Arrow_Right").GetComponent<KButton>(), null);
			b.AddItem(ControlNodes.Id(row), node);
		}

		// ---- Story Traits ----

		// The story shuffle button where the game shows it, then one row per
		// story in the game's order: "name, present" or "not present", and the
		// story's description. The row's label is empty when read, so the name
		// is the story's own. Enter presses the row's check box.
		private static void Stories(GraphBuilder b, ColonyDestinationSelectScreen view) {
			b.Button(view.storyTraitShuffleButton);
			var rows = view.storyContentPanel.storyRows;
			foreach (var story in Db.Get().Stories.resources) {
				if (!rows.TryGetValue(story.Id, out var row) || !row.activeSelf) continue;
				var s = story;
				var checkbox = row.GetComponent<HierarchyReferences>().GetReference<MultiToggle>("checkbox");
				var node = GraphNodes.Switch(() => Strings.Get(s.StoryTrait.name), () => StoryState(s), () => Press.Click(checkbox))
					.WithTooltip(() => StoryDescription(s));
				node.Target = checkbox;
				b.AddItem(ControlId.Referenced(row, s.Id), node);
			}
		}

		private static string StoryState(Story story) =>
			CustomGameSettings.Instance.GetCurrentStoryTraitSetting(story.Id).id == "Guaranteed"
				? (string)STRINGS.ONIACCESS.STATES.GUARANTEED : (string)STRINGS.ONIACCESS.STATES.FORBIDDEN;

		// The short description on the base game alone, as the game shows it there.
		private static string StoryDescription(Story story) =>
			DlcManager.IsPureVanilla() ? Strings.Get(story.StoryTrait.description + "_SHORT") : Strings.Get(story.StoryTrait.description);

		// ---- the rows ----

		// A row of values stepped with two arrow buttons: "label, value", and
		// after a step "value, what the value means". A press on an arrow the
		// game has disabled at an end is refused by the game.
		private static NodeVtable Cycler(Func<string> label, Func<string> value, Func<string> valueTip, Func<string> rowTip,
			KButton left, KButton right, Func<bool> enabled) {
			var node = GraphNodes.Picker(label, value, sign => Press.Click(sign > 0 ? right : left), enabled);
			node.StateText = () => enabled != null && !enabled() ? GraphNodes.Unavailable() : Join(", ", value(), valueTip());
			node.Target = right;
			return node.WithTooltip(() => Sentences(valueTip(), rowTip()));
		}

		// A check box the game redraws a frame after the press: "label, enabled"
		// or "disabled" as it shows it, with the tooltip for that state and the
		// row's own. After Enter the answer waits for the game to show the new
		// state (see Settling), then says "label, state, the state's tooltip".
		private static NodeVtable CheckBox(Func<string> label, MultiToggle checkbox, Func<string> stateTip, Func<string> rowTip) {
			Func<string> state = () => checkbox.CurrentState == 1 ? (string)STRINGS.ONIACCESS.STATES.ENABLED : (string)STRINGS.ONIACCESS.STATES.DISABLED;
			var node = new NodeVtable {
				ControlType = ControlTypes.Toggle,
				Announcements = new System.Collections.Generic.List<NodeAnnouncement> {
					GraphNodes.LabelPart(label),
					// Not live: the answer to Enter says it, with more.
					GraphNodes.ValuePart(state, live: false),
				},
				SearchText = label,
				OnActivate = () => {
					Settling.Await(checkbox, () => Join(", ", label(), state(), stateTip()));
					Press.Click(checkbox);
				},
				Target = checkbox,
			};
			return node.WithTooltip(() => Sentences(stateTip(), rowTip()));
		}

		/// <summary>
		/// The answer to Enter on a check box the game redraws on its next update:
		/// said once the check box shows a new state, or after a few frames with
		/// the state it shows then (the game kept it). Ticked by the destination
		/// screen while it has the focus.
		/// </summary>
		internal static class Settling {
			private const int MaxFrames = 10;
			private static MultiToggle _checkbox;
			private static int _from;
			private static int _frames;
			private static Func<string> _answer;

			public static void Await(MultiToggle checkbox, Func<string> answer) {
				_checkbox = checkbox;
				_from = checkbox.CurrentState;
				_frames = 0;
				_answer = answer;
			}

			public static void Tick() {
				if (_answer == null) return;
				if (_checkbox == null) { // the panel went away
					Clear();
					return;
				}
				if (_checkbox.CurrentState == _from && ++_frames < MaxFrames) return;
				var answer = _answer;
				Clear();
				Tts.Speak(answer(), SpeechKind.KeyAnswer);
			}

			public static void Clear() {
				_checkbox = null;
				_answer = null;
			}
		}

		// Texts as sentences, the blank ones left out.
		private static string Sentences(params string[] parts) => Join(". ", parts);

		private static string Join(string separator, params string[] parts) {
			var sb = new StringBuilder();
			foreach (string part in parts) {
				if (Spoken.IsBlank(part)) continue;
				if (sb.Length > 0) sb.Append(separator);
				sb.Append(part);
			}
			return sb.ToString();
		}
	}
}
