using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;

namespace OniAccess.Screens.Common.Options {
	/// <summary>
	/// Audio options: one volume slider per mixer bus, as the game made them
	/// into its slider group and in the order it shows them, then the three
	/// check boxes, then Done.
	///
	/// The screen also has a device dropdown the game never fills and never
	/// listens to (<c>BuildAudioDeviceList</c> and <c>OnAudioDeviceChanged</c>
	/// have no caller), so it is not declared.
	/// </summary>
	public sealed class AudioOptionsReader: GameScreen<AudioOptionsScreen> {
		public AudioOptionsReader(AudioOptionsScreen view) : base(view) { }

		// The screen has no title field.
		public override string ScreenName => STRINGS.ONIACCESS.HANDLERS.AUDIO_OPTIONS;

		protected override void Build(GraphBuilder b, AudioOptionsScreen view) {
			b.BeginStop("options");
			var group = view.sliderGroup.transform;
			for (int i = 0; i < group.childCount; i++) {
				// The group holds its heading too: only the game's slider rows count.
				var row = group.GetChild(i).GetComponent<SliderContainer>();
				if (row == null) continue;
				b.Slider(row.slider, () => Spoken.Text(row.nameLabel), () => Spoken.Text(row.valueLabel));
			}
			CheckBox(b, view.alwaysPlayMusicButton);
			CheckBox(b, view.alwaysPlayAutomationButton);
			CheckBox(b, view.muteOnFocusLostToggle);
			b.Button(view.doneButton);
		}

		// A check box here is a button, a check mark the game shows and hides, and
		// a label the game writes, found by the names the game itself asks for.
		private static void CheckBox(GraphBuilder b, GameObject holder) {
			var parts = holder.GetComponent<HierarchyReferences>();
			var button = parts.GetReference("Button").GetComponent<KButton>();
			var check = parts.GetReference("CheckMark").gameObject;
			var label = parts.GetReference<LocText>("Label");
			b.Toggle(button, () => check.activeSelf, () => Spoken.Text(label));
		}
	}
}
