using System;
using System.Collections.Generic;
using System.Text;
using OniAccess.UI.Controls;

namespace OniAccess.Screens.Knowledge {
	/// <summary>
	/// What each of the codex's widgets says, read from the widget's own data
	/// (the <c>ICodexWidget</c> objects of an article), not from the laid-out
	/// labels. Text keeps the game's markup: the speech layer strips it, and the
	/// links are read from it.
	/// </summary>
	internal static class CodexWidgetText {
		// "name, amount; name, amount": the items of a recipe or a conversion.
		private static string ItemList(int count, Func<int, Tag> getTag, Func<int, string> getFormatted,
				Func<int, bool> skip = null) {
			var sb = new StringBuilder();
			for (int i = 0; i < count; i++) {
				if (skip != null && skip(i)) continue;
				if (sb.Length > 0) sb.Append("; ");
				sb.Append(getTag(i).ProperName());
				sb.Append(", ");
				sb.Append(getFormatted(i));
			}
			return sb.ToString();
		}

		/// <summary>
		/// A widget's text as lines. The game packs several properties into one
		/// text with new lines (an element's or a critter's description); each is
		/// its own line here, with deeper bullets merged onto their parent line.
		/// Lines that are only markup are dropped. Null when the widget says nothing.
		/// </summary>
		internal static List<string> Lines(ICodexWidget widget, string entryId) {
			string raw = Text(widget, entryId);
			if (string.IsNullOrEmpty(raw)) return null;
			var result = new List<string>();
			foreach (string part in MergeSubBullets(raw.Split('\n')))
				if (!string.IsNullOrEmpty(Speech.TextFilter.FilterForSpeech(part))) result.Add(part);
			return result.Count > 0 ? result : null;
		}

		/// <summary>
		/// Merge sub-bullets (an indent of eight spaces or more) onto the line
		/// before them, separated by commas: "Atmosphere:", "        • Carbon
		/// Dioxide" and "        • Oxygen" become "Atmosphere: Carbon Dioxide,
		/// Oxygen". Top-level bullets have an indent of four.
		/// </summary>
		internal static List<string> MergeSubBullets(string[] parts) {
			var result = new List<string>();
			bool lastWasParent = false;
			foreach (string part in parts) {
				if (part.StartsWith("        ") && result.Count > 0) {
					string stripped = part.TrimStart();
					if (stripped.StartsWith("•")) stripped = stripped.Substring(1);
					stripped = stripped.TrimStart();
					if (string.IsNullOrEmpty(stripped)) continue;
					if (lastWasParent) {
						// The first sub-item: the parent ends with a colon.
						result[result.Count - 1] = result[result.Count - 1].TrimEnd() + " " + stripped;
						lastWasParent = false;
					} else {
						result[result.Count - 1] += ", " + stripped;
					}
				} else {
					result.Add(part);
					lastWasParent = true;
				}
			}
			return result;
		}

		/// <summary>What a widget says, with the game's markup; null for a widget that
		/// shows only pictures or space.</summary>
		internal static string Text(ICodexWidget widget, string entryId) {
			switch (widget) {
				case CodexText ct: return ct.text;
				case CodexTextWithTooltip ctwt: return ctwt.text;
				case CodexLabelWithIcon cli: return cli.label?.text; // and CodexLabelWithLargeIcon
				case CodexIndentedLabelWithIcon cili: return cili.label?.text;
				case CodexRecipePanel crp: return RecipeText(crp, entryId);
				case CodexConversionPanel ccp: return ConversionText(ccp, entryId);
				case CodexTemperatureTransitionPanel cttp: return TemperatureTransitionText(cttp);
				case CodexConfigurableConsumerRecipePanel ccrp: return ConsumerRecipeText(ccrp);
				case CodexElementCategoryList _: return null; // its own lines, see the article
				case CodexCollapsibleHeader cch: return cch.label;
				case CodexVideo cv: return VideoText(cv);
				case CodexContentLockedIndicator _: return STRINGS.ONIACCESS.CODEX.LOCKED_CONTENT;
				// Pictures and space: CodexImage, CodexDividerLine, CodexSpacer,
				// CodexLargeSpacer, CodexCritterLifecycleWidget.
				default: return null;
			}
		}

