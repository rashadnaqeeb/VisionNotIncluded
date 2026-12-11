using System;
using System.Collections.Generic;
using OniAccess.Input;
using UnityEngine;
using Xunit;

namespace OniAccess.Tests.Input {
	/// <summary>The input layer's capture of the next key, for a key bindings row.</summary>
	public class KeyCaptureTests: IDisposable {
		private KeyCode _down = KeyCode.None;
		private readonly List<KeyboardBinding> _taken = new List<KeyboardBinding>();

		public KeyCaptureTests() {
			InputManager.Reset();
			KeyCapture.KeyPressedNow = key => key == _down;
			KeyCapture.WithHeldModifiers = key => new KeyboardBinding(key, ctrl: true);
		}

		public void Dispose() => InputManager.Reset();

		// The capture takes one key, with its modifiers, and the frame with it; Escape is
		// never taken (it cancels), and a stopped capture takes nothing.
		[Fact]
		public void TheNextKeyIsTakenOnceEscapeNeverAndAStoppedCaptureNothing() {
			KeyCapture.Next(_taken.Add);
			Assert.False(KeyCapture.Taken());
			_down = KeyCode.Escape;
			Assert.False(KeyCapture.Taken());
			_down = KeyCode.K;
			Assert.True(KeyCapture.Taken());
			Assert.False(KeyCapture.Taken());
			Assert.Single(_taken);
			Assert.Equal(KeyCode.K, _taken[0].Key);
			Assert.True(_taken[0].Ctrl);

			KeyCapture.Next(_taken.Add);
			KeyCapture.Stop();
			Assert.False(KeyCapture.Taken());
			Assert.Single(_taken);
		}
	}
}
