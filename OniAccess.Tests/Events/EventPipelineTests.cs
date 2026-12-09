using System.Collections.Generic;
using OniAccess.Events;
using Xunit;

namespace OniAccess.Tests {
	/// <summary>The event pipeline's rules: batching, collapsing, order, repeats, and what goes to
	/// speech and what to the history.</summary>
	public class EventPipelineTests {
		private readonly List<string> _spoken = new List<string>();
		private readonly List<EventRecord> _kept = new List<EventRecord>();
		private readonly EventPipeline _pipeline;

		private static readonly EventDef Research = EventTestKit.Def("research");
		private static readonly EventDef Trapped = EventTestKit.Def("trapped", priority: -10);
		private static readonly EventDef Discovery = EventTestKit.Def("discovery", priority: 20);
		private static readonly EventDef Alert = EventTestKit.Def("alerts", priority: 10, repeatSeconds: 60);

		public EventPipelineTests() {
			_pipeline = new EventPipeline {
				Speak = _spoken.Add,
				Record = _kept.Add,
			};
		}

		private void Raise(EventDef def, string text, double now, EventPlace? place = null)
			=> _pipeline.Raise(new EventLine(def, text) { Place = place }, now);

		[Fact]
		public void A_line_waits_for_the_batch_window_then_is_spoken_and_kept() {
			Raise(Research, "Research complete", 10);
			_pipeline.Tick(10 + EventPipeline.BatchSeconds / 2);
			Assert.Empty(_spoken);
			_pipeline.Tick(10 + EventPipeline.BatchSeconds);
			EventTestKit.AssertLines(_spoken, "Research complete");
			var kept = Assert.Single(_kept);
			Assert.Equal("Research complete", kept.Text);
			Assert.Equal(10 + EventPipeline.BatchSeconds, kept.Time);
			Assert.Equal(0, _pipeline.PendingCount);
		}

		[Fact]
		public void The_window_runs_from_the_first_line_and_later_lines_do_not_extend_it() {
			Raise(Research, "one", 10);
			Raise(Research, "two", 10 + EventPipeline.BatchSeconds * 0.8);
			_pipeline.Tick(10 + EventPipeline.BatchSeconds + 0.01);
			EventTestKit.AssertLines(_spoken, "one", "two");
		}

		[Fact]
		public void Identical_lines_of_one_event_become_one_with_a_count_and_the_first_place() {
			Raise(Alert, "Stress", 0);
			Raise(Alert, "Stress", 0, new EventPlace(0, 45));
			Raise(Alert, "Stress", 0, new EventPlace(1, 99));
			_pipeline.Flush(1);
			EventTestKit.AssertLines(_spoken, "Stress x3");
			var kept = Assert.Single(_kept);
			Assert.Equal("Stress x3", kept.Text);
			Assert.Equal(new EventPlace(0, 45), kept.Place);
		}

		[Fact]
		public void The_same_text_from_two_events_is_not_collapsed() {
			// The same key in two groups: they are two events all the same.
			Raise(EventTestKit.Def("same", EventTestKit.Colony), "same", 0);
			Raise(EventTestKit.Def("same", EventTestKit.Duplicants), "same", 0);
			_pipeline.Flush(1);
			EventTestKit.AssertLines(_spoken, "same", "same");
		}

		[Fact]
		public void Lines_are_ordered_by_priority_then_by_arrival() {
			Raise(Discovery, "discovery", 0);
			Raise(Research, "research one", 0);
			Raise(Alert, "alert", 0);
			Raise(Trapped, "trapped", 0);
			Raise(Research, "research two", 0);
			_pipeline.Flush(1);
			EventTestKit.AssertLines(_spoken, "trapped", "research one", "research two", "alert", "discovery");
		}

		[Fact]
		public void A_repeat_within_the_events_repeat_time_is_dropped() {
			Raise(Alert, "Low food", 0);
			_pipeline.Flush(0);
			Raise(Alert, "Low food", 30);
			_pipeline.Flush(30);
			Raise(Alert, "Low oxygen", 31);
			_pipeline.Flush(31);
			Raise(Alert, "Low food", 61);
			_pipeline.Flush(61);
			EventTestKit.AssertLines(_spoken, "Low food", "Low oxygen", "Low food");
			Assert.Equal(3, _kept.Count);
		}

		[Fact]
		public void The_repeat_time_is_per_place() {
			Raise(Alert, "Building broken", 0, new EventPlace(0, 11));
			_pipeline.Flush(0);
			Raise(Alert, "Building broken", 30, new EventPlace(0, 88));
			Raise(Alert, "Building broken", 30.1, new EventPlace(0, 11));
			_pipeline.Flush(31);
			Assert.Equal(2, _spoken.Count);
			Assert.Equal(new EventPlace(0, 88), _kept[1].Place);
		}

		[Fact]
		public void An_event_without_a_repeat_time_repeats_freely() {
			Raise(Research, "Research complete", 0);
			_pipeline.Flush(0);
			Raise(Research, "Research complete", 1);
			_pipeline.Flush(1);
			Assert.Equal(2, _spoken.Count);
		}

		[Fact]
		public void A_silent_line_is_kept_and_not_spoken_and_an_unrecorded_one_the_reverse() {
			_pipeline.Raise(new EventLine(Alert, "Low food") { Silent = true, Place = new EventPlace(0, 2) }, 0);
			_pipeline.Raise(new EventLine(Alert, "Alerts: Low food, Low oxygen") { Unrecorded = true }, 0);
			_pipeline.Flush(1);
			EventTestKit.AssertLines(_spoken, "Alerts: Low food, Low oxygen");
			Assert.Equal("Low food", Assert.Single(_kept).Text);
		}

		[Fact]
		public void The_detail_goes_to_the_history_only() {
			_pipeline.Raise(new EventLine(Alert, "Stress") { Detail = "Meep, Bubbles" }, 0);
			_pipeline.Flush(1);
			EventTestKit.AssertLines(_spoken, "Stress");
			Assert.Equal("Stress. Meep, Bubbles", Assert.Single(_kept).Text);
		}

		[Fact]
		public void Clear_drops_what_is_waiting_and_forgets_repeats() {
			Raise(Alert, "Low food", 0);
			_pipeline.Flush(0);
			Raise(Alert, "pending", 1);
			_pipeline.Clear();
			_pipeline.Flush(2);
			Raise(Alert, "Low food", 3);
			_pipeline.Flush(3);
			EventTestKit.AssertLines(_spoken, "Low food", "Low food");
		}

		[Fact]
		public void Dropping_what_waits_keeps_the_repeat_memory() {
			Raise(Alert, "Low food", 0);
			_pipeline.Flush(0);
			Raise(Research, "waiting", 1);
			_pipeline.DropPending();
			Raise(Alert, "Low food", 2);
			_pipeline.Flush(2);
			EventTestKit.AssertLines(_spoken, "Low food");
		}
	}
}
