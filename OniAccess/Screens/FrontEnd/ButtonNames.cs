using System;
using OniAccess.UI.Controls;
using UnityEngine;

namespace OniAccess.Screens.FrontEnd {
	internal static class ButtonNames {
		/// <summary>The text a button shows, or the given name where it shows
		/// none (a picture).</summary>
		public static Func<string> TextOr(Component button, Func<string> fallback) => () => {
			string text = Spoken.Texts(button);
			return Spoken.IsBlank(text) ? fallback() : text;
		};
	}
}
