using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using OniAccess.Events;
using OniAccess.Input;
using OniAccess.Settings;
using OniAccess.Util;
using Xunit;

namespace OniAccess.Tests {
	/// <summary>
	/// The module's load order, for the part that needs no game: every area
	/// registers its settings, in the order of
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
		public void EveryAreaRegistersItsSettingsInOrder() {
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

		// Left out of the list, an area's file compiles and none of it ever runs.
		[Fact]
		public void EveryAreaIsListedOnce() {
			var written = typeof(Area).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(Area)));
			Assert.Equal(written.Select(t => t.FullName).OrderBy(n => n), Areas.All.Select(a => a.GetType().FullName).OrderBy(n => n));
		}

		// An entry point misspelt, or written without "override", compiles and is
		// never called.
		[Fact]
		public void AnAreasPublicMethodsAreItsEntryPoints() {
			var uncalled = Areas.All.SelectMany(a => a.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
				.Where(m => m.GetBaseDefinition().DeclaringType != typeof(Area))
				.Select(m => m.DeclaringType.Name + "." + m.Name).ToList();
			Assert.True(uncalled.Count == 0, string.Join("; ", uncalled));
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
