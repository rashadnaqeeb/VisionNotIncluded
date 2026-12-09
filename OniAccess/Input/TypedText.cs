using System;
using System.Text;

namespace OniAccess.Input {
	/// <summary>
	/// The characters typed this frame: the one source of typed text the type-ahead search reads.
	/// Real typing comes from Unity's <c>Input.inputString</c>, which holds every character of the
	/// frame, text composed by an input method included; the dev server's injected text lands in
	/// the same buffer, so both drive the same code.
	///
	/// <see cref="Tick"/> fills the buffer at the start of the frame (the input manager calls it
	/// before it dispatches the keys), readers take from it during the frame, and
	/// <see cref="EndFrame"/> drops what nobody read.
	/// </summary>
	public static class TypedText {
		private static readonly StringBuilder _pending = new StringBuilder();

		/// <summary>The characters typed since the last frame.</summary>
		internal static Func<string> Source = () => UnityEngine.Input.inputString;

		/// <summary>Whether any key is down. Held, a key types its character again and again.</summary>
		internal static Func<bool> KeyDown = () => UnityEngine.Input.anyKey;

		/// <summary>Whether Backspace went down this frame. The typed text does not carry it on
		/// every platform, so the key itself is asked: this is the typed-text source, the one
		/// place besides the bindings that reads the keyboard.</summary>
		internal static Func<bool> BackspaceDown = () => UnityEngine.Input.GetKeyDown(UnityEngine.KeyCode.Backspace);

		// A character that has been consumed and whose key may still be down.
		private static char _spent;
		// A key whose own character was dropped and which may still be down.
		private static bool _spentKey;

		/// <summary>Read this frame's characters. Once per frame, before the keys are dispatched.</summary>
		public static void Tick() {
			string typed = Source();
			_pending.Append(typed);
			if (BackspaceDown() && typed.IndexOf('\b') < 0 && typed.IndexOf((char)127) < 0) _pending.Append('\b');
			if (_spentKey) {
				// The frame the key comes up is dropped too: a last repeat can arrive with it.
				_pending.Length = 0;
				_spentKey = KeyDown();
			}
			if (_spent == '\0') return;
			if (KeyDown()) Remove(_spent);
			else _spent = '\0';
		}

		/// <summary>Whether this character was typed this frame; takes it out of the buffer. Its
		/// repeats are dropped until the key is released, so one press is one character.</summary>
		public static bool Consume(char c) {
			if (!Remove(c)) return false;
			_spent = c;
			return true;
		}

		/// <summary>Whether this character was typed this frame and is still in the buffer.</summary>
		public static bool Contains(char c) {
			for (int i = 0; i < _pending.Length; i++)
				if (_pending[i] == c) return true;
			return false;
		}

		/// <summary>The character of the key being handled is the key's own, not typing: drop it,
		/// and whatever the key types while it stays down. For a key that moves focus into a
		/// menu, where its own letter would otherwise start a search there.</summary>
		public static void SpendKey() {
			_pending.Length = 0;
			_spentKey = true;
		}

		private static bool Remove(char c) {
			if (!Contains(c)) return false;
			_pending.Replace(c.ToString(), "");
			return true;
		}

		/// <summary>This frame's characters, emptying the buffer. The empty string when nothing was typed.</summary>
		public static string Take() {
			if (_pending.Length == 0) return string.Empty;
			string typed = _pending.ToString();
			_pending.Length = 0;
			return typed;
		}

		/// <summary>Drop what nothing read this frame, so a character typed while no reader wanted
		/// it cannot surface later.</summary>
		public static void EndFrame() => _pending.Length = 0;

#if DEBUG
		/// <summary>Add characters as if typed (the dev server's route). They are read by this
		/// frame's readers, or dropped at its end.</summary>
		public static void Inject(string chars) {
			if (!string.IsNullOrEmpty(chars)) _pending.Append(chars);
		}
#endif

		/// <summary>Empty the buffer and forget any held key (module Dispose).</summary>
		public static void Reset() {
			_pending.Length = 0;
			_spent = '\0';
			_spentKey = false;
		}
	}
}
