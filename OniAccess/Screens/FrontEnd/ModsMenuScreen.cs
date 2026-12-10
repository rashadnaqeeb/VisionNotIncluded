using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.FrontEnd {
	/// <summary>
	/// The game's mods screen: one line per mod the game lists, "title, Enabled"
	/// or "Disabled", over the entry's enabled toggle, with the mod's description
	/// as its tooltip; the mod's manage button after it ("Browse" or
	/// "Subscription"); then Toggle all, Workshop and Close.
	///
	/// The game destroys and makes every entry anew when Toggle all is pressed
	/// and when the mod list changes, so a mod's lines are known by the mod
	/// itself (its id and platform), not by the entry: focus stays on the mod.
	/// </summary>
	public sealed class ModsMenuScreen: GameScreen<ModsScreen> {
		public ModsMenuScreen(ModsScreen view) : base(view) { }

		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.MODS;

		protected override void Build(GraphBuilder b, ModsScreen view) {
			b.BeginStop("mods");
			// The entries the game shows now, in its order. Entries it has just
			// replaced are destroyed at the end of the frame and are not in this list.
			var mods = Global.Instance.modManager.mods;
			foreach (var shown in view.displayedMods) {
				var entry = shown.rect_transform.GetComponent<HierarchyReferences>();
				Mod(b, mods[shown.mod_index], entry);
			}
			b.Button(view.toggleAllButton);
			b.Button(view.workshopButton, () => Named(view.workshopButton, () => global::STRINGS.UI.FRONTEND.SCENARIOS_MENU.BUTTON_WORKSHOP));
			b.Button(view.closeButton, () => Named(view.closeButton, () => global::STRINGS.UI.TOOLTIPS.CLOSETOOLTIP));
		}

		private static void Mod(GraphBuilder b, KMod.Mod mod, HierarchyReferences entry) {
			var title = entry.GetReference<LocText>("Title");
			var toggle = entry.GetReference<MultiToggle>("EnabledToggle");
			var description = entry.GetReference<ToolTip>("Description");
			string key = mod.label.defaultStaticID;
			// A mod the game cannot load (old API, no content, the wrong DLC) has a
			// toggle that does nothing: its title and tooltip say why.
			var node = GraphNodes.Switch(
				() => Spoken.Text(title),
				() => toggle.CurrentState == 1
					? (string)global::STRINGS.UI.FRONTEND.MODS.TOOLTIPS.ENABLED
					: (string)global::STRINGS.UI.FRONTEND.MODS.TOOLTIPS.DISABLED,
				() => Press.Click(toggle),
				enabled: () => mod.available_content != 0)
				.WithTooltip(() => Spoken.Tooltip(description));
			node.Target = toggle;
			b.AddItem(ControlId.Structural("mod:" + key), node);

			var manage = entry.GetReference<KButton>("ManageButton");
			b.Button(manage, () => Named(manage, () => STRINGS.ONIACCESS.BUTTONS.MANAGE), id: ControlId.Structural("manage:" + key));
		}

		// The text inside a button, or the given name for one that shows none.
		private static string Named(KButton button, System.Func<string> fallback) {
			string text = Spoken.Texts(button);
			return Spoken.IsBlank(text) ? fallback() : text;
		}
	}
}
