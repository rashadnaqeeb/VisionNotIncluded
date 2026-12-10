using System.Collections.Generic;
using OniAccess.GameHelpers;

namespace OniAccess.Map.Cursor.ConduitTracking {
	/// <summary>
	/// The recent flow of every conduit of one kind (gas, liquid, rail): which
	/// way its contents left and what they were, for the last
	/// <see cref="BufferSize"/> game seconds. The game keeps only the last
	/// step's flow, so this history is recorded as the game makes it: one
	/// sample per step of the game's conduit flow (<see cref="FlowCapture"/>).
	///
	/// Public for the flow sound, which reads it as the readout does.
	/// </summary>
	public sealed class FlowTracker {
		public const int BufferSize = 20;

		/// <summary>
		/// Normalized direction values shared across ConduitFlow.FlowDirections
		/// (flags byte) and SolidConduitFlow.FlowDirection (plain enum).
		/// </summary>
		public const int DirNone = 0;
		public const int DirUp = 1;
		public const int DirDown = 2;
		public const int DirLeft = 3;
		public const int DirRight = 4;

		private int[] _buffer;
		private Tag[] _contentBuffer;
		private int _writePos;
		private int _conduitCount;
		private int _samplesRecorded;

		/// <summary>The trackers of the running game, made by
		/// <see cref="FlowCapture"/>. Null while no game is running.</summary>
		public static FlowTracker Gas { get; internal set; }
		public static FlowTracker Liquid { get; internal set; }
		public static FlowTracker Solid { get; internal set; }

		/// <summary>The tracker of a network that carries contents; null for
		/// the others (power, automation, tubes).</summary>
		public static FlowTracker For(UtilityType network) {
			switch (network.ConduitType) {
				case ConduitType.Gas: return Gas;
				case ConduitType.Liquid: return Liquid;
				case ConduitType.Solid: return Solid;
				default: return null;
			}
		}

		/// <summary>Forget the history. The game renumbers its conduits when
		/// it rebuilds them, so the old samples describe other pipes.</summary>
		internal void Clear() {
			_buffer = null;
			_contentBuffer = null;
			_writePos = 0;
			_conduitCount = 0;
			_samplesRecorded = 0;
		}

		/// <summary>Sample a liquid or gas flow, after its step.</summary>
		internal void RecordFluid(ConduitFlow flow) {
			int count = flow.soaInfo.NumEntries;
			if (count == 0) return;
			BeginSample(count);
			for (int i = 0; i < count; i++) {
				var info = flow.soaInfo.GetLastFlowInfo(i);
				int dir = NormalizeFluidDirection(info.direction);
				SimHashes element = info.contents.element;
				// A bridge empties its input cell within the step, so the game
				// records no direction there; the bridge's own transfer has it.
				if (dir == DirNone
						&& BridgeFlowCapture.TryGet(flow.soaInfo.GetCell(i),
							out SimHashes bridgeElement, out int bridgeDir)) {
					dir = bridgeDir;
					element = bridgeElement;
				}
				SetSample(i, dir, dir == DirNone ? Tag.Invalid : ElementTag(element));
			}
			EndSample();
		}

		/// <summary>Sample the rail flow, after its step.</summary>
		internal void RecordSolid(SolidConduitFlow flow) {
			var soa = flow.soaInfo;
			int count = soa.NumEntries;
			if (count == 0) return;
			BeginSample(count);
			for (int i = 0; i < count; i++) {
				int dir = NormalizeSolidDirection(soa.GetLastFlowInfo(i).direction);
				SetSample(i, dir, dir == DirNone ? Tag.Invalid : CarriedItemTag(flow, soa, i));
			}
			EndSample();
		}

		/// <summary>Start one sample of <paramref name="conduitCount"/>
		/// conduits. A change in their number starts the history afresh: the
		/// game renumbers its conduits when it rebuilds them.</summary>
		internal void BeginSample(int conduitCount) {
			if (_conduitCount == conduitCount && _buffer != null) return;
			int size = conduitCount * BufferSize;
			_buffer = new int[size];
			_contentBuffer = new Tag[size];
			_conduitCount = conduitCount;
			_writePos = 0;
			_samplesRecorded = 0;
		}

		/// <summary>One conduit's part of the sample: the direction its
		/// contents left in (a <c>Dir</c> constant) and what they were.</summary>
		internal void SetSample(int conduitIdx, int dir, Tag content) {
			int idx = _writePos * _conduitCount + conduitIdx;
			_buffer[idx] = dir;
			_contentBuffer[idx] = content;
		}

