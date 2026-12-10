using System.Collections.Generic;
using OniAccess.Map.Cursor;
using OniAccess.Screens;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using UnityEngine;
using Screen = OniAccess.Screens.Screen;

namespace OniAccess.Map.Building {
	/// <summary>
	/// The building's information while placing it (I), over the game's own
	/// build panel (<c>ProductInfoScreen</c>). Three parts:
	/// - What the building is: its description, attributes, requirements and
	///   effects, what the chosen material changes, and the room categories
	///   it counts for.
	/// - The game's material picker, one slot or one group per slot: Enter on
	///   a material clicks the game's toggle.
	/// - The game's blueprint picker, while the game shows it.
	/// Choosing a material or a blueprint makes the game start its build tool
	/// again; the placement mode says what that changed.
	/// </summary>
	internal sealed class BuildInfoScreen: Screen {
		// Room categories the game marks a building with that are not what a
		// player would call the building's category.
		private static readonly HashSet<Tag> HiddenRoomTags = new HashSet<Tag> {
			RoomConstraints.ConstraintTags.Refrigerator,
			RoomConstraints.ConstraintTags.FarmStationType,
			RoomConstraints.ConstraintTags.LuxuryBedType,
			RoomConstraints.ConstraintTags.MassageTable,
			RoomConstraints.ConstraintTags.MessTable,
			RoomConstraints.ConstraintTags.NatureReserve,
			RoomConstraints.ConstraintTags.Park,
			RoomConstraints.ConstraintTags.SpiceStation,
			RoomConstraints.ConstraintTags.DeStressingBuilding,
			RoomConstraints.ConstraintTags.MachineShopType,
		};

		public override string Key => "BuildInfo";
		public override string ScreenName => STRINGS.ONIACCESS.BUILD_MENU.INFO_PANEL;

		public override bool IsActive() => Placement.Current;

		public override void OnPush() => MapInput.PlaySound("HUD_Click_Open");