		/// <summary>The tooltip the game shows on a text widget, or null.</summary>
		internal static string Tooltip(ICodexWidget widget) => (widget as CodexTextWithTooltip)?.tooltip;

		/// <summary>Whether the widget is a heading: a title, a subtitle or a collapsible header.</summary>
		internal static bool IsHeading(ICodexWidget widget) {
			if (widget is CodexText ct)
				return ct.style == CodexTextStyle.Title || ct.style == CodexTextStyle.Subtitle;
			return widget is CodexCollapsibleHeader;
		}

		/// <summary>Whether a widget is a panel that carries links of its own.</summary>
		internal static bool HasPanelLinks(ICodexWidget widget) =>
			widget is CodexLabelWithLargeIcon || widget is CodexRecipePanel || widget is CodexConversionPanel;

		/// <summary>
		/// The links a panel widget carries besides any in its text: a large
		/// icon's page, a recipe's and a conversion's materials and building.
		/// The ids are the ones the panel's own buttons follow.
		/// </summary>
		internal static List<TextLink> PanelLinks(ICodexWidget widget) {
			var links = new List<TextLink>();
			switch (widget) {
				case CodexLabelWithLargeIcon clli when !string.IsNullOrEmpty(clli.linkID):
					links.Add(new TextLink(clli.linkID, clli.label?.text ?? clli.linkID));
					break;
				case CodexRecipePanel crp:
					AddRecipeLinks(links, crp);
					break;
				case CodexConversionPanel ccp:
					AddConversionLinks(links, ccp);
					break;
			}
			return links;
		}

		// ---- video ----

		private static string VideoText(CodexVideo video) {
			var sb = new StringBuilder();
			sb.Append((string)STRINGS.ONIACCESS.HANDLERS.VIDEO);
			if (video.overlayTexts != null && video.overlayTexts.Count > 0) {
				sb.Append(". ");
				sb.Append(string.Join(". ", video.overlayTexts));
			}
			return sb.ToString();
		}

		// ---- recipe panel ----

		private static string RecipeText(CodexRecipePanel panel, string entryId) {
			if (panel.complexRecipe != null)
				return ComplexRecipeText(panel.complexRecipe, panel.useFabricatorForTitle, entryId);
			if (panel.recipe != null)
				return SimpleRecipeText(panel.recipe);
			return null;
		}

		private static string ComplexRecipeText(ComplexRecipe recipe, bool useFabTitle, string entryId) {
			var sb = new StringBuilder();
			var fab = recipe.fabricators.Count > 0 ? Assets.GetPrefab(recipe.fabricators[0].Name.ToTag()) : null;

			if (useFabTitle && recipe.fabricators.Count > 0) {
				if (fab != null) sb.Append(fab.GetProperName());
			} else if (recipe.results.Length > 0) {
				sb.Append(recipe.results[0].material.ProperName());
			}

			sb.Append(". ");
			sb.Append(string.Format(STRINGS.ONIACCESS.CODEX.REQUIRES_FMT, ItemList(recipe.ingredients.Length,
				i => recipe.ingredients[i].material,
				i => GameUtil.GetFormattedByTag(recipe.ingredients[i].material, recipe.ingredients[i].amount))));

			sb.Append(". ");
			sb.Append(string.Format(STRINGS.ONIACCESS.CODEX.PRODUCES_FMT, ItemList(recipe.results.Length,
				i => recipe.results[i].material,
				i => GameUtil.GetFormattedByTag(recipe.results[i].material, recipe.results[i].amount))));

			if (fab != null) {
				bool sameArticle = entryId != null && recipe.fabricators[0].Name.ToUpper() == entryId;
				string time = GameUtil.GetFormattedTime(recipe.time);
				sb.Append(". ");
				sb.Append(!sameArticle && !useFabTitle
					? string.Format(STRINGS.ONIACCESS.CODEX.MADE_IN_TIME_FMT, fab.GetProperName(), time)
					: string.Format(STRINGS.ONIACCESS.CODEX.TIME_FMT, time));
			}
			return sb.ToString();
		}

