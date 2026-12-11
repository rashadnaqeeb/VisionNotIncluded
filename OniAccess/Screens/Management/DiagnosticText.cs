using OniAccess.GameHelpers;

namespace OniAccess.Screens.Management {
	internal static class DiagnosticText {
		/// <summary>What a diagnostic says now, as the sidebar shows it: its message, or
		/// its opinion where it has none, then its value where it has one.</summary>
		internal static string Now(ColonyDiagnostic diagnostic) {
			string message = diagnostic.LatestResult.Message;
			string text = string.IsNullOrWhiteSpace(message) ? DiagnosticOpinion.OpinionWord(diagnostic.LatestResult.opinion) : message;
			string value = PresentedValue(diagnostic);
			return string.IsNullOrEmpty(value) ? text : text + ", " + value;
		}

		// The value the panel shows beside a diagnostic: its current or its averaged value,
		// per its presentation setting.
		private static string PresentedValue(ColonyDiagnostic diagnostic) {
			var builder = KleiStringBuilder.BorrowFromPool();
			if (diagnostic.presentationSetting == ColonyDiagnostic.PresentationSetting.CurrentValue)
				diagnostic.AppendCurrentValueString(ref builder);
			else
				diagnostic.AppendAverageValueString(ref builder);
			return builder.TakeContent();
		}
	}
}
