using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Screens;

namespace OniAccess.Map.Cursor {
	/// <summary>
	/// The tile map as a screen. It is not in the game's screen stack: it is
	/// showing whenever a colony is loaded, at the bottom layer, under every
	/// menu. It has no controls of its own. It shares the keyboard with the
	/// game: the map's keys (<see cref="MapInput.Category"/>) are the mod's,
	/// and every other key reaches the game's own hotkeys.
	/// </summary>
	internal sealed class MapScreen: Screen {
		private static readonly InputCategory[] MapOnly = { MapInput.Category };

		public override string Key => "Map";
		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.COLONY_VIEW;
		public override int Layer => Layers.Base;
		public override bool Exclusive => false;
		public override bool StartUnfocused => true;
		public override bool AllowsTypeahead => false; // letters are the map's and the game's hotkeys
		public override IReadOnlyList<InputCategory> InputCategories => MapOnly;

		public override bool IsActive() => TileCursor.GameReady;

		public override void OnPush() => TileCursor.Enter();

		public override void OnPop() => TileCursor.Leave();
	}
}
