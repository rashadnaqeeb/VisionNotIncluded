using System;
using System.Collections.Generic;
using System.Linq;
using OniAccess.GameHelpers;
using Xunit;

namespace OniAccess.Tests.GameHelpers {
	/// <summary>The one table of utility networks, and the layer tables the
	/// order detection builds from it.</summary>
	public class UtilityNetworksTests {
		[Fact]
		public void NoLayerBelongsToTwoNetworks() {
			var owner = new Dictionary<ObjectLayer, string>();
			foreach (var network in UtilityNetworks.All) {
				foreach (var layer in new[] { network.LineLayer, network.ConnectionLayer, network.ReplacementLayer }) {
					Assert.False(owner.ContainsKey(layer), layer + " is a layer of " + network + " and of " + (owner.ContainsKey(layer) ? owner[layer] : null));
					owner[layer] = network.Key;
				}
			}
		}

		[Fact]
		public void EachNetworkListsItsLineLayerThenItsConnectionLayer() {
			foreach (var network in UtilityNetworks.All)
				Assert.Equal(new[] { (int)network.LineLayer, (int)network.ConnectionLayer }, network.Layers.ToArray());
		}

		[Fact]
		public void EveryNetworkIsListedOnceAndKeysDiffer() {
			Assert.Equal(6, UtilityNetworks.All.Distinct().Count());
			Assert.Equal(UtilityNetworks.All.Count, UtilityNetworks.All.Select(n => n.Key).Distinct().Count());
			Assert.Equal(UtilityNetworks.All.Where(n => n != UtilityNetworks.TravelTube).ToArray(), UtilityNetworks.WithOverlay.ToArray());
			Assert.Equal(UtilityNetworks.All.Where(n => n.HasFlow).ToArray(), UtilityNetworks.Conduits.ToArray());
		}

		[Fact]
		public void ForOverlayFindsEachNetworkThatHasOne() {
			foreach (var network in UtilityNetworks.WithOverlay)
				Assert.Same(network, UtilityNetworks.ForOverlay(network.Overlay));
			Assert.Null(UtilityNetworks.ForOverlay(OverlayModes.Decor.ID));
		}

		[Fact]
		public void TheDefaultViewIsNotTheTubeNetwork() {
			// Tubes have no overlay, and the game's id for "no overlay" is the
			// same invalid id the tube row carries.
			Assert.True(UtilityNetworks.TravelTube.Overlay == OverlayModes.None.ID);
			Assert.Null(UtilityNetworks.ForOverlay(OverlayModes.None.ID));
		}

		[Fact]
		public void ForConduitTypeFindsEachConduitNetwork() {
			foreach (var network in UtilityNetworks.Conduits)
				Assert.Same(network, UtilityNetworks.ForConduitType(network.ConduitType));
			Assert.Equal(3, UtilityNetworks.Conduits.Select(n => n.ConduitType).Distinct().Count());
			Assert.Null(UtilityNetworks.ForConduitType(ConduitType.None));
			foreach (var network in UtilityNetworks.All.Except(UtilityNetworks.Conduits))
				Assert.Equal(ConduitType.None, network.ConduitType);
		}

		[Fact]
		public void AConduitNetworksConnectionLayerIsTheGamesPortLayer() {
			foreach (var network in UtilityNetworks.Conduits)
				Assert.Equal(Grid.GetObjectLayerForConduitType(network.ConduitType), network.ConnectionLayer);
		}

		[Fact]
		public void ForLayerFindsEachNetworkByItsLineAndConnectionLayer() {
			foreach (var network in UtilityNetworks.All) {
				Assert.Same(network, UtilityNetworks.ForLayer((int)network.LineLayer));
				Assert.Same(network, UtilityNetworks.ForLayer((int)network.ConnectionLayer));
				Assert.Null(UtilityNetworks.ForLayer((int)network.ReplacementLayer));
			}
			Assert.Null(UtilityNetworks.ForLayer((int)ObjectLayer.Building));
		}

		[Fact]
		public void ForReplacementLayerFindsEachNetwork() {
			foreach (var network in UtilityNetworks.All) {
				Assert.Same(network, UtilityNetworks.ForReplacementLayer((int)network.ReplacementLayer));
				Assert.Null(UtilityNetworks.ForReplacementLayer((int)network.LineLayer));
				Assert.Null(UtilityNetworks.ForReplacementLayer((int)network.ConnectionLayer));
			}
			Assert.Null(UtilityNetworks.ForReplacementLayer((int)ObjectLayer.ReplacementTile));
		}

		[Fact]
		public void BuildOrdersAreLookedForOnEveryNetworksLayers() {
			// Tubes included: a planned tube is a build order like any other.
			foreach (var network in UtilityNetworks.All) {
				Assert.Contains((int)network.LineLayer, Orders.BuildingLayers);
				Assert.Contains((int)network.ConnectionLayer, Orders.BuildingLayers);
			}
			foreach (var layer in new[] { ObjectLayer.Building, ObjectLayer.AttachableBuilding, ObjectLayer.FoundationTile, ObjectLayer.Backwall, ObjectLayer.Gantry })
				Assert.Contains((int)layer, Orders.BuildingLayers);
			Assert.Equal(Orders.BuildingLayers.Count, Orders.BuildingLayers.Distinct().Count());
		}

		[Fact]
		public void ReplaceOrdersAreLookedForOnEveryReplacementLayerTheGameHas() {
			foreach (var network in UtilityNetworks.All)
				Assert.Contains((int)network.ReplacementLayer, Orders.ReplacementLayers);

			// By the game's own list, so a replacement layer a game update adds
			// is missed here and not by the player.
			var games = Enum.GetNames(typeof(ObjectLayer)).Where(name => name.StartsWith("Replacement"))
				.Select(name => (int)Enum.Parse(typeof(ObjectLayer), name)).OrderBy(layer => layer).ToArray();
			Assert.Equal(games, Orders.ReplacementLayers.OrderBy(layer => layer).ToArray());
		}

		[Fact]
		public void AReplacementIsNeverLookedForAmongTheBuildings() {
			foreach (int layer in Orders.ReplacementLayers)
				Assert.DoesNotContain(layer, Orders.BuildingLayers);
		}

		[Fact]
		public void EveryOrderKindIndexesItsOwnType() {
			var kinds = (OrderKind[])Enum.GetValues(typeof(OrderKind));
			Assert.Equal(kinds.Length, Orders.All.Count);
			foreach (var kind in kinds) {
				Assert.Equal(kind, Orders.All[(int)kind].Kind);
				Assert.Same(Orders.All[(int)kind], Orders.Of(kind));
			}
		}

		[Fact]
		public void EveryOrderHasAWord() {
			foreach (var order in Orders.All)
				Assert.False(string.IsNullOrEmpty(order.Label), order.Kind + " has no word");
		}
	}
}
