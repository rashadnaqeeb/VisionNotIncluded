using System;
using System.Collections.Generic;
using OniAccess.Events;
using OniAccess.Events.Notifications;
using OniAccess.Util;
using Xunit;

namespace OniAccess.Tests {
	/// <summary>The game's notifications as events, through the real dispatcher: what is said, when,
	/// and how. The old announcer's rules, on the new speech rule (game events queue).</summary>
	public class NotificationEventTests: IDisposable {
		private readonly List<string> _spoken = new List<string>();
		private readonly List<string> _answered = new List<string>();
		private readonly List<string> _errors = new List<string>();
		private readonly Action<string> _errorFn = Log.ErrorFn;
		private double _now = 100;
		private bool _settling;

		public NotificationEventTests() {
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

		private static void Arrive(string title, bool standing = true) =>
			EventDispatcher.Raise(new NotificationEvent(new Notification(title, NotificationType.Bad), () => standing));

		// Runs the dispatcher past the batch window.
		private void Settle() {
			EventDispatcher.Tick();
			_now += 0.5;
			EventDispatcher.Tick();
		}

		[Fact]
		public void ArrivalsOfOneTitleAreOneLineWithTheCount() {
			Arrive("Stress");
			Arrive("Stress");
			Arrive("Hungry");
			Arrive("Stress");
			Settle();
			Assert.Empty(_errors);
			EventTestKit.AssertLines(_spoken, "Stress x3", "Hungry");
		}

		[Fact]
		public void EveryGroupQueuesNoneInterrupts() {
			Arrive("Stress");
			Arrive("Hungry");
			Settle();
			Assert.Equal(2, _spoken.Count);
			Assert.Empty(_answered);
		}

		[Fact]
		public void WhatStandsAtALoadIsSpokenOnceTheGameRuns() {
			_settling = true;
			Arrive("Stress");
			Arrive("Stress");
			Settle();
			Settle();
			Assert.Empty(_spoken);
			_settling = false;
			Settle();
			EventTestKit.AssertLines(_spoken, "Stress x2");
		}

		[Fact]
		public void ANotificationGoneBeforeItIsSpokenIsNotSpoken() {
			Arrive("Stress", standing: false);
			Settle();
			Assert.Empty(_spoken);
		}

		[Fact]
		public void ATitleThatComesBackIsSpokenAgain() {
			Arrive("Stress");
			Settle();
			_now += 5;
			Arrive("Stress");
			Settle();
			EventTestKit.AssertLines(_spoken, "Stress", "Stress");
			Assert.Equal(2, EventDispatcher.History.Count);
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
				"events.colony.diagnostic_worsened", "events.colony.achievement_earned", "events.duplicants.trapped",
				"events.duplicants.freed", "events.map.world_switched", "events.worlds.world_discovered",
				"events.worlds.world_diagnostic", "events.story.demolior_detected", "events.story.demolior_impacted",
				"events.story.demolior_destroyed", "events.story.demolior_health", "events.story.quest_rewards",
				"events.story.quest_next_site",
			})
				Assert.True(_settings.Values.ContainsKey(path + ".enabled"), path);
		}

		[Fact]
		public void OnlyNotificationsAndTrappedAreHeldOverALoad() {
			Assert.True(GameEvents.Notification.HeldAtLoad);
			Assert.True(GameEvents.DupeTrapped.HeldAtLoad);
			Assert.False(GameEvents.DupeFreed.HeldAtLoad);
			Assert.False(GameEvents.ResourceDiscovered.HeldAtLoad);
			Assert.False(GameEvents.DiagnosticWorsened.HeldAtLoad);
		}
	}
}