		internal void EndSample() {
			_writePos = (_writePos + 1) % BufferSize;
			if (_samplesRecorded < BufferSize)
				_samplesRecorded++;
		}

		/// <summary>
		/// Prefab tag of the item that left this conduit cell during the
		/// step that was just simulated. Initial contents hold the item as
		/// it was before the move, which is what the direction describes.
		/// Returns an invalid tag when the item no longer exists: a
		/// receptacle consuming it in the same step can stack it onto an
		/// existing pile, which destroys the incoming pickupable. The
		/// direction is still recorded, it just goes unnamed.
		/// </summary>
		private static Tag CarriedItemTag(SolidConduitFlow flow,
				SolidConduitFlow.SOAInfo soa, int conduitIdx) {
			var contents = soa.GetInitialContents(conduitIdx);
			var pickupable = flow.GetPickupable(contents.pickupableHandle);
			return pickupable != null ? pickupable.PrefabID() : Tag.Invalid;
		}

		private static Tag ElementTag(SimHashes hash) {
			var element = ElementLoader.FindElementByHash(hash);
			return element != null ? element.tag : Tag.Invalid;
		}

		/// <summary>
		/// Returns direction percentages for the given conduit index.
		/// Counts are filled into the provided array indexed by DirNone..DirRight.
		/// Returns the number of samples used as the denominator.
		/// </summary>
		public int GetDirectionCounts(int conduitIdx, int[] counts) {
			counts[DirNone] = 0;
			counts[DirUp] = 0;
			counts[DirDown] = 0;
			counts[DirLeft] = 0;
			counts[DirRight] = 0;

			if (_buffer == null || conduitIdx < 0 || conduitIdx >= _conduitCount)
				return 0;

			int samples = _samplesRecorded < BufferSize
				? _samplesRecorded : BufferSize;
			if (samples == 0) return 0;

			int startSlot = _samplesRecorded < BufferSize
				? 0 : _writePos;
			for (int i = 0; i < samples; i++) {
				int slot = (startSlot + i) % BufferSize;
				int dir = _buffer[slot * _conduitCount + conduitIdx];
				counts[dir]++;
			}
			return samples;
		}

		/// <summary>
		/// Returns per-content direction counts for the given conduit index.
		/// Each dictionary entry maps a content tag (pipe element or rail
		/// item) to a 5-element int array indexed by DirNone..DirRight. Only
		/// entries with directional flow (DirNone excluded) are added.
		/// Content that could not be identified groups under Tag.Invalid.
		/// Returns the sample count.
		/// </summary>
		public int GetContentDirectionCounts(int conduitIdx,
				Dictionary<Tag, int[]> counts) {
			counts.Clear();
			if (_buffer == null || conduitIdx < 0 || conduitIdx >= _conduitCount)
				return 0;

			int samples = _samplesRecorded < BufferSize
				? _samplesRecorded : BufferSize;
			if (samples == 0) return 0;

			int startSlot = _samplesRecorded < BufferSize
				? 0 : _writePos;
			for (int i = 0; i < samples; i++) {
				int slot = (startSlot + i) % BufferSize;
				int idx = slot * _conduitCount + conduitIdx;
				int dir = _buffer[idx];
				if (dir == DirNone) continue;
				Tag content = _contentBuffer[idx];
				if (!counts.TryGetValue(content, out int[] dirs)) {
					dirs = new int[5];
					counts[content] = dirs;
				}
				dirs[dir]++;
			}
			return samples;
		}

		private static int NormalizeFluidDirection(ConduitFlow.FlowDirections dir) {
			switch (dir) {
				case ConduitFlow.FlowDirections.Up: return DirUp;
				case ConduitFlow.FlowDirections.Down: return DirDown;
				case ConduitFlow.FlowDirections.Left: return DirLeft;
				case ConduitFlow.FlowDirections.Right: return DirRight;
				default: return DirNone;
			}
		}

		private static int NormalizeSolidDirection(SolidConduitFlow.FlowDirection dir) {
			switch (dir) {
				case SolidConduitFlow.FlowDirection.Up: return DirUp;
				case SolidConduitFlow.FlowDirection.Down: return DirDown;
				case SolidConduitFlow.FlowDirection.Left: return DirLeft;
				case SolidConduitFlow.FlowDirection.Right: return DirRight;
				default: return DirNone;
			}
		}
	}
}
