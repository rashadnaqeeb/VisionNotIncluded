using System;
using System.Collections.Generic;
using OniAccess.Events;
using OniAccess.Events.Notifications;
using OniAccess.Util;
using Xunit;

namespace OniAccess.Tests {
	/// <summary>The game's notifications, announced through the real dispatcher: the old
	/// announcer's rules (a quiet window, the number standing, only titles that rose), on the new
	/// speech rule (game events queue) and the one load gate.</summary>
	public class NotificationAnnouncerTests: IDisposable {
		private readonly List<string> _spoken = new List<string>();
		private readonly List<string> _answered = new List<string>();
		private readonly List<string> _errors = new List<string>();
		private readonly Action<string> _errorFn = Log.ErrorFn;
		private readonly List<Notification> _standing = new List<Notification>();
		private readonly NotificationAnnouncer _announcer;
		private double _now = 100;
		private bool _settling;

		public NotificationAnnouncerTests() {
			Log.ErrorFn = _errors.Add;
			EventRegistry.Clear();
			EventRegistry.Settings = new FakeEventSettings();
			GameEvents.Register();
			EventDispatcher.Speak = _spoken.Add;
			EventDispatcher.Answer = _answered.Add;
			EventDispatcher.Now = () => _now;
			EventDispatcher.Loading = () => false;
			EventDispatcher.Settling = () => _settling;
			EventDispatcher.Start();
			_announcer = new NotificationAnnouncer(() => _now, () => _settling, () => _standing,
				(title, text, first) => EventDispatcher.Raise(new NotificationEvent(text, first)));
		}

		public void Dispose() {
			EventDispatcher.Dispose();
			EventDispatcher.Speak = null;
			EventDispatcher.Answer = null;
			EventDispatcher.Now = null;
			EventDispatcher.Loading = null;
			EventDispatcher.Settling = null;
			GameEvents.Reset();
			EventRegistry.Clear();
			EventRegistry.Settings = null;
			Log.ErrorFn = _errorFn;
		}

		private void Add(string title, NotificationType type = NotificationType.Bad) {
			_standing.Add(new Notification(title, type));
			_announcer.Arrived();
		}

		private void Remove(string title) => _standing.RemoveAt(_standing.FindIndex(n => n.titleText == title));

		// One frame of the area and the dispatcher.
		private void Frame() {
			_announcer.Tick();
			EventDispatcher.Tick();
		}

		// Time passes in frames of a tenth of a second.
		private void Wait(double seconds) {
			for (double t = 0; t < seconds; t += 0.1) {
				_now += 0.1;
				Frame();
			}
		}

		[Fact]
		public void ABurstIsOneLinePerTitleWithTheNumberStanding() {
			Add("Stress");
			Add("Hungry");
			Add("Stress");
			Wait(1);
			Assert.Empty(_errors);
			EventTestKit.AssertLines(_spoken, "Hungry", "Stress x2");
		}

		[Fact]
		public void EveryLineQueuesNoneInterrupts() {
			Add("Stress");
			Add("Hungry");
			Wait(1);
			Assert.Equal(2, _spoken.Count);
			Assert.Empty(_answered);
		}

		[Fact]
		public void EachArrivalStartsTheQuietWindowAgain() {
			Add("Stress");
			_now += 0.15;
			Frame();
			Add("Stress");
			_now += 0.15;
			Frame();
			Assert.Empty(_spoken);
			Wait(1);
			EventTestKit.AssertLines(_spoken, "Stress x2");
		}

		[Fact]
		public void OnlyATitleWhoseNumberRoseIsSpoken() {
			Add("Stress");
			Add("Stress");
			Wait(1);
			Remove("Stress");
			Add("Hungry");
			Wait(1);
			EventTestKit.AssertLines(_spoken, "Stress x2", "Hungry");
		}

		[Fact]
		public void TheGameTakingANotificationAwayAndAddingItAgainIsNotNews() {
			Add("Lacks resources");
			Wait(1);
			Remove("Lacks resources");
			Add("Lacks resources");
			Wait(1);
			EventTestKit.AssertLines(_spoken, "Lacks resources");
		}

		[Fact]
		public void ATitleThatWentAwayIsSpokenAgainWhenItComesBack() {
			Add("Stress");
			Wait(1);
			Remove("Stress");
			Add("Hungry");
			Wait(1);
			Add("Stress");
			Wait(1);
			EventTestKit.AssertLines(_spoken, "Stress", "Hungry", "Stress");
		}

		[Fact]
		public void WhatStandsAtALoadIsSpokenOnceTheGameRuns() {
			_settling = true;
			Add("Stress");
			Add("Stress");
			Wait(2);
			Assert.Empty(_spoken);
			_settling = false;
			Wait(2);
			EventTestKit.AssertLines(_spoken, "Stress x2");
		}

