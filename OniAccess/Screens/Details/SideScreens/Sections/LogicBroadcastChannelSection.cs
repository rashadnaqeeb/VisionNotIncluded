using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using CHANNELS = STRINGS.UI.UISIDESCREENS.LOGICBROADCASTCHANNELSIDESCREEN;

namespace OniAccess.Screens.Details {
	/// <summary>
	/// <c>LogicBroadcastChannelSideScreen</c> (the Automation Receiver, Spaced
	/// Out): one line per Automation Broadcaster, "name, selected" for the
	/// receiver's channel, then whether it is in range and the world it is on.
	/// Enter clicks the row's toggle. With no broadcaster, the game's "No
	/// Channels Available" row.
	///
	/// The game destroys and makes the rows on every <c>SetTarget</c>, so a line
	/// takes its identity from the broadcaster. It writes a row's texts only
	/// then and on a click, so the name and range are read from the broadcaster;
	/// the world is shown only as an icon. On this screen the toggle's state 1
	/// is the chosen channel; the choice is read from the receiver.
	/// </summary>
	internal sealed class LogicBroadcastChannelSection: SideScreenSection<LogicBroadcastChannelSideScreen> {
		protected override void Build(GraphBuilder b, LogicBroadcastChannelSideScreen screen, GameObject target) {
			foreach (var row in screen.broadcasterRows) {
				var broadcaster = row.Key;
				// A broadcaster deconstructed while the screen is open keeps its row
				// until the next SetTarget.
				if (broadcaster == null) continue;
				var toggle = row.Value.GetComponent<HierarchyReferences>().GetReference<MultiToggle>("Toggle");
				if (!Press.Shown(toggle)) continue;
				var node = ControlNodes.Choice(toggle, () => screen.sensor.GetChannel() == broadcaster, () => broadcaster == null ? null : broadcaster.GetProperName())
					.WithValue(() => broadcaster == null ? null : Where(screen, broadcaster));
				b.AddItem(ControlId.ForObject(broadcaster), node);
			}
			b.Line(screen.noChannelRow.transform);
		}

		// The game's range words, as the row writes them, and the name of the
		// world the broadcaster is on.
		private static string Where(LogicBroadcastChannelSideScreen screen, LogicBroadcaster broadcaster) {
			string range = LogicBroadcastReceiver.CheckRange(screen.sensor.gameObject, broadcaster.gameObject)
				? (string)CHANNELS.IN_RANGE : (string)CHANNELS.OUT_OF_RANGE;
			return range + ", " + broadcaster.GetMyWorld().GetComponent<ClusterGridEntity>().Name;
		}
	}
}
