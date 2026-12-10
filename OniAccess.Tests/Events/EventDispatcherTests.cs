using System;
using System.Collections.Generic;
using OniAccess.Events;
using OniAccess.Util;
using Xunit;

namespace OniAccess.Tests {
	/// <summary>The dispatcher: when an event's line is asked for, what its switch, the load gate
	/// and a hush do to it, and that what gets through is spoken queued and kept.</summary>
	public class EventDispatcherTests: IDisposable {
		private readonly List<string> _spoken = new List<string>();
		private readonly List<string> _errors = new List<string>();
		private readonly FakeEventSettings _settings = new FakeEventSettings();
		private readonly List<string> _answered = new List<string>();
		private readonly Action<string> _errorFn = Log.ErrorFn;
		private readonly EventDef _stress;
		private readonly EventDef _cycle;
		private double _now = 100;
		private bool _loading;
		private bool _settling;

		private sealed class Probe: ModEvent {
			public string Text = "probe";
			public bool Seen = true;
			public bool Quiet;
			public bool Unkept;
			public int Asked;
			public System.Action WhenAsked;

			public Probe(EventDef def) : base(def) { }

			public override string GetMessage() {
				Asked++;
				WhenAsked?.Invoke();
				return Text;
			}

			public override bool Visible => Seen;
			public override bool Silent => Quiet;
			public override bool Unrecorded => Unkept;
		}

		public EventDispatcherTests() {
			Log.ErrorFn = _errors.Add;
			EventRegistry.Clear();
			EventRegistry.Settings = _settings;
			_stress = EventRegistry.Register(EventTestKit.Def("stress", EventTestKit.Duplicants));
			_cycle = EventRegistry.Register(EventTestKit.Def("cycle"));
			EventDispatcher.Speak = _spoken.Add;
			EventDispatcher.Answer = _answered.Add;
			EventDispatcher.Now = () => _now;
			EventDispatcher.Loading = () => _loading;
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
			EventRegistry.Clear();
			EventRegistry.Settings = null;
			Log.ErrorFn = _errorFn;
		}

		// One frame, and then the frame after the batch window has passed.
		private void TickPastTheWindow() {
			EventDispatcher.Tick();
			_now += EventPipeline.BatchSeconds;
			EventDispatcher.Tick();
		}

		[Fact]
		public void An_event_is_spoken_after_the_batch_window_and_kept_with_its_time_place_and_detail() {
			EventDispatcher.Raise(_stress, "Stress", new EventPlace(2, 314), "Meep");
			EventDispatcher.Tick();
			Assert.Empty(_spoken);
			_now += EventPipeline.BatchSeconds;
			EventDispatcher.Tick();
			EventTestKit.AssertLines(_spoken, "Stress");
			EventDispatcher.History.Step(-1);
			var kept = EventDispatcher.History.Current.Value;
			Assert.Equal("Stress. Meep", kept.Text);
			Assert.Equal(100 + EventPipeline.BatchSeconds, kept.Time);
			Assert.Equal(new EventPlace(2, 314), kept.Place);
		}

		// No tick sees the game's loading flag, so the swap of scenes itself must drop what
		// belongs to the game being left: an event not yet taken up, a line waiting in the
		// batch, and the history.
		[Fact]
		public void A_scene_swap_drops_what_was_raised_what_waits_and_the_history_without_a_tick_seeing_the_load() {
			EventDispatcher.Raise(_stress, "Old colony");
			TickPastTheWindow();
			EventTestKit.AssertLines(_spoken, "Old colony");
			Assert.Equal(1, EventDispatcher.History.Count);
			EventDispatcher.Raise(_cycle, "Waiting in the batch");
			EventDispatcher.Tick();
			var probe = new Probe(_stress);
			EventDispatcher.Raise(probe);

			EventDispatcher.SceneLoading();
			TickPastTheWindow();

			EventTestKit.AssertLines(_spoken, "Old colony");
			Assert.Equal(0, probe.Asked);
			Assert.Equal(0, EventDispatcher.History.Count);
		}

		[Fact]
		public void The_line_is_asked_for_on_the_tick_not_when_the_event_is_raised() {
			var probe = new Probe(_cycle);
			EventDispatcher.Raise(probe);
			Assert.Equal(0, probe.Asked);
			probe.Text = "Cycle 12";
			TickPastTheWindow();
			Assert.Equal(1, probe.Asked);
			EventTestKit.AssertLines(_spoken, "Cycle 12");
		}

