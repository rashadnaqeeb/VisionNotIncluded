using HarmonyLib;

namespace OniAccess.Events.Colony {
	/// <summary>
	/// A newly discovered resource. DiscoveredResources.Discover(Tag, Tag) is
	/// the overload every discovery funnels through, and it runs again for tags
	/// already known, so the prefix notes whether the tag was new.
	/// </summary>
	[HarmonyPatch(typeof(DiscoveredResources), nameof(DiscoveredResources.Discover),
		new[] { typeof(Tag), typeof(Tag) })]
	internal static class DiscoveredResources_Discover_Patch {
		private static void Prefix(DiscoveredResources __instance, Tag tag, ref bool __state) {
			__state = !__instance.GetDiscovered().Contains(tag);
		}

		private static void Postfix(Tag tag, bool __state) {
			if (!__state) return;
			EventDispatcher.Raise(GameEvents.ResourceDiscovered,
				string.Format(STRINGS.ONIACCESS.RESOURCES.DISCOVERED, tag.ProperNameStripLink()));
		}
	}
}
