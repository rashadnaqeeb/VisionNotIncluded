using System;
using OniAccess.UI.Graph;

namespace OniAccess.Screens.Knowledge {
	internal static class NodeAnswers {
		/// <summary>Enter runs <paramref name="act"/>, and what it returns is
		/// spoken as the key's answer (null for nothing).</summary>
		public static NodeVtable OnEnter(this NodeVtable node, Func<string> act) {
			string answer = null;
			node.OnActivate = () => answer = act();
			node.StateText = () => answer;
			return node;
		}
	}
}