		[Fact]
		public void An_event_switched_off_is_not_asked_for_its_line_spoken_or_kept() {
			_settings.Values["events.colony.cycle.enabled"] = false;
			var probe = new Probe(_cycle);
			EventDispatcher.Raise(probe);
			EventDispatcher.Raise(_stress, "Stress");
			TickPastTheWindow();
			Assert.Equal(0, probe.Asked);
			EventTestKit.AssertLines(_spoken, "Stress");
			Assert.Equal(1, EventDispatcher.History.Count);
		}

		[Fact]
		public void The_switch_is_read_when_the_event_is_taken_up_not_when_it_is_spoken() {
			EventDispatcher.Raise(_cycle, "before");
			EventDispatcher.Tick();
			_settings.Values["events.colony.cycle.enabled"] = false;
			EventDispatcher.Raise(_cycle, "after");
			TickPastTheWindow();
			EventTestKit.AssertLines(_spoken, "before");
		}

		[Fact]
		public void An_event_that_is_not_visible_or_has_no_line_is_skipped() {
			EventDispatcher.Raise(new Probe(_cycle) { Seen = false });
			EventDispatcher.Raise(new Probe(_cycle) { Text = null });
			EventDispatcher.Raise(new Probe(_cycle) { Text = "" });
			TickPastTheWindow();
			Assert.Empty(_spoken);
			Assert.Equal(0, EventDispatcher.History.Count);
			Assert.Empty(_errors);
		}

		[Fact]
		public void Identical_events_become_one_line_with_the_mods_count_text() {
			EventDispatcher.Raise(_stress, "Stress");
			EventDispatcher.Raise(_stress, "Stress");
			TickPastTheWindow();
			EventTestKit.AssertLines(_spoken, string.Format(STRINGS.ONIACCESS.NOTIFICATIONS.GROUP_COUNT, "Stress", 2));
		}

		[Fact]
		public void An_events_silence_and_its_staying_out_of_the_history_reach_the_pipeline() {
			EventDispatcher.Raise(new Probe(_cycle) { Text = "kept only", Quiet = true });
			EventDispatcher.Raise(new Probe(_cycle) { Text = "spoken only", Unkept = true });
			TickPastTheWindow();
			EventTestKit.AssertLines(_spoken, "spoken only");
			EventDispatcher.History.Step(-1);
			Assert.Equal("kept only", EventDispatcher.History.Current.Value.Text);
			Assert.Equal(1, EventDispatcher.History.Count);
		}

		[Fact]
		public void An_event_raised_while_a_save_loads_is_never_spoken() {
			_loading = true;
			EventDispatcher.Raise(_cycle, "Cycle 12");
			_loading = false;
			TickPastTheWindow();
			Assert.Empty(_spoken);
			Assert.Equal(0, EventDispatcher.History.Count);
		}

		[Fact]
		public void A_load_drops_what_is_waiting_and_starts_the_history_over() {
			EventDispatcher.Raise(_cycle, "old colony");
			TickPastTheWindow();
			EventDispatcher.Raise(_cycle, "taken up, not yet spoken");
			EventDispatcher.Tick();
			EventDispatcher.Raise(_cycle, "raised, not yet taken up");
			EventDispatcher.SceneLoading();
			TickPastTheWindow();
			EventTestKit.AssertLines(_spoken, "old colony");
			Assert.Equal(0, EventDispatcher.History.Count);
		}

		// Switching the mod off and on keeps the history: its places are still the colony's.
		[Fact]
		public void The_mod_switched_off_drops_what_is_waiting_and_keeps_the_history() {
			EventDispatcher.Raise(_cycle, "before");
			TickPastTheWindow();
			EventDispatcher.Raise(_cycle, "waiting");
			EventDispatcher.Tick();
			_loading = true;
			EventDispatcher.Tick();
			_loading = false;
			TickPastTheWindow();
			EventTestKit.AssertLines(_spoken, "before");
			Assert.Equal(1, EventDispatcher.History.Count);
		}

		[Fact]
		public void A_hush_drops_what_is_waiting_and_what_is_raised_until_it_ends() {
			EventDispatcher.Raise(_cycle, "taken up");
			EventDispatcher.Tick();
			EventDispatcher.Raise(_cycle, "raised");
			EventDispatcher.Hush(2);
			EventDispatcher.Raise(_cycle, "during");
			TickPastTheWindow();
			Assert.Empty(_spoken);
			_now += 2;
			EventDispatcher.Raise(_cycle, "after");
			TickPastTheWindow();
			EventTestKit.AssertLines(_spoken, "after");
		}

