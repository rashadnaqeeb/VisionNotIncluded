using System;
using OniAccess.Events;
using Xunit;

namespace OniAccess.Tests {
	/// <summary>The history: where the player is as events arrive and as they step, the places it
	/// keeps, and its cap.</summary>
	public class EventHistoryTests {
		private readonly EventHistory _history = new EventHistory();

		private void Append(string text, EventPlace? place = null, double time = 0)
			=> _history.Append(new EventRecord(text, time, place));

		private string Back() { _history.Step(-1); return _history.Current?.Text; }
		private string On() { _history.Step(1); return _history.Current?.Text; }

		[Fact]
		public void The_first_step_either_way_reads_the_newest_event() {
			Append("one");
			Append("two");
			Assert.Equal("two", Back());
			Assert.Equal("one", Back());
			Append("three");
			Assert.Equal("three", On());
			Assert.Equal("two", Back());
		}

		[Fact]
		public void Stepping_past_either_end_stays_on_the_last_line_that_way() {
			Append("one");
			Append("two");
			Assert.Equal("two", Back());
			Assert.Equal("two", On());
			Assert.Equal("one", Back());
			Assert.Equal("one", Back());
		}

		[Fact]
		public void The_jump_goes_to_the_line_stepped_to_until_a_new_event_comes() {
			Append("geyser", new EventPlace(0, 55));
			Append("fire", new EventPlace(1, 22));
			Append("cycle");
			Assert.Equal(new EventPlace(1, 22), _history.JumpPlace); // the newest with a place
			Back();
			Assert.Null(_history.JumpPlace); // "cycle"
			Back();
			Back();
			Assert.Equal(new EventPlace(0, 55), _history.JumpPlace);
			Assert.Equal(new EventPlace(0, 55), _history.JumpPlace);
			Append("idle", new EventPlace(0, 77));
			Assert.Equal(new EventPlace(0, 77), _history.JumpPlace);
		}

		[Fact]
		public void A_line_keeps_the_time_it_was_spoken_at() {
			Append("one", time: 12.5);
			Append("two", time: 40);
			Back();
			Back();
			Assert.Equal(12.5, _history.Current.Value.Time);
		}

		[Fact]
		public void An_empty_history_has_no_line_and_no_place() {
			Assert.Null(Back());
			Assert.Null(_history.JumpPlace);
		}

		[Fact]
		public void Only_the_newest_lines_are_kept() {
			for (int i = 0; i <= EventHistory.Capacity; i++) Append("line " + i, new EventPlace(0, i));
			Assert.Equal(EventHistory.Capacity, _history.Count);
			for (int i = 0; i < EventHistory.Capacity + 5; i++) Back();
			Assert.Equal("line 1", _history.Current.Value.Text);
			Assert.Equal(new EventPlace(0, 1), _history.JumpPlace);
		}

		[Fact]
		public void Reset_empties_it_and_starts_over() {
			Append("one", new EventPlace(0, 1));
			Back();
			_history.Reset();
			Assert.Null(_history.JumpPlace);
			Append("two");
			Assert.Equal("two", Back());
		}
	}

	/// <summary>The events' switches in the settings tree.</summary>
	public class EventRegistryTests: IDisposable {
		private readonly FakeEventSettings _settings = new FakeEventSettings();

		public EventRegistryTests() {
			EventRegistry.Clear();
			EventRegistry.Settings = _settings;
		}

		public void Dispose() {
			EventRegistry.Clear();
			EventRegistry.Settings = null;
		}

		[Fact]
		public void An_event_gets_one_switch_at_its_group_and_key_with_its_default() {
			var on = EventRegistry.Register(EventTestKit.Def("cycle"));
			var off = EventRegistry.Register(EventTestKit.Def("sweeper", EventTestKit.Duplicants, defaultOn: false));
			EventTestKit.AssertLines(_settings.Categories, "events", "events.colony", "events.colony.cycle", "events.duplicants", "events.duplicants.sweeper");
			Assert.True(_settings.Values["events.colony.cycle.enabled"]);
			Assert.False(_settings.Values["events.duplicants.sweeper.enabled"]);
			Assert.Equal("events.duplicants.sweeper", EventRegistry.Path(off));
			Assert.True(EventRegistry.Enabled(on));
			Assert.False(EventRegistry.Enabled(off));
		}

		[Fact]
		public void The_categories_carry_the_mods_the_groups_and_the_events_names() {
			EventRegistry.Register(EventTestKit.Def("cycle"));
			Assert.Equal((string)STRINGS.ONIACCESS.EVENTS.SETTINGS, _settings.Labels["events"]);
			Assert.Equal("Colony", _settings.Labels["events.colony"]);
			Assert.Equal("cycle", _settings.Labels["events.colony.cycle"]);
			Assert.Equal((string)STRINGS.ONIACCESS.EVENTS.ANNOUNCE, _settings.Labels["events.colony.cycle.enabled"]);
		}

		[Fact]
		public void Groups_carry_their_own_order_whatever_order_events_register_in() {
			EventRegistry.Register(EventTestKit.Def("sweeper", EventTestKit.Duplicants));
			EventRegistry.Register(EventTestKit.Def("cycle", EventTestKit.Colony));
			Assert.True(_settings.Order["events.colony"] < _settings.Order["events.duplicants"]);
		}

		[Fact]
		public void The_switch_is_read_live() {
			var def = EventRegistry.Register(EventTestKit.Def("cycle"));
			_settings.Values["events.colony.cycle.enabled"] = false;
			Assert.False(EventRegistry.Enabled(def));
		}

		[Fact]
		public void The_same_event_twice_is_refused() {
			EventRegistry.Register(EventTestKit.Def("cycle"));
			Assert.Throws<InvalidOperationException>(() => EventRegistry.Register(EventTestKit.Def("cycle")));
		}

		[Fact]
		public void An_event_that_was_never_registered_is_refused() {
			Assert.Throws<InvalidOperationException>(() => EventRegistry.Enabled(EventTestKit.Def("cycle")));
		}
	}
}
