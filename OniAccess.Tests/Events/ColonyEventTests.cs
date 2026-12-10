using System;
using System.Collections.Generic;
using OniAccess.Events;
using OniAccess.Events.Colony;
using OniAccess.Util;
using Xunit;

namespace OniAccess.Tests {
	/// <summary>"Saved" and the trapped duplicant, through the real dispatcher.</summary>
	public class ColonyEventTests: IDisposable {
		private readonly List<string> _spoken = new List<string>();
		private readonly List<string> _answered = new List<string>();
		private readonly List<string> _sounds = new List<string>();
		private readonly List<string> _errors = new List<string>();
		private readonly Action<string> _errorFn = Log.ErrorFn;
		private readonly Action<string> _play = EventWithSound.Play;
		private double _now = 100;
		private bool _settling;

		public ColonyEventTests() {
			Log.ErrorFn = _errors.Add;
			EventWithSound.Play = _sounds.Add;
			EventRegistry.Clear();
			EventRegistry.Settings = new FakeEventSettings();
			GameEvents.Register();
			EventDispatcher.Speak = _spoken.Add;
			EventDispatcher.Answer = _answered.Add;
			EventDispatcher.Now = () => _now;
			EventDispatcher.Loading = () => false;
			EventDispatcher.Settling = () => _settling;
			EventDispatcher.Start();
			TrappedDuplicants.Restart("game");
		}

		public void Dispose() {
			TrappedDuplicants.Reset();
			EventDispatcher.Dispose();
			EventDispatcher.Speak = null;
			EventDispatcher.Answer = null;
			EventDispatcher.Now = null;
			EventDispatcher.Loading = null;
			EventDispatcher.Settling = null;
			GameEvents.Reset();
			EventRegistry.Clear();
			EventRegistry.Settings = null;
			EventWithSound.Play = _play;
			Log.ErrorFn = _errorFn;
		}

		private void Wait(double seconds) {
			for (double t = 0; t < seconds; t += 0.1) {
				_now += 0.1;
				EventDispatcher.Tick();
			}
		}

		private static void Check(int world, bool trapped, bool modOn = true) =>
			TrappedDuplicants.Observe(world, trapped, modOn, () => "Maya", null);

		[Fact]
		public void APlayersSaveIsAnsweredAtOnceEvenBeforeTheGameHasRun() {
			_settling = true;
			SaveAnnouncement.Saved(isAutoSave: false);
			Assert.Equal(new[] { "Saved" }, _answered.ToArray());
			Assert.Empty(_spoken);
		}

		[Fact]
		public void AnAutosaveQueues() {
			SaveAnnouncement.Saved(isAutoSave: true);
			Wait(1);
			Assert.Empty(_answered);
			EventTestKit.AssertLines(_spoken, "Saved");
		}

		[Fact]
		public void AnAutosaveWhileTheSaveSettlesIsSpokenAtOnce() {
			_settling = true;
			SaveAnnouncement.Saved(isAutoSave: true);
			Wait(1);
			EventTestKit.AssertLines(_spoken, "Saved");
		}

		[Fact]
		public void TrappedAndFreedEachSpeakWithTheirSound() {
			Check(0, false);
			Check(0, true);
			Wait(1);
			Check(0, false);
			Wait(1);
			Assert.Empty(_errors);
			EventTestKit.AssertLines(_spoken, "Maya is trapped", "Maya no longer trapped");
			EventTestKit.AssertLines(_sounds, "Diagnostic_Active_Bad", "HUD_Click");
		}

		[Fact]
		public void TrappedAndFreedBeforeTheGameRunsAreBothSpokenInOrderOnceItRuns() {
			_settling = true;
			Check(0, true);
			Check(0, false);
			Wait(1);
			Assert.Empty(_spoken);
			_settling = false;
			Wait(1);
			EventTestKit.AssertLines(_spoken, "Maya is trapped", "Maya no longer trapped");
		}

		[Fact]
		public void ATrappedLineHeldOverALoadIsSpokenOnceTheGameRuns() {
			_settling = true;
			Check(0, true);
			Wait(1);
			_settling = false;
			Wait(1);
			EventTestKit.AssertLines(_spoken, "Maya is trapped");
		}

		[Fact]
		public void TrappedWhileTheModIsOffIsAnnouncedWhenItIsBackOn() {
			Check(0, false);
			Check(0, true, modOn: false);
			Check(0, true);
			Wait(1);
			EventTestKit.AssertLines(_spoken, "Maya is trapped");
		}

		[Fact]
		public void EachWorldHasItsOwnState() {
			Check(0, true);
			Check(1, true);
			Check(0, true);
			Wait(1);
			EventTestKit.AssertLines(_spoken, "Maya is trapped x2");
		}
	}
}
