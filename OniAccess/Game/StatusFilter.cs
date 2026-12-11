using System.Collections.Generic;
using OniAccess.Util;

namespace OniAccess.GameHelpers {
	/// <summary>
	/// Decides which building status items to speak based on the active overlay.
	/// Overlay-specific warnings only appear when their overlay is active;
	/// the default set covers everything else.
	/// </summary>
	public static class StatusFilter {
		/// <summary>The lists: sets of <c>StatusItem.Id</c>.</summary>
		private sealed class Lists {
			/// <summary>The items that speak only in one overlay, by overlay mode.</summary>
			public readonly Dictionary<HashedString, HashSet<string>> ByOverlay = new Dictionary<HashedString, HashSet<string>>();

			/// <summary>All of <see cref="ByOverlay"/>, which the default view leaves out.</summary>
			public readonly HashSet<string> AnyOverlay = new HashSet<string>();

			/// <summary>Overlay items that speak in the default view too: warnings
			/// about a building's own job that an overlay explains further.</summary>
			public HashSet<string> SharedWithDefault;

			/// <summary>Neutral items the default view speaks.</summary>
			public HashSet<string> AlwaysNeutrals;
		}

		private static Lists _lists;

		/// <summary>
		/// The lists, built from the game's own status items the first time
		/// they are needed (the database does not exist when the module loads).
		/// Each entry names a field of the game's database, so a renamed status
		/// item is a build error; one the game left null is reported once.
		/// </summary>
		private static void EnsureInitialized() {
			if (_lists != null) return;
			var b = Db.Get().BuildingStatusItems;
			Configure(
				new Dictionary<HashedString, StatusItem[]> {
					[OverlayModes.Power.ID] = new[] {
						b.NeedPower, b.NotEnoughPower, b.PowerLoopDetected,
						b.NoWireConnected, b.NoPowerConsumers, b.WireDisconnected,
						b.GeneratorOffline, b.PowerButtonOff, b.Overloaded,
						b.ReactorRefuelDisabled,
					},
					[OverlayModes.GasConduits.ID] = new[] {
						b.NeedGasIn, b.NeedGasOut, b.GasPipeEmpty,
						b.GasVentObstructed, b.GasVentOverPressure, b.NoGasElementToPump,
					},
					[OverlayModes.LiquidConduits.ID] = new[] {
						b.NeedLiquidIn, b.NeedLiquidOut, b.LiquidPipeEmpty,
						b.LiquidVentObstructed, b.LiquidVentOverPressure,
						b.NoLiquidElementToPump,
						b.OutputPipeFull, b.OutputPipeFull_Lavatory,
					},
					[OverlayModes.SolidConveyor.ID] = new[] {
						b.NeedSolidIn, b.NeedSolidOut,
					},
					[OverlayModes.Logic.ID] = new[] {
						b.NoLogicWireConnected, b.LogicOverloaded,
						b.LogicSwitchStatusActive, b.LogicSwitchStatusInactive,
						b.LogicSensorStatusActive, b.LogicSensorStatusInactive,
					},
					[OverlayModes.Crop.ID] = new[] {
						b.NeedPlant, b.NeedSeed, b.NoAvailableSeed,
						b.NeedEgg, b.NoAvailableEgg, b.NoFishableWaterBelow,
						b.TrapNeedsArming, b.NoLureElementSelected,
						b.AwaitingSeedDelivery, b.AwaitingBaitDelivery,
						b.AwaitingEggDelivery,
						b.TrapArmed, b.TrapHasCritter,
					},
					[OverlayModes.Oxygen.ID] = new[] {
						b.PressureOk, b.UnderPressure,
					},
				},
				// An unarmed trap catches nothing: said in the default view too.
				sharedWithDefaultView: new[] { b.OutputPipeFull, b.OutputPipeFull_Lavatory, b.TrapNeedsArming },
				alwaysSpokenNeutrals: new[] {
					b.UnderConstruction, b.UnderConstructionNoWorker,
					b.PendingSwitchToggle, b.PendingUpgrade,
					b.BuildingDisabled, b.Expired,
					b.WaitingForRepairMaterials, b.MissingRequirements,
				});
		}

		/// <summary>Set the lists. The game's are set by the first question
		/// asked; the offline tests set their own.</summary>
		internal static void Configure(Dictionary<HashedString, StatusItem[]> perOverlay,
				StatusItem[] sharedWithDefaultView, StatusItem[] alwaysSpokenNeutrals) {
			_lists = new Lists {
				SharedWithDefault = Ids(sharedWithDefaultView, "shared with the default view"),
				AlwaysNeutrals = Ids(alwaysSpokenNeutrals, "always spoken"),
			};
			foreach (var pair in perOverlay) {
				var ids = Ids(pair.Value, "overlay " + pair.Key);
				_lists.ByOverlay[pair.Key] = ids;
				_lists.AnyOverlay.UnionWith(ids);
			}
		}

		private static HashSet<string> Ids(StatusItem[] items, string list) {
			var ids = new HashSet<string>();
			for (int i = 0; i < items.Length; i++) {
				if (items[i] == null) {
					// The game no longer creates this status item: its warning
					// would never be sorted into the right view.
					Log.Error($"StatusFilter: entry {i} of the list '{list}' is null in the game's database");
					continue;
				}
				ids.Add(items[i].Id);
			}
			return ids;
		}

		/// <summary>Forget the lists (module unload, and between tests).</summary>
		internal static void Reset() => _lists = null;

		/// <summary>
		/// Returns true if the active overlay is a focused utility view
		/// that should skip non-essential building layers like backwalls.
		/// </summary>
		public static bool IsOverlayFocused(HashedString activeOverlay) {
			EnsureInitialized();
			return _lists.ByOverlay.ContainsKey(activeOverlay);
		}

		/// <summary>
		/// Returns true if this status item should be spoken given the active overlay.
		/// </summary>
		public static bool ShouldSpeak(StatusItem item, HashedString activeOverlay,
				bool isPlant) {
			EnsureInitialized();
			string id = item.Id;
			var severity = item.notificationType;

			// Overlays with their own list: only speak that overlay's items
			// (plus plant neutrals in the farming overlay)
			if (_lists.ByOverlay.TryGetValue(activeOverlay, out var activeSet))
				return activeSet.Contains(id)
					|| (severity == NotificationType.Neutral && isPlant && activeOverlay == OverlayModes.Crop.ID);

			// Default view: hand-picked neutrals always speak
			if (severity == NotificationType.Neutral && _lists.AlwaysNeutrals.Contains(id))
				return true;

			// Other neutrals suppressed
			if (!IsWarning(item))
				return false;

			// Bad/BadMinor not claimed by any overlay
			return !_lists.AnyOverlay.Contains(id) || _lists.SharedWithDefault.Contains(id);
		}

		/// <summary>
		/// True for the severities the default view speaks.
		/// </summary>
		public static bool IsWarning(StatusItem item) {
			return item.notificationType == NotificationType.Bad
				|| item.notificationType == NotificationType.BadMinor;
		}
	}
}
