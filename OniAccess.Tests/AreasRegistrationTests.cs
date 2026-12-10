using System;
using System.Collections.Generic;
using OniAccess.Events;
using OniAccess.Input;
using OniAccess.Settings;
using OniAccess.Util;
using Xunit;

namespace OniAccess.Tests {
	/// <summary>
	/// The module's load order, for the part that needs no game: every area
	/// registers its settings and its events, in the order of
	/// <see cref="Areas.All"/>, after exactly what <see cref="ModuleMain"/> has
	/// made ready by then. An area that needs something a later step provides
	/// fails here and not as a module that does not load.
	/// </summary>
	public class AreasRegistrationTests: IDisposable {
		private readonly Action<string> _errorFn = Log.ErrorFn;
		private readonly List<string> _errors = new List<string>();
		private readonly Func<int> _readSystemRate = OniAccess.Speech.SpeechManager.ReadSystemRate;

		public AreasRegistrationTests() {
			Log.ErrorFn = _errors.Add;
			// The one thing an area's settings step asks of the machine.
			OniAccess.Speech.SpeechManager.ReadSystemRate = () => 50;
			ModSettings.Reset();
			InputManager.Reset();
			EventsCore.Dispose();
		}

		public void Dispose() {
			EventsCore.Dispose();
			OniAccess.Speech.SpeechManager.Shutdown();
			OniAccess.Speech.SpeechManager.ReadSystemRate = _readSystemRate;
			CoreSettings.Reset();
			ModSettings.Reset();
			InputManager.Reset();
			Log.ErrorFn = _errorFn;
		}

		[Fact]
		public void EveryAreaRegistersItsSettingsAndEventsInOrder() {
			ModuleMain.BeforeAreaSettings(); // the step ModuleMain.Load itself runs before the areas

			var failures = new List<string>();
			foreach (var area in Areas.All) {
				try {
					area.RegisterSettings();
				} catch (Exception e) {
					failures.Add(area.Name + ": " + e.GetType().Name + ": " + e.Message);
				}
			}
			Assert.True(failures.Count == 0, string.Join("; ", failures));
			Assert.True(_errors.Count == 0, string.Join("; ", _errors));
		}

		// An event registered from an area's settings step gets its switch in the
		// settings tree, whichever area it is: the dispatcher's seam is set before
		// the first area runs.
		[Fact]
		public void AnEventCanBeRegisteredOnceTheCoreIsPrepared() {
			ModuleMain.BeforeAreaSettings();
			var group = new EventGroup("test", () => "test group", 1);
			var def = EventRegistry.Register(new EventDef("thing", group, () => "thing happened"));
			Assert.True(EventRegistry.Enabled(def));
			Assert.NotNull(ModSettings.GetCategory(EventRegistry.Path(def)));
		}

		// The events' groups are listed by their number, whichever area registered first.
		[Fact]
		public void EventGroupsAreListedByTheirOrderNotByWhoRegisteredFirst() {
			ModuleMain.BeforeAreaSettings();
			var later = new EventGroup("later", () => "later", 2);
			var sooner = new EventGroup("sooner", () => "sooner", 1);
			EventRegistry.Register(new EventDef("a", later, () => "a"));
			EventRegistry.Register(new EventDef("b", sooner, () => "b"));
			var groups = ModSettings.GetCategory(EventRegistry.RootKey).Children;
			Assert.Equal("sooner", groups[0].Key);
			Assert.Equal("later", groups[1].Key);
		}

		// A key registered after the binding settings were made would have none,
		// and a rebind of it would be lost: that is refused loudly.
		[Fact]
		public void AKeyRegisteredAfterTheBindingsWereMadeIsRefused() {
			InputManager.Register("test.early", () => "early", InputCategory.Global);
			CoreSettings.RegisterBindings();
			Assert.Throws<InvalidOperationException>(() => InputManager.Register("test.late", () => "late", InputCategory.Global));
		}
	}
}
