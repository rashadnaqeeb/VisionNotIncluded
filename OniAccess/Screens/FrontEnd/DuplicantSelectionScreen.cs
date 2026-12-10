using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// The duplicant selection of a new colony (<c>MinionSelectScreen</c>).
	/// The first part holds the colony's name, its shuffle button, Embark and
	/// Back; then one part per duplicant slot, headed "Slot 1" and so on, with
	/// the duplicant's lines, its name buttons, the interest and species
	/// filters and Reroll.
	///
	/// The game never puts this screen on its screen stack: its <c>OnSpawn</c>
	/// skips <c>KScreen</c>'s, which is what would push it. Its duplicant
	/// containers are there (not modal, so the screen manager neither covers
	/// them nor stands this screen aside for them), and the game keeps every
	/// live container in one list, each knowing its screen. Escape on a
	/// duplicant's part goes back to the colony's part; on the colony's part
	/// it is the game's (a container takes it and asks the screen to stop any
	/// name edit, which is all the game does with it here).
	/// </summary>
	internal sealed class DuplicantSelectionScreen: Screen {
		public override string Key => "MinionSelectScreen";

		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.MINION_SELECT;

		private const string ColonyStop = "colony";

		// Escape on a duplicant's part goes back to the colony's part and reads
		// its first line; on the colony's part it is the game's, which only ends
		// a name edit.
		public override bool BackGoesToGame => Equals(Navigation.FocusedStop, ColonyStop);

		public override System.Collections.Generic.IEnumerable<ElementAction> GetActions() {
			var view = Live();
			if (view == null || Equals(Navigation.FocusedStop, ColonyStop)) yield break;
			var name = view.GetComponent<BaseNaming>().inputField;
			yield return new ElementAction(ActionIds.Back, () => Navigation.FocusNode(ControlNodes.Id(name), byKey: true));
		}

		/// <summary>The game's live screen, found through its containers. Null when there is none.</summary>
		private static MinionSelectScreen Live() {
			var containers = CharacterContainer.containers;
			if (containers == null) return null; // no container has been made yet
			foreach (var container in containers)
				if (container != null && container.controller is MinionSelectScreen screen && screen != null) return screen;
			return null;
		}

		public override void OnUpdate() {
			base.OnUpdate();
			CharacterNaming.Tick();
		}

		public override void OnPop() {
			base.OnPop();
			CharacterNaming.Reset();
		}

		public override bool IsActive() {
			var view = Live();
			return view != null && view.isActiveAndEnabled;
		}

		// Just under the game's screens of its own rank: the game sees nothing
		// of this screen, so any dialog it opens meanwhile is over it.
		public override int Layer {
			get {
				var view = Live();
				return view == null ? Layers.Game : Layers.Game + (int)view.GetSortKey() - 1;
			}
		}

		public override void Build(GraphBuilder b) {
			var view = Live();
			if (view == null) return;

			b.BeginStop(ColonyStop);
			// The game fills the name in when the naming component spawns, a moment after the screen shows.
			var naming = view.GetComponent<BaseNaming>();
			b.TextField(naming.inputField, () => STRINGS.ONIACCESS.PANELS.COLONY_NAME);
			b.Button(naming.shuffleBaseNameButton,
					OfferControls.NameOr(naming.shuffleBaseNameButton, () => STRINGS.ONIACCESS.PANELS.SHUFFLE_NAME))
				.WithoutTooltip()
				.Answer(() => STRINGS.ONIACCESS.PANELS.COLONY_NAME + ", " + naming.inputField.text);
			b.Button(view.proceedButton, OfferControls.NameOr(view.proceedButton, () => global::STRINGS.UI.IMMIGRANTSCREEN.EMBARK));
			b.Button(view.backButton, OfferControls.NameOr(view.backButton, () => global::STRINGS.UI.IMMIGRANTSCREEN.BACK));

			int slot = 0;
			foreach (var offer in OfferControls.Ordered(view.containers)) {
				var c = (CharacterContainer)offer;
				slot++;
				b.BeginStop(c);
				b.PushContext(string.Format(STRINGS.ONIACCESS.INFO.SLOT, slot));
				if (CharacterReader.Ready(c)) Slot(b, c);
				b.PopContext();
			}
		}

		private void Slot(GraphBuilder b, CharacterContainer c) {
			CharacterReader.DeclareName(b, c);

			// The name buttons of the title bar. The game shows its random name
			// button only while the name is being edited; Shuffle name presses
			// the edit button first.
			var edit = c.characterNameTitle.editNameButton;
			if (Press.Shown(edit)) {
				var rename = GraphNodes.Button(() => STRINGS.ONIACCESS.PANELS.RENAME,
					() => CharacterNaming.Rename(c, this), () => Press.Enabled(edit));
				rename.Target = edit;
				// The name after Rename: when the edit ends, focus is back on this
				// line, and it says the name the player gave.
				rename.WithValue(() => CharacterReader.Name(c), live: false);
				b.AddItem(OfferIds.Of(c, "rename"), rename);
				// The duplicant's title bar has no random name button in every version of the game.
				if (c.characterNameTitle.randomNameButton != null) {
					var shuffle = GraphNodes.Button(() => STRINGS.ONIACCESS.PANELS.SHUFFLE_NAME,
						() => CharacterNaming.Shuffle(c, this), () => Press.Enabled(edit));
					shuffle.Target = edit;
					shuffle.WithValue(() => CharacterReader.Name(c), live: false);
					b.AddItem(OfferIds.Of(c, "shuffle_name"), shuffle);
				}
			}

			CharacterReader.DeclareDetails(b, c);

			FilterPicker.Interest(b, c);
			FilterPicker.Species(b, c);
			b.Button(c.reshuffleButton, OfferControls.NameOr(c.reshuffleButton, () => global::STRINGS.UI.IMMIGRANTSCREEN.SHUFFLE))
				.Answer(() => CharacterReader.NameAndInterests(c));
		}
	}
}
