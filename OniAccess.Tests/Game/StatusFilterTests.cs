using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using OniAccess.GameHelpers;
using Xunit;

namespace OniAccess.Tests.GameHelpers {
	/// <summary>Which of a building's status items are spoken under which
	/// overlay. The lists are the tests' own, set through the filter's typed
	/// entry point: the game's database does not exist offline.</summary>
	public class StatusFilterTests: IDisposable {
		private static readonly HashedString PowerOverlay = OverlayModes.Power.ID;
		private static readonly HashedString GasOverlay = OverlayModes.GasConduits.ID;
		private static readonly HashedString CropOverlay = OverlayModes.Crop.ID;
		private static readonly HashedString DefaultView = OverlayModes.None.ID;

		private readonly SettingsLogCapture _log = new SettingsLogCapture();

		public StatusFilterTests() {
			StatusFilter.Configure(
				new Dictionary<HashedString, StatusItem[]> {
					[PowerOverlay] = new[] { Item("NeedPower", NotificationType.Bad), Item("NotEnoughPower", NotificationType.Bad) },
					[GasOverlay] = new[] { Item("NeedGasIn", NotificationType.Bad), Item("NeedGasOut", NotificationType.BadMinor) },
					[CropOverlay] = new[] { Item("NeedPlant", NotificationType.Bad), Item("NeedSeed", NotificationType.Bad) },
				},
				sharedWithDefaultView: new[] { Item("NeedGasOut", NotificationType.BadMinor) },
				alwaysSpokenNeutrals: new[] { Item("UnderConstruction", NotificationType.Neutral), Item("BuildingDisabled", NotificationType.Neutral) });
		}

		public void Dispose() {
			StatusFilter.Reset();
			_log.Dispose();
		}

		// A status item with only what the filter reads. The game's constructor
		// needs its sprite and string tables.
		private static StatusItem Item(string id, NotificationType severity) {
			var item = (StatusItem)FormatterServices.GetUninitializedObject(typeof(StatusItem));
			item.Id = id;
			item.notificationType = severity;
			return item;
		}

		[Fact]
		public void AnOverlaysOwnItemSpeaksInThatOverlay() {
			Assert.True(StatusFilter.ShouldSpeak(Item("NeedPower", NotificationType.Bad), PowerOverlay, isPlant: false));
		}

		[Fact]
		public void AnotherOverlaysItemIsSilent() {
			Assert.False(StatusFilter.ShouldSpeak(Item("NeedPower", NotificationType.Bad), GasOverlay, isPlant: false));
		}

		[Fact]
		public void APlantsNeutralItemSpeaksInTheFarmingOverlay() {
			Assert.True(StatusFilter.ShouldSpeak(Item("SomePlantStatus", NotificationType.Neutral), CropOverlay, isPlant: true));
		}

		[Fact]
		public void ABuildingsNeutralItemIsSilentInTheFarmingOverlay() {
			Assert.False(StatusFilter.ShouldSpeak(Item("SomeBuildingStatus", NotificationType.Neutral), CropOverlay, isPlant: false));
		}

		[Fact]
		public void APlantsNeutralItemIsSilentInAnyOtherOverlay() {
			Assert.False(StatusFilter.ShouldSpeak(Item("SomePlantStatus", NotificationType.Neutral), PowerOverlay, isPlant: true));
		}

		[Fact]
		public void AnAlwaysSpokenNeutralSpeaksInTheDefaultView() {
			Assert.True(StatusFilter.ShouldSpeak(Item("UnderConstruction", NotificationType.Neutral), DefaultView, isPlant: false));
		}

		[Fact]
		public void AnyOtherNeutralIsSilentInTheDefaultView() {
			Assert.False(StatusFilter.ShouldSpeak(Item("SomeRandomNeutral", NotificationType.Neutral), DefaultView, isPlant: false));
		}

		[Fact]
		public void AWarningNoOverlayOwnsSpeaksInTheDefaultView() {
			Assert.True(StatusFilter.ShouldSpeak(Item("EntombedItem", NotificationType.Bad), DefaultView, isPlant: false));
		}

		[Fact]
		public void AWarningAnOverlayOwnsIsSilentInTheDefaultView() {
			Assert.False(StatusFilter.ShouldSpeak(Item("NeedPower", NotificationType.Bad), DefaultView, isPlant: false));
		}

		[Fact]
		public void AWarningSharedWithTheDefaultViewSpeaksInBoth() {
			var item = Item("NeedGasOut", NotificationType.BadMinor);
			Assert.True(StatusFilter.ShouldSpeak(item, DefaultView, isPlant: false));
			Assert.True(StatusFilter.ShouldSpeak(item, GasOverlay, isPlant: false));
		}

		[Fact]
		public void AnOverlayWithoutAListReadsAsTheDefaultView() {
			var decor = OverlayModes.Decor.ID;
			Assert.False(StatusFilter.IsOverlayFocused(decor));
			Assert.True(StatusFilter.IsOverlayFocused(PowerOverlay));
			Assert.True(StatusFilter.ShouldSpeak(Item("EntombedItem", NotificationType.Bad), decor, isPlant: false));
			Assert.False(StatusFilter.ShouldSpeak(Item("NeedPower", NotificationType.Bad), decor, isPlant: false));
		}

		[Fact]
		public void AStatusItemTheGameNoLongerHasIsAnErrorAndTheRestStillSort() {
			StatusFilter.Configure(
				new Dictionary<HashedString, StatusItem[]> {
					[PowerOverlay] = new[] { null, Item("NeedPower", NotificationType.Bad) },
				},
				sharedWithDefaultView: new StatusItem[0],
				alwaysSpokenNeutrals: new StatusItem[0]);

			Assert.Contains("entry 0", Assert.Single(_log.Errors));
			Assert.True(StatusFilter.ShouldSpeak(Item("NeedPower", NotificationType.Bad), PowerOverlay, isPlant: false));
			Assert.False(StatusFilter.ShouldSpeak(Item("NeedPower", NotificationType.Bad), DefaultView, isPlant: false));
		}
	}
}