		[Fact]
		public void An_event_that_throws_is_an_error_and_the_others_are_still_spoken() {
			EventDispatcher.Raise(new Probe(_cycle) { WhenAsked = () => throw new InvalidOperationException("boom") });
			EventDispatcher.Raise(_stress, "Stress");
			TickPastTheWindow();
			EventTestKit.AssertLines(_spoken, "Stress");
			var error = Assert.Single(_errors);
			Assert.Contains("cycle", error);
			Assert.Contains("boom", error);
		}

		[Fact]
		public void An_event_raised_while_another_is_asked_for_its_line_waits_for_the_next_tick() {
			var second = new Probe(_stress) { Text = "second" };
			var first = new Probe(_cycle) { Text = "first", WhenAsked = () => EventDispatcher.Raise(second) };
			EventDispatcher.Raise(first);
			EventDispatcher.Tick();
			Assert.Equal(0, second.Asked);
			TickPastTheWindow();
			EventTestKit.AssertLines(_spoken, "first", "second");
		}

		[Fact]
		public void An_answer_to_a_key_is_spoken_at_once_and_kept() {
			EventDispatcher.RaiseAsAnswer(_cycle, "paused", new EventPlace(0, 7));
			Assert.Equal(new List<string> { "paused" }, _answered);
			Assert.Empty(_spoken); // never through the queued path as well
			EventDispatcher.History.Step(-1);
			Assert.Equal("paused", EventDispatcher.History.Current.Value.Text);
		}

		[Fact]
		public void An_answer_to_a_key_keeps_its_switch_and_the_load_gate() {
			_settings.Values["events.colony.cycle.enabled"] = false;
			EventDispatcher.RaiseAsAnswer(_cycle, "paused");
			_settings.Values["events.colony.cycle.enabled"] = true;
			_loading = true;
			EventDispatcher.RaiseAsAnswer(_cycle, "paused");
			Assert.Empty(_answered);
			Assert.Equal(0, EventDispatcher.History.Count);
		}

		// A loaded save starts paused. The player may press the overlay, pause and speed keys
		// before the game has ever run, and each must be answered.
		[Fact]
		public void An_answer_to_a_key_is_spoken_while_the_game_settles_after_a_load() {
			_settling = true;
			EventDispatcher.RaiseAsAnswer(_cycle, "paused");
			Assert.Equal(new List<string> { "paused" }, _answered);
		}

		// What the game replays while it restores a save is not news.
		[Fact]
		public void A_gated_event_raised_while_the_game_settles_is_dropped_for_good() {
			var restored = EventRegistry.Register(new EventDef("restored", EventTestKit.Colony, () => "restored", gatedAtLoad: true));
			_settling = true;
			EventDispatcher.Raise(restored, "restored");
			EventDispatcher.Tick();
			_settling = false;
			_now += 1;
			EventDispatcher.Tick();
			_now += 1;
			EventDispatcher.Tick();
			Assert.Empty(_spoken);
			Assert.Equal(0, EventDispatcher.History.Count);
		}

		// Nothing else is withheld while the game settles: a save made before the first unpause.
		[Fact]
		public void Any_other_event_raised_while_the_game_settles_is_spoken_as_it_happens() {
			_settling = true;
			EventDispatcher.Raise(_cycle, "Saved");
			TickPastTheWindow();
			EventTestKit.AssertLines(_spoken, "Saved");
		}

		// The notifications standing at load are held and spoken once the game runs.
		[Fact]
		public void A_held_event_waits_while_the_game_settles_and_is_spoken_after() {
			var standing = EventRegistry.Register(new EventDef("standing", EventTestKit.Duplicants, () => "standing", heldAtLoad: true));
			_settling = true;
			EventDispatcher.Raise(standing, "Stress");
			EventDispatcher.Raise(standing, "Stress");
			_now += 5;
			EventDispatcher.Tick();
			Assert.Empty(_spoken);
			_settling = false;
			EventDispatcher.Tick();
			_now += 1;
			EventDispatcher.Tick();
			Assert.Single(_spoken);
			Assert.Contains("Stress", _spoken[0]);
			Assert.Contains("2", _spoken[0]); // collapsed into one line with its count
		}

		[Fact]
		public void Start_refuses_to_run_without_speech_clock_and_load_gate() {
			EventDispatcher.Dispose();
			EventDispatcher.Loading = null;
			Assert.Throws<InvalidOperationException>(() => EventDispatcher.Start());
		}
	}
}