		public override void OnPop() => MapInput.PlaySound("HUD_Click_Close");

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, () => ParentScreen?.RemoveChild(this));
		}

		public override void Build(GraphBuilder b) {
			var def = Placement.Def;
			if (def == null) return;
			var product = PlanScreen.Instance.ProductInfoScreen;

			b.BeginStop("info");
			b.Line("description", () => Description(def));
			b.Line("attributes", () => Attributes(def));
			b.Line("requirements", () => Descriptors(def, requirements: true));
			b.Line("effects", () => Descriptors(def, requirements: false));
			b.Line("materialEffects", () => MaterialEffects(def, product.materialSelectionPanel));
			b.Line("rooms", () => RoomCategories(def));

			b.BeginStop("materials");
			b.MaterialPanel(product.materialSelectionPanel);

			b.BeginStop("facades");
			b.FacadePanel(product.FacadeSelectionPanel);
		}

		private static string Description(BuildingDef def) {
			string effect = string.IsNullOrEmpty(def.Effect) ? null : STRINGS.UI.StripLinkFormatting(def.Effect);
			string desc = string.IsNullOrEmpty(def.Desc) ? null : STRINGS.UI.StripLinkFormatting(def.Desc);
			string text = effect != null && desc != null ? effect + " " + desc : effect ?? desc;
			return text == null ? null : string.Format(STRINGS.ONIACCESS.BUILD_MENU.DESCRIPTION_FMT, text);
		}

		// The building's own attributes and their values before any material.
		private static Dictionary<Klei.AI.Attribute, float> BaseAttributes(BuildingDef def) {
			var values = new Dictionary<Klei.AI.Attribute, float>();
			foreach (var attribute in def.attributes)
				if (!values.ContainsKey(attribute)) values[attribute] = 0f;
			foreach (var modifier in def.attributeModifiers) {
				var attribute = Db.Get().BuildingAttributes.Get(modifier.AttributeId);
				values.TryGetValue(attribute, out float value);
				values[attribute] = value + modifier.Value;
			}
			return values;
		}

		private static string Attributes(BuildingDef def) {
			var values = BaseAttributes(def);
			if (values.Count == 0) return null;
			var parts = new List<string>();
			foreach (var pair in values)
				parts.Add(string.Format(STRINGS.ONIACCESS.BUILD_MENU.ATTR_VALUE, pair.Key.Name, pair.Value));
			return string.Format(STRINGS.ONIACCESS.BUILD_MENU.ATTRIBUTES_FMT, string.Join(", ", parts));
		}

		// The game's requirement or effect descriptors of the finished building.
		private static string Descriptors(BuildingDef def, bool requirements) {
			var all = new List<Descriptor>();
			GameUtil.CollectAllDescriptors(def.BuildingComplete, all);
			var chosen = new List<Descriptor>();
			if (requirements) GameUtil.CollectRequirementDescriptors(all, chosen);
			else GameUtil.CollectEffectDescriptors(all, chosen);
			var texts = new List<string>();
			foreach (var descriptor in chosen) {
				string text = STRINGS.UI.StripLinkFormatting(descriptor.text).Trim();
				if (!string.IsNullOrEmpty(text)) texts.Add(text);
			}
			if (texts.Count == 0) return null;
			return string.Format(STRINGS.ONIACCESS.BUILD_MENU.DESCRIPTOR_FMT,
				(string)(requirements ? STRINGS.ONIACCESS.BUILD_MENU.REQUIREMENTS : STRINGS.ONIACCESS.BUILD_MENU.EFFECTS),
				string.Join(", ", texts));
		}

		/// <summary>
		/// What the first slot's chosen material does to the building: the
		/// material's modifier times the building's own value where the building
		/// has that attribute, else the modifier itself.
		/// </summary>
		private static string MaterialEffects(BuildingDef def, MaterialSelectionPanel panel) {
			var chosen = panel.CurrentSelectedElement;
			if (!chosen.IsValid) return null;
			var modifiers = new Dictionary<Klei.AI.Attribute, float>();
			var element = ElementLoader.GetElement(chosen);
			if (element != null) {
				foreach (var modifier in element.attributeModifiers)
					Add(modifiers, modifier.AttributeId, modifier.Value);
			} else {
				var prefabModifiers = Assets.GetPrefab(chosen).GetComponent<Klei.AI.PrefabAttributeModifiers>();
				if (prefabModifiers != null)
					foreach (var descriptor in prefabModifiers.descriptors)
						Add(modifiers, descriptor.AttributeId, descriptor.Value);
			}
			if (modifiers.Count == 0) return null;

			var baseValues = BaseAttributes(def);
			var parts = new List<string>();
			foreach (var pair in modifiers) {
				float value = baseValues.TryGetValue(pair.Key, out float baseValue) ? Mathf.Abs(baseValue * pair.Value) : pair.Value;
				parts.Add(string.Format(STRINGS.ONIACCESS.BUILD_MENU.ATTR_MODIFIER, pair.Key.Name, value >= 0 ? "+" : "", value));
			}
			return string.Format(STRINGS.ONIACCESS.BUILD_MENU.MATERIAL_EFFECTS_FMT, string.Join(", ", parts));
		}

		private static void Add(Dictionary<Klei.AI.Attribute, float> into, string attributeId, float value) {
			var attribute = Db.Get().BuildingAttributes.Get(attributeId);
			into.TryGetValue(attribute, out float sum);
			into[attribute] = sum + value;
		}

		private static string RoomCategories(BuildingDef def) {
			var labels = new List<string>();
			foreach (var tag in def.BuildingComplete.GetComponent<KPrefabID>().Tags) {
				if (!RoomConstraints.ConstraintTags.AllTags.Contains(tag) || HiddenRoomTags.Contains(tag)) continue;
				string label = RoomConstraints.ConstraintTags.GetRoomConstraintLabelText(tag);
				if (!string.IsNullOrEmpty(label)) labels.Add(label);
			}
			return labels.Count == 0 ? null : string.Format(STRINGS.ONIACCESS.BUILD_MENU.CATEGORY_FMT, string.Join(", ", labels));
		}
	}
}