		private static string SimpleRecipeText(Recipe recipe) {
			var sb = new StringBuilder();
			sb.Append(recipe.Result.ProperName());
			sb.Append(". ");
			sb.Append(ItemList(recipe.Ingredients.Count,
				i => recipe.Ingredients[i].tag,
				i => GameUtil.GetFormattedByTag(recipe.Ingredients[i].tag, recipe.Ingredients[i].amount)));
			return sb.ToString();
		}

		// The recipe panel's buttons follow UI.ExtractLinkID of the prefab's name.
		private static void AddRecipeLinks(List<TextLink> links, CodexRecipePanel panel) {
			var complex = panel.complexRecipe;
			if (complex != null) {
				foreach (var ing in complex.ingredients) AddPrefabLink(links, ing.material);
				foreach (var res in complex.results) AddPrefabLink(links, res.material);
				if (complex.fabricators.Count > 0) AddPrefabLink(links, complex.fabricators[0].Name.ToTag());
			} else if (panel.recipe != null) {
				foreach (var ing in panel.recipe.Ingredients) AddPrefabLink(links, ing.tag);
				AddPrefabLink(links, panel.recipe.Result);
			}
		}

		private static void AddPrefabLink(List<TextLink> links, Tag tag) {
			var prefab = Assets.TryGetPrefab(tag);
			AddNameLink(links, prefab != null ? prefab.GetProperName() : tag.ProperName());
		}

		// ---- conversion panel ----

		private static string ConversionText(CodexConversionPanel panel, string entryId) {
			var ins = panel.ins;
			var outs = panel.outs;
			var converter = panel.Converter;
			string converterName = converter != null ? converter.GetProperName() : null;

			var sb = new StringBuilder();
			string title = panel.title;
			if (!string.IsNullOrEmpty(title)) {
				string firstInput = ins != null && ins.Length > 0 && ins[0].tag != Tag.Invalid ? ins[0].tag.ProperName() : null;
				if (title != firstInput && title != converterName) sb.Append(title);
			}

			if (ins != null && ins.Length > 0) {
				if (sb.Length > 0) sb.Append(". ");
				sb.Append(ItemList(ins.Length, i => ins[i].tag, i => UsageAmount(ins[i]), skip: i => ins[i].tag == Tag.Invalid));
			}

			if (outs != null && outs.Length > 0) {
				if (sb.Length > 0) sb.Append(". ");
				sb.Append(string.Format(STRINGS.ONIACCESS.CODEX.PRODUCES_FMT,
					ItemList(outs.Length, i => outs[i].tag, i => UsageAmount(outs[i]), skip: i => outs[i].tag == Tag.Invalid)));
			}

			if (converterName != null && !IsConverterOfArticle(converter, entryId)) {
				sb.Append(". ");
				sb.Append(converterName);
			}
			return sb.ToString();
		}

		private static string UsageAmount(ElementUsage usage) {
			if (usage.customFormating != null) return usage.customFormating(usage.tag, usage.amount, usage.continuous);
			var slice = usage.continuous ? GameUtil.TimeSlice.PerCycle : GameUtil.TimeSlice.None;
			return GameUtil.GetFormattedByTag(usage.tag, usage.amount, slice);
		}

		/// <summary>
		/// Whether a conversion's building is the article being read: the article
		/// of the building itself, or the parent article of a sub-entry for it (a
		/// critter morph).
		/// </summary>
		private static bool IsConverterOfArticle(UnityEngine.GameObject converter, string entryId) {
			if (entryId == null) return false;
			var kpid = converter.GetComponent<KPrefabID>();
			if (kpid == null) return false;
			string prefabId = kpid.PrefabTag.Name;
			if (prefabId.ToUpper() == entryId) return true;
			if (CodexCache.subEntries.TryGetValue(prefabId, out var sub))
				return sub.parentEntryID.ToUpper() == entryId;
			return false;
		}

