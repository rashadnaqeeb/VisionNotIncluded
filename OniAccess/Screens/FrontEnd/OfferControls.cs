using System;
using System.Collections.Generic;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using OniAccess.Util;
using UnityEngine;

namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// What the duplicant selection and the Printing Pod share beyond the
	/// lines of an offer: the offers in the order the game shows them, a
	/// button's name, and the answer a press gives.
	/// </summary>
	internal static class OfferControls {
		/// <summary>The containers in the order the game shows them. The
		/// Printing Pod puts its care packages at random places among the
		/// duplicants, so the game's list is not that order.</summary>
		public static List<ITelepadDeliverableContainer> Ordered(List<ITelepadDeliverableContainer> containers) {
			var shown = new List<ITelepadDeliverableContainer>(containers);
			shown.Sort((x, y) => x.GetGameObject().transform.GetSiblingIndex().CompareTo(y.GetGameObject().transform.GetSiblingIndex()));
			return shown;
		}

		/// <summary>The text a button shows, or the game's name for it where it
		/// shows none (a picture).</summary>
		public static Func<string> NameOr(Component button, Func<string> fallback) => () => {
			string text = Spoken.Texts(button);
			return Spoken.IsBlank(text) ? fallback() : text;
		};

		/// <summary>Speak <paramref name="answer"/> after a press of the node, as
		/// the answer to the key, unless the press was refused.</summary>
		public static NodeVtable Answer(this NodeVtable node, Func<string> answer) {
			var own = node.StateText;
			node.StateText = () => own?.Invoke() ?? answer();
			return node;
		}
	}

	/// <summary>
	/// A filter of the duplicant selection (interest, species) as a picker:
	/// Left and Right choose the previous or next entry of the game's own
	/// <c>DropDown</c>, going round, by opening its list and clicking the row,
	/// as the mouse does. The game then rerolls the duplicant, so the answer is
	/// the new choice followed by the new duplicant's name and interests.
	/// </summary>
	internal static class FilterPicker {
		/// <summary>"Interest filter, Mining" or "Interest filter, Any".</summary>
		public static void Interest(GraphBuilder b, CharacterContainer c) =>
			Add(b, c, c.archetypeDropDown, () => STRINGS.ONIACCESS.INFO.INTEREST_FILTER,
				() => string.IsNullOrEmpty(c.guaranteedAptitudeID)
					? (string)STRINGS.ONIACCESS.STATES.ANY
					: Db.Get().SkillGroups.Get(c.guaranteedAptitudeID).Name,
				option => option == null
					? string.IsNullOrEmpty(c.guaranteedAptitudeID)
					: option is Database.SkillGroup group && group.Id == c.guaranteedAptitudeID);

		/// <summary>"Species: Bionic Duplicant", with the Bionic Booster Pack.</summary>
		public static void Species(GraphBuilder b, CharacterContainer c) =>
			Add(b, c, c.modelDropDown, () => ((string)global::STRINGS.DUPLICANTS.MODELTITLE).Trim(),
				() => c.permittedModels.Count > 1 ? (string)global::STRINGS.UI.CHARACTERCONTAINER_ALL_MODELS
					: c.permittedModels[0] == GameTags.Minions.Models.Bionic ? (string)global::STRINGS.DUPLICANTS.MODEL.BIONIC.NAME
					: (string)global::STRINGS.DUPLICANTS.MODEL.STANDARD.NAME,
				option => option == null
					? c.permittedModels.Count > 1
					: option is CharacterContainer.MinionModelOption model && model.permittedModels.Count == 1
						&& c.permittedModels.Count == 1 && model.permittedModels[0] == c.permittedModels[0]);

		// The game hides the filters where it offers no reroll.
		private static void Add(GraphBuilder b, CharacterContainer c, DropDown dropdown, Func<string> label,
			Func<string> value, Func<IListableOption, bool> chosen) {
			if (!Press.Shown(dropdown.openButton)) return;
			var node = GraphNodes.Picker(label, value, sign => Step(dropdown, chosen, sign), () => Press.Enabled(dropdown.openButton));
			node.Target = dropdown.openButton;
			var own = node.StateText;
			node.StateText = () => Press.Enabled(dropdown.openButton)
				? own() + ", " + CharacterReader.NameAndInterests(c)
				: own();
			b.AddItem(ControlNodes.Id(dropdown), node);
		}

		private static readonly List<DropDownEntry> _rows = new List<DropDownEntry>();

		private static void Step(DropDown dropdown, Func<IListableOption, bool> chosen, int sign) {
			if (!Press.Enabled(dropdown.openButton)) {
				Press.Click(dropdown.openButton); // the button's own refusal
				return;
			}
			// The game builds its rows the first time the list opens, and shows
			// them only while it is open.
			if (!dropdown.open) Press.Click(dropdown.openButton);
			_rows.Clear();
			var list = dropdown.contentContainer;
			for (int i = 0; i < list.childCount; i++) {
				var entry = list.GetChild(i).GetComponent<DropDownEntry>();
				if (entry != null && Press.Shown(entry.button)) _rows.Add(entry);
			}
			if (_rows.Count == 0) {
				Log.Error("The duplicant filter '" + dropdown.name + "' opened with no rows: the filter cannot be changed");
				if (dropdown.open) Press.Click(dropdown.openButton);
				return;
			}
			int at = _rows.FindIndex(row => chosen((IListableOption)row.entryData));
			if (at < 0) {
				Log.Error("The duplicant filter '" + dropdown.name + "' shows no row for its current choice: stepping from its first row");
				at = 0;
			}
			var next = _rows[(at + sign + _rows.Count) % _rows.Count];
			_rows.Clear();
			// The row's click makes the game's choice, closes the list and rerolls the duplicant.
			Press.Click(next.button);
		}
	}

	/// <summary>
	/// Renaming a duplicant on offer through its title bar, as the mouse does.
	/// The title's edit button turns the name into its input field at the end
	/// of the frame (<c>EditableTitleBar.PreToggleNameEditingRoutine</c>); the
	/// random name button, which the game shows only while the name is being
	/// edited, puts a new name in at once and opens the field again, filled
	/// with the name and holding the keyboard. Rename types there; when the edit ends,
	/// focus is back on the line it started from, which says the name. Shuffle
	/// name ends the game's edit at once, keeping the new name, and says it.
	/// </summary>
	internal static class CharacterNaming {
		public static void Rename(CharacterContainer c, Screen screen) {
			var bar = c.characterNameTitle;
			if (!Press.Enabled(bar.editNameButton)) {
				Press.Click(bar.editNameButton); // the button's own refusal
				return;
			}
			// A title already showing its field: the edit button would put the
			// field away again. It is typed into as it is.
			if (bar.inputField.gameObject.activeInHierarchy) {
				Begin(c, screen);
				return;
			}
			WhenEditing(bar, screen, () => Begin(c, screen));
			Press.Click(bar.editNameButton);
		}

		public static void Shuffle(CharacterContainer c, Screen screen) {
			var bar = c.characterNameTitle;
			if (Press.Shown(bar.randomNameButton)) {
				ShuffleNow(c);
				return;
			}
			if (!Press.Enabled(bar.editNameButton)) {
				Press.Click(bar.editNameButton);
				return;
			}
			// The edit button first, which shows the random name button.
			WhenEditing(bar, screen, () => ShuffleNow(c));
			Press.Click(bar.editNameButton);
		}

		// The random name button: the game shows the new name and opens its name
		// field again. The edit is ended as Enter ends it, keeping the new name,
		// so the player stays on the line; the line's value is the name, which
		// the navigator says as the answer to the press when it changes.
		private static void ShuffleNow(CharacterContainer c) {
			var bar = c.characterNameTitle;
			Press.Click(bar.randomNameButton);
			if (bar.inputField.gameObject.activeInHierarchy) Set.Text(bar.inputField, bar.inputField.text);
		}

		// What to do once the title bar has opened its name field: the edit
		// button opens it at the end of the frame. Watched from the screen's
		// update (Tick), not by a listener on the game's title bar.
		private static EditableTitleBar _bar;
		private static System.Action _then;
		private static int _frames;
		private const int MaxFrames = 10;

		private static void WhenEditing(EditableTitleBar bar, Screen screen, System.Action then) {
			_bar = bar;
			_then = then;
			_frames = 0;
		}

		/// <summary>From the duplicant selection screen's update, while it has the keyboard.</summary>
		public static void Tick() {
			if (_then == null) return;
			if (_bar == null) { // the container went away
				Reset();
				return;
			}
			if (_bar.inputField.gameObject.activeInHierarchy) {
				var then = _then;
				Reset();
				then();
				return;
			}
			if (++_frames < MaxFrames) return;
			// The game ignores its edit button for a few frames after an edit ends
			// (EditableTitleBar.PostOnEndEditRoutine).
			Reset();
			Press.Refused();
			Log.Warn("The duplicant's name field did not open after its edit button was pressed");
		}

		public static void Reset() {
			_bar = null;
			_then = null;
		}

		private static void Begin(CharacterContainer c, Screen screen) {
			if (!TextEdit.Begin(c.characterNameTitle.inputField))
				Log.Error("The duplicant's name field has the keyboard but its edit could not be started");
		}
	}
}
