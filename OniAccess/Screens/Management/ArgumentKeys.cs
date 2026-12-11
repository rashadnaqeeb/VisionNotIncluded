using System;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.Management {
	/// <summary>
	/// Keys that do one job with a value each (a digit to set, a step up or down):
	/// the keys share an id, and the focused line has one entry for them.
	/// </summary>
	internal static class ArgumentKeys {
		// The value of the key being run, set just before the focused line's entry runs.
		private static int _argument;

		/// <summary>Run the focused line's entry for <paramref name="key"/>; a line
		/// with none refuses.</summary>
		public static void Run(string key, int argument) {
			_argument = argument;
			if (!Navigation.RunKey(key)) Press.Refused();
		}

		/// <summary>What the keys do on this line; what <paramref name="act"/>
		/// returns is spoken as the answer (null for nothing).</summary>
		public static NodeVtable OnKeys(this NodeVtable node, string key, Func<int, string> act) {
			string answer = null;
			return node.On(key, () => answer = act(_argument), () => answer);
		}
	}
}
