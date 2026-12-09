namespace OniAccess.GameHelpers {
	/// <summary>The mod's word for a colony diagnostic's opinion, for a diagnostic with no message of its own.</summary>
	public static class DiagnosticOpinion {
		public static string OpinionWord(ColonyDiagnostic.DiagnosticResult.Opinion opinion) {
			switch (opinion) {
				case ColonyDiagnostic.DiagnosticResult.Opinion.DuplicantThreatening:
					return (string)STRINGS.ONIACCESS.DIAGNOSTICS.OPINION_CRITICAL;
				case ColonyDiagnostic.DiagnosticResult.Opinion.Bad:
					return (string)STRINGS.ONIACCESS.DIAGNOSTICS.OPINION_BAD;
				case ColonyDiagnostic.DiagnosticResult.Opinion.Warning:
					return (string)STRINGS.ONIACCESS.DIAGNOSTICS.OPINION_WARNING;
				case ColonyDiagnostic.DiagnosticResult.Opinion.Concern:
					return (string)STRINGS.ONIACCESS.DIAGNOSTICS.OPINION_CONCERN;
				case ColonyDiagnostic.DiagnosticResult.Opinion.Suggestion:
					return (string)STRINGS.ONIACCESS.DIAGNOSTICS.OPINION_SUGGESTION;
				case ColonyDiagnostic.DiagnosticResult.Opinion.Normal:
					return (string)STRINGS.ONIACCESS.DIAGNOSTICS.OPINION_NORMAL;
				case ColonyDiagnostic.DiagnosticResult.Opinion.Good:
					return (string)STRINGS.ONIACCESS.DIAGNOSTICS.OPINION_GOOD;
				default:
					return (string)STRINGS.ONIACCESS.DIAGNOSTICS.OPINION_NORMAL;
			}
		}
	}
}