		// The conversion panel's buttons follow UI.ExtractLinkID of the tag's and the building's names.
		private static void AddConversionLinks(List<TextLink> links, CodexConversionPanel panel) {
			if (panel.ins != null)
				foreach (var usage in panel.ins)
					if (usage.tag != Tag.Invalid) AddNameLink(links, usage.tag.ProperName());
			if (panel.outs != null)
				foreach (var usage in panel.outs)
					if (usage.tag != Tag.Invalid) AddNameLink(links, usage.tag.ProperName());
			if (panel.Converter != null) AddNameLink(links, panel.Converter.GetProperName());
		}

		private static void AddNameLink(List<TextLink> links, string name) =>
			links.Add(new TextLink(STRINGS.UI.ExtractLinkID(name), STRINGS.UI.StripLinkFormatting(name)));

		// ---- temperature transition panel ----

		private static string TemperatureTransitionText(CodexTemperatureTransitionPanel panel) {
			var source = panel.sourceElement;
			if (source == null) return null;
			var type = panel.transitionType;

			var sb = new StringBuilder();
			sb.Append(source.name);
			switch (type) {
				case CodexTemperatureTransitionPanel.TransitionType.HEAT:
					sb.Append(", ");
					sb.Append(GameUtil.GetFormattedTemperature(source.highTemp));
					AppendTransitionResult(sb, source.highTempTransition, source.highTempTransitionOreID);
					break;
				case CodexTemperatureTransitionPanel.TransitionType.COOL:
					sb.Append(", ");
					sb.Append(GameUtil.GetFormattedTemperature(source.lowTemp));
					AppendTransitionResult(sb, source.lowTempTransition, source.lowTempTransitionOreID);
					break;
				case CodexTemperatureTransitionPanel.TransitionType.SUBLIMATE:
				case CodexTemperatureTransitionPanel.TransitionType.OFFGASS: {
						sb.Append(", ");
						sb.Append(type == CodexTemperatureTransitionPanel.TransitionType.SUBLIMATE
							? (string)STRINGS.CODEX.FORMAT_STRINGS.SUBLIMATION_NAME
							: (string)STRINGS.CODEX.FORMAT_STRINGS.OFFGASS_NAME);
						var result = ElementLoader.FindElementByHash(source.sublimateId);
						if (result != null) {
							sb.Append(". ");
							sb.Append(string.Format(STRINGS.ONIACCESS.CODEX.PRODUCES_FMT, result.name));
						}
						break;
					}
			}
			return sb.ToString();
		}

		private static void AppendTransitionResult(StringBuilder sb, Element primary, SimHashes secondaryHash) {
			if (primary == null) return;
			var secondary = ElementLoader.FindElementByHash(secondaryHash);
			sb.Append(". ");
			sb.Append(string.Format(STRINGS.ONIACCESS.CODEX.PRODUCES_FMT,
				secondary != null ? primary.name + ", " + secondary.name : primary.name));
		}

		// ---- configurable consumer recipe panel ----

		private static string ConsumerRecipeText(CodexConfigurableConsumerRecipePanel panel) {
			var data = panel.data;
			if (data == null) return null;

			var sb = new StringBuilder();
			sb.Append(data.GetName());
			string desc = data.GetDescription();
			if (!string.IsNullOrEmpty(desc)) {
				sb.Append(". ");
				sb.Append(desc);
			}
			var ingredients = data.GetIngredients();
			if (ingredients != null && ingredients.Length > 0) {
				sb.Append(". ");
				sb.Append(ItemList(ingredients.Length,
					i => ingredients[i].GetIDSets()[0],
					i => GameUtil.GetFormattedByTag(ingredients[i].GetIDSets()[0], ingredients[i].GetAmount()),
					skip: i => ingredients[i].GetIDSets().Length == 0));
			}
			return sb.ToString();
		}
	}
}
