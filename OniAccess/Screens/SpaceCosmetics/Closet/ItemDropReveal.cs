using System.Collections.Generic;
using Database;
using HarmonyLib;
using OniAccess.UI.Controls;

namespace OniAccess.Screens.SpaceCosmetics {
	/// <summary>
	/// What claiming a blueprint says, and when. The player's Accept asks Klei's
	/// server to open the blueprint; the answer comes a while later, and the
	/// game then plays an animation of a few seconds before it fills its
	/// labels. The blueprint is spoken when the server confirms it, resolved
	/// from the permit database as the game itself resolves it in
	/// <c>KleiItemDropScreen.PresentItemRoutine</c>. A refusal speaks the game's
	/// error line, and running out of blueprints its message. All of it is
	/// queued: it answers the player's Accept, but arrives after it.
	///
	/// The game keeps the blueprint being opened only inside its presentation
	/// coroutine, so the one the reveal was asked for is kept here from the
	/// request to the answer.
	/// </summary>
	internal static class ItemDropReveal {
		private static KleiItems.ItemData _requested;

		internal static void Requested(KleiItems.ItemData item) => _requested = item;

		internal static void Answered(KleiItemDropScreen screen, bool success) {
			var item = _requested;
			if (success) ClosetSpeech.Later(() => BuildItemAnnouncement(item));
			else ClosetSpeech.Later(() => Spoken.Text(screen.errorMessage));
		}

		internal static void Reset() => _requested = default;

		/// <summary>
		/// "{rarity}, {category}, {name}, {description}". A mystery box has the
		/// loyalty rarity and the box's own name and description. A building's
		/// blueprint names the building, an artwork's the art piece's building,
		/// and a balloon "{overjoyed response}: {balloon artist}".
		/// </summary>
		internal static string BuildItemAnnouncement(KleiItems.ItemData item) {
			var parts = new List<string>();

			if (PermitItems.TryGetBoxInfo(item, out string name, out string desc, out _)) {
				parts.Add(PermitRarity.Loyalty.GetLocStringName());
				parts.Add(name);
				if (!string.IsNullOrEmpty(desc)) parts.Add(desc);
			} else {
				PermitResource permit = Db.Get().Permits.Get(item.Id);
				parts.Add(permit.Rarity.GetLocStringName());

				string category;
				switch (permit.Category) {
					case PermitCategory.Building:
						category = Assets.GetPrefab(new Tag((permit as BuildingFacadeResource).PrefabID)).GetProperName();
						break;
					case PermitCategory.JoyResponse:
						category = PermitCategories.GetDisplayName(permit.Category);
						if (permit is BalloonArtistFacadeResource)
							category = category + ": " + STRINGS.UI.KLEI_INVENTORY_SCREEN.CATEGORIES.JOY_RESPONSES.BALLOON_ARTIST;
						break;
					case PermitCategory.Artwork:
						category = PermitCategories.GetDisplayName(permit.Category);
						if (permit is ArtableStage artStage)
							category = Assets.GetPrefab(new Tag(artStage.prefabId)).GetProperName();
						break;
					default:
						category = PermitCategories.GetDisplayName(permit.Category);
						break;
				}
				if (!string.IsNullOrEmpty(category)) parts.Add(category);

				parts.Add(permit.Name);
				if (!string.IsNullOrEmpty(permit.Description)) parts.Add(permit.Description);
			}

			return string.Join(", ", parts.ToArray());
		}
	}

	// Called by the Accept button for the first blueprint, and by the game itself
	// for each blueprint after it.
	[HarmonyPatch(typeof(KleiItemDropScreen), nameof(KleiItemDropScreen.RequestReveal))]
	internal static class KleiItemDropScreen_RequestReveal_Patch {
		private static void Prefix(KleiItems.ItemData item) => ItemDropReveal.Requested(item);
	}

	// The server's answer. The game acts on it only while a reveal is asked for.
	[HarmonyPatch(typeof(KleiItemDropScreen), nameof(KleiItemDropScreen.OnOpenItemRequestResponse))]
	internal static class KleiItemDropScreen_OnOpenItemRequestResponse_Patch {
		private static void Prefix(KleiItemDropScreen __instance, out bool __state) =>
			__state = __instance.serverRequestState.revealRequested;

		private static void Postfix(KleiItemDropScreen __instance, KleiItems.Result result, bool __state) {
			if (__state) ItemDropReveal.Answered(__instance, result.Success);
		}
	}

	// Also called when the screen opens with nothing to claim; that message is
	// read as the screen opens.
	[HarmonyPatch(typeof(KleiItemDropScreen), nameof(KleiItemDropScreen.PresentNoItemAvailablePrompt))]
	internal static class KleiItemDropScreen_PresentNoItemAvailablePrompt_Patch {
		private static void Postfix(KleiItemDropScreen __instance, bool firstItemPresentation) {
			if (!firstItemPresentation) ClosetSpeech.Later(() => Spoken.Text(__instance.userMessageLabel));
		}
	}
}