		[Fact]
		public void WhatComesBackOverALoadIsSaidOnceWithItsFullNumber() {
			_settling = true;
			Add("Lacks resources");
			Wait(1);
			Add("Lacks resources");
			Add("Lacks resources");
			_settling = false;
			// Once the game runs it goes on adding them, less than a second apart.
			Wait(0.5);
			Add("Lacks resources");
			Wait(0.5);
			Add("Lacks resources");
			Wait(2);
			EventTestKit.AssertLines(_spoken, "Lacks resources x5");
		}

		[Fact]
		public void WhatStoodAtALoadIsSaidAsSoonAsTheGameHasSettledIfNothingMoreArrived() {
			_settling = true;
			Add("Stress");
			Wait(3);
			_settling = false;
			_now += 0.1;
			Frame();
			_now += 0.3;
			Frame();
			EventTestKit.AssertLines(_spoken, "Stress");
		}

		[Fact]
		public void ATitleCountedIsSpokenEvenIfGoneByTheNextFrame() {
			Add("Stress");
			_now += 0.3;
			_announcer.Tick();
			Remove("Stress");
			Wait(1);
			EventTestKit.AssertLines(_spoken, "Stress");
		}

		[Fact]
		public void WhatStandsWhenTheModuleReloadsIsNotSpokenAgain() {
			_standing.Add(new Notification("Stress", NotificationType.Bad));
			_announcer.Adopt();
			Add("Hungry");
			Wait(1);
			EventTestKit.AssertLines(_spoken, "Hungry");
		}

		[Fact]
		public void SwitchedBackOnEverythingStandingIsSpokenAgain() {
			Add("Stress");
			Add("Hungry");
			Wait(1);
			_settling = true; // the gate closes when the mod comes back on
			_announcer.AnnounceAll();
			Wait(1);
			_settling = false;
			Wait(2);
			EventTestKit.AssertLines(_spoken, "Hungry", "Stress", "Hungry", "Stress");
		}

		[Fact]
		public void TitlesAreInTheGamesTypeOrderThenByAge() {
			_standing.Add(new Notification("Tutorial", NotificationType.Tutorial) { Time = 1 });
			_standing.Add(new Notification("Late", NotificationType.Bad) { Time = 9 });
			_standing.Add(new Notification("Early", NotificationType.Bad) { Time = 2 });
			var titles = NotificationGroups.ByTitle(_standing).ConvertAll(g => g.Key);
			EventTestKit.AssertLines(titles, "Early", "Late", "Tutorial");
		}
	}

	/// <summary>The events' saved settings paths. A key that moves loses every player's switch.</summary>
	public class GameEventsTests: IDisposable {
		private readonly FakeEventSettings _settings = new FakeEventSettings();

		public GameEventsTests() {
			EventRegistry.Clear();
			EventRegistry.Settings = _settings;
			GameEvents.Register();
		}

		public void Dispose() {
			GameEvents.Reset();
			EventRegistry.Clear();
			EventRegistry.Settings = null;
		}

		[Fact]
		public void EverySwitchKeepsItsSavedPath() {
			foreach (string path in new[] {
				"events.notifications.notification", "events.colony.saved", "events.colony.resource_discovered",
				"events.colony.diagnostic_worsened", "events.duplicants.trapped",
				"events.duplicants.freed", "events.map.world_switched", "events.worlds.world_discovered",
				"events.worlds.world_diagnostic", "events.story.demolior_detected", "events.story.demolior_impacted",
				"events.story.demolior_destroyed", "events.story.demolior_health", "events.story.quest_rewards",
				"events.story.quest_next_site",
			})
				Assert.True(_settings.Values.ContainsKey(path + ".enabled"), path);
		}

		[Fact]
		public void OnlyWhat182GatedIsDroppedWhileASaveSettles() {
			Assert.True(GameEvents.Notification.HeldAtLoad);
			Assert.True(GameEvents.DupeTrapped.HeldAtLoad);
			Assert.True(GameEvents.DupeFreed.HeldAtLoad);
			Assert.True(GameEvents.ResourceDiscovered.GatedAtLoad);
			Assert.True(GameEvents.DiagnosticWorsened.GatedAtLoad);
			Assert.True(GameEvents.WorldDiscovered.GatedAtLoad);
			Assert.True(GameEvents.WorldDiagnostic.GatedAtLoad);
			foreach (var spoken in new[] { GameEvents.Saved, GameEvents.WorldSwitched, GameEvents.DemoliorDetected,
				GameEvents.DemoliorImpacted, GameEvents.DemoliorDestroyed, GameEvents.DemoliorHealth,
				GameEvents.MinnowRewards, GameEvents.MinnowNextSite })
				Assert.False(spoken.GatedAtLoad || spoken.HeldAtLoad, spoken.Key);
		}
	}
}
