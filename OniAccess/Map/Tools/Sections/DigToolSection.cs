using System.Collections.Generic;
using OniAccess.GameHelpers;
using OniAccess.Map.Cursor.Readout;

namespace OniAccess.Map.Tools.Sections {
	/// <summary>"missing dig skill" when the cell's solid needs a digging skill
	/// no duplicant on its world has, then "dig order" with its priority.</summary>
	public sealed class DigToolSection: CellSection {
		public override void Read(int cell, CellContext ctx, List<string> into) {
			var element = Grid.Element[cell];
			if (element != null && element.IsSolid) {
				string perk = RequiredPerk(element.hardness);
				if (perk != null && !MinionResume.AnyMinionHasPerk(perk, Grid.WorldIdx[cell]))
					into.Add(STRINGS.ONIACCESS.TOOLS.MISSING_DIG_SKILL);
			}
			var dig = Grid.Objects[cell, (int)ObjectLayer.DigPlacer];
			if (dig == null || dig.GetComponent<Diggable>() == null) return;
			ctx.Claim(dig);
			var pri = dig.GetComponent<Prioritizable>();
			into.Add(pri != null
				? string.Format(STRINGS.ONIACCESS.TOOLS.DIG_ORDER_PRIORITY, PriorityFormat.FormatPriority(pri.GetMasterPriority()))
				: (string)STRINGS.ONIACCESS.TOOLS.DIG_ORDER);
		}

		// The hardness thresholds of the game's digging skills.
		private static string RequiredPerk(byte hardness) {
			var perks = Db.Get().SkillPerks;
			if (hardness == byte.MaxValue) return perks.CanDigUnobtanium.Id;
			if (hardness >= 251) return perks.CanDigRadioactiveMaterials.Id;
			if (hardness >= 200) return perks.CanDigSuperDuperHard.Id;
			if (hardness >= 150) return perks.CanDigNearlyImpenetrable.Id;
			if (hardness >= 50) return perks.CanDigVeryFirm.Id;
			return null;
		}
	}
}
