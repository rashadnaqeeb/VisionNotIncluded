using System.Collections.Generic;
using OniAccess.GameHelpers;
using UnityEngine;

namespace OniAccess.Map.Cursor.Readout {
	/// <summary>When a section may speak.</summary>
	public enum SectionVisibility {
		/// <summary>Only on a cell the player has revealed. The default, and what
		/// every section that reads the world is.</summary>
		Revealed,
		/// <summary>Also in the fog: a section that reads the player's own state
		/// and nothing of the world (a selection being dragged out).</summary>
		Always,
	}

	/// <summary>
	/// One concern of the tile readout. A section is stateless: it reads the
	/// live game for the cell it is given and adds zero or more pieces of text.
	/// The composer joins every section's pieces with ", ".
	///
	/// The fog rule is not a section's to write. A section declares when it is
	/// visible, and the composer leaves a <see cref="SectionVisibility.Revealed"/>
	/// section out on an unrevealed cell. A section that looks at other cells
	/// (a port a few cells away, a bridge's end) reads them through
	/// <see cref="CellContext.ObjectAt"/> and <see cref="CellContext.IsRevealed"/>,
	/// which answer nothing for a cell in the fog.
	///
	/// Every piece of text is the game's own or a <c>LocString</c> of the mod.
	/// </summary>
	public interface ICellSection {
		SectionVisibility Visibility { get; }

		/// <summary>Add this section's text for a cell to <paramref name="into"/>.
		/// Empty and null pieces are dropped by the composer.</summary>
		void Read(int cell, CellContext ctx, List<string> into);
	}

	/// <summary>Base for a section that reads the world: visible on revealed cells only.</summary>
	public abstract class CellSection: ICellSection {
		public virtual SectionVisibility Visibility => SectionVisibility.Revealed;
		public abstract void Read(int cell, CellContext ctx, List<string> into);
	}

	/// <summary>
	/// What the sections of one readout share: the overlay the readout is for,
	/// the objects already read, and the fog test for other cells.
	/// </summary>
	public sealed class CellContext {
		private readonly HashSet<GameObject> _claimed = new HashSet<GameObject>();

		/// <summary>The cell being read.</summary>
		public int Cell { get; private set; }

		/// <summary>The overlay the player is looking at, read once per readout.</summary>
		public HashedString Overlay { get; private set; }

		/// <summary>The utility network the overlay shows, or null.</summary>
		public UtilityType Network { get; private set; }

		internal void Begin(int cell, HashedString overlay) {
			_claimed.Clear();
			Cell = cell;
			Overlay = overlay;
			Network = UtilityNetworks.ForOverlay(overlay);
		}

		/// <summary>Mark an object as read by this section, so no later section
		/// reads it again. False when another section already has it.</summary>
		public bool Claim(GameObject go) => _claimed.Add(go);

		/// <summary>Whether an earlier section has read this object.</summary>
		public bool IsClaimed(GameObject go) => _claimed.Contains(go);

		/// <summary>Whether a cell may be read: it is on the grid and revealed.</summary>
		public bool IsRevealed(int cell) => Fog.IsRevealed(cell);

		/// <summary>The object on a layer of a cell, or null when there is none
		/// or the cell is in the fog or off the grid. Use this for every cell
		/// other than the one being read.</summary>
		public GameObject ObjectAt(int cell, ObjectLayer layer) => ObjectAt(cell, (int)layer);

		public GameObject ObjectAt(int cell, int layer) => Fog.IsRevealed(cell) ? Grid.Objects[cell, layer] : null;
	}
}
