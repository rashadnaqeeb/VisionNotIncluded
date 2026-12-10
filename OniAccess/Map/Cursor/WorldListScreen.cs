using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Input;
using OniAccess.Screens;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using OniAccess.Util;
using KeyCode = UnityEngine.KeyCode;
using Screen = OniAccess.Screens.Screen;

namespace OniAccess.Map.Cursor {
	/// <summary>
	/// The W key and the open state of the world list (Spaced Out).
	///
	/// The list is a menu over the game's own world selector, the column of
	/// world rows at the edge of the screen (<c>WorldSelector.worldRows</c>,
	/// one <c>MultiToggle</c> per world). The game has no key that walks those
	/// rows, so the mod shows them as a list and clicks the row the player
	/// picks.
	/// </summary>
	public static class WorldList {
		/// <summary>Whether the player has the list open. The mod's own state:
		/// nothing in the game says so.</summary>
		internal static bool IsOpen { get; private set; }

		internal static void RegisterInput() {
			// Bare W is the game's camera pan up, which the mod blocks everywhere.
			InputManager.Register("map.world_list", () => STRINGS.ONIACCESS.WORLD_SELECTOR.OPEN, MapInput.Category, Open)
				.AddBinding(KeyCode.W);
		}

		internal static void RegisterScreens() => ScreenManager.Register(new WorldListScreen());

		private static void Open() {
			// The base game has one world and destroys its world selector. In
			// Spaced Out the list opens with one world too: its row is where the
			// start world's opinion and status are read.
			if (!DlcManager.FeatureClusterSpaceEnabled()) {
				MapInput.Refuse(STRINGS.ONIACCESS.WORLD_SELECTOR.ONLY_WORLD);
				return;
			}
			IsOpen = true;
			MapInput.PlaySound("HUD_Click_Open");
		}

		/// <summary>
		/// Show another world, as the player does by clicking its row in the game's
		/// world selector: a real click on that row, so the game's own refusal of
		/// an undiscovered world and its sounds come along. The cursor lands as it
		/// does on any switch, and its readout on the new world, which comes when
		/// the game has switched, answers the key: the screen being closed for it
		/// does not let the map say its name in the wait. The world already shown
		/// switches nothing.
		/// </summary>
		public static void SwitchTo(int worldId) {
			if (worldId != ClusterManager.Instance.activeWorldId) ScreenManager.PromiseAnswer();
			if (!Press.Click(WorldSelector.Instance.worldRows[worldId]))
				Log.Error("The game's world selector row for world " + worldId + " could not be clicked: the world selector is not showing it");
		}

		internal static void Close() {
			IsOpen = false;
			MapInput.PlaySound("HUD_Click_Close");
		}

		/// <summary>The list left the screen stack, by <see cref="Close"/> or
		/// because the game went away under it.</summary>
		internal static void Closed() => IsOpen = false;

		/// <summary>
		/// The rows the game shows, in the order it shows them. The game keeps a
		/// row for every world and hides those of undiscovered worlds; it orders
		/// them itself (<c>WorldSelector.SortRows</c>: by discovery time, rocket
		/// interiors last, each moon straight after its parent), and both are
		/// redone on every discovery, rename and change of parent. Reading the
		/// rows' own order keeps the list identical to the one on screen.
		/// </summary>
		internal static List<KeyValuePair<int, MultiToggle>> Rows() {
			var rows = new List<KeyValuePair<int, MultiToggle>>();
			foreach (var row in WorldSelector.Instance.worldRows)
				if (row.Value.gameObject.activeSelf) rows.Add(row);
			rows.Sort((a, b) => a.Value.transform.GetSiblingIndex().CompareTo(b.Value.transform.GetSiblingIndex()));
			return rows;
		}
	}

	/// <summary>
	/// The world list: one line per world row of the game's world selector.
	/// Enter clicks the game's row, which switches to that world, and closes
	/// the list. The cursor follows the switch by itself, and the world's name
	/// on arrival is an event; neither is spoken here.
	/// </summary>
	internal sealed class WorldListScreen: Screen {
		public override string Key => "WorldList";
		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.WORLD_SELECTOR;
		public override int Layer => Layers.Mod;
		public override bool IsPlayerWindow => true;

		public override bool IsActive() => WorldList.IsOpen && TileCursor.GameReady && WorldSelector.Instance != null;

		public override void OnPop() => WorldList.Closed();

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, WorldList.Close);
		}

		public override void Build(GraphBuilder b) {
			foreach (var pair in WorldList.Rows()) {
				int worldId = pair.Key;
				var row = pair.Value;
				var node = GraphNodes.Button(() => Line(worldId), () => Pick(worldId));
				// Type-ahead finds a world by its name, not by "active" or its type.
				node.SearchText = () => Name(worldId);
				b.AddItem(ControlNodes.Id(row), node);
			}
		}

		// A real click on the game's row: its own sound, and the game's
		// OnWorldRowClicked, which refuses a world that is not discovered.
		private static void Pick(int worldId) {
			WorldList.SwitchTo(worldId);
			WorldList.Close();
		}

		private static string Name(int worldId) =>
			ClusterManager.Instance.GetWorld(worldId).GetComponent<ClusterGridEntity>().Name;

		private static string Line(int worldId) {
			var world = ClusterManager.Instance.GetWorld(worldId);
			var parts = new List<string>();
			if (worldId == ClusterManager.Instance.activeWorldId)
				parts.Add(STRINGS.ONIACCESS.WORLD_SELECTOR.ACTIVE_LABEL);
			parts.Add(Name(worldId));

			string worldType = world.IsModuleInterior
				? (string)STRINGS.ONIACCESS.WORLD_SELECTOR.ROCKET
				: (string)Strings.Get(world.worldType);
			if (!string.IsNullOrEmpty(worldType)) parts.Add(worldType);

			// A world the diagnostics follow: the worst opinion of its diagnostics,
			// and the status line the game shows on the row.
			var diagnostics = ColonyDiagnosticUtility.Instance;
			if (diagnostics.diagnosticDisplaySettings.ContainsKey(worldId)) {
				parts.Add(DiagnosticOpinion.OpinionWord(diagnostics.GetWorldDiagnosticResult(worldId)));
				string status = world.GetStatus();
				if (!string.IsNullOrEmpty(status)) parts.Add(status);
			}
			return string.Join(", ", parts);
		}
	}
}
