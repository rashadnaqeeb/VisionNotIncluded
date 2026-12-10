using System;
using System.Collections.Generic;
using OniAccess.Input;
using OniAccess.Util;
using UnityEngine;
using Xunit;

namespace OniAccess.Tests {
	/// <summary>Where each log level goes, and the default keys a Mac does not get.</summary>
	public class LogTests: IDisposable {
		private readonly Action<string> _log = Log.LogFn, _warn = Log.WarnFn, _error = Log.ErrorFn;

		public void Dispose() {
			Log.LogFn = _log;
			Log.WarnFn = _warn;
			Log.ErrorFn = _error;
			InputUtil.IsMacOverride = null;
			InputManager.Reset();
		}

		// A Log.Error that reached the warning sink would stop errors ending the session,
		// and nobody would hear of the lost feature.
		[Fact]
		public void EachLevelReachesItsOwnUnitySink() {
			var heard = new List<string>();
			LogUnityBackend.Install(m => heard.Add("log " + m), m => heard.Add("warning " + m), m => heard.Add("error " + m));
			Log.Info("i");
			Log.Warn("w");
			Log.Error("e");
			Assert.Equal(new[] { "log [OniAccess] i", "warning [OniAccess] w", "error [OniAccess] e" }, heard.ToArray());
		}

		// Alt+H would be Command+H on a Mac, which hides the game: such a key has no default there.
		[Fact]
		public void AKeyNotForTheMacHasNoDefaultThereAndOneElsewhere() {
			InputManager.Reset();
			InputUtil.IsMacOverride = true;
			var mac = InputManager.Register("test.mac", () => "mac", InputCategory.Global).AddBinding(KeyCode.H, alt: true, onMac: false);
			InputUtil.IsMacOverride = false;
			var windows = InputManager.Register("test.windows", () => "windows", InputCategory.Global).AddBinding(KeyCode.H, alt: true, onMac: false);
			Assert.Empty(mac.Bindings);
			Assert.Single(windows.Bindings);
		}
	}
}
