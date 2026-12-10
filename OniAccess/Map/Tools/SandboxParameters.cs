using System.Collections.Generic;
using OniAccess.Map.Cursor;
using OniAccess.Screens;
using OniAccess.Speech;
using OniAccess.UI;
using OniAccess.UI.Controls;
using OniAccess.UI.Graph;
using OniAccess.Util;
using UnityEngine;
using Screen = OniAccess.Screens.Screen;
using SelectorValue = SandboxToolParameterMenu.SelectorValue;
using SliderValue = SandboxToolParameterMenu.SliderValue;

namespace OniAccess.Map.Tools {
	/// <summary>The open state of the sandbox parameter menu: the mod's own.</summary>
	internal static class SandboxParameters {
		public static bool IsOpen { get; private set; }

		public static void Open() {
			IsOpen = true;
			MapInput.PlaySound("HUD_Click_Open");
		}

		public static void Close() {
			IsOpen = false;
			MapInput.PlaySound("HUD_Click_Close");
		}

		public static void Closed() => IsOpen = false;
	}

	/// <summary>
	/// The game's sandbox parameter menu (<c>SandboxToolParameterMenu</c>), the
	/// rows the active tool shows, in the game's order. A slider is moved
	/// through the game's own setter, which stores the value in the sandbox
	/// settings; a selector opens a list of its options. The brush size and
	/// shape are left out: rectangles stand in for the brush.
	/// </summary>
	internal sealed class SandboxParametersScreen: Screen {
		public override string Key => "SandboxParameters";
		public override string ScreenName => STRINGS.ONIACCESS.SANDBOX.PARAM_MENU;
		public override int Layer => Layers.Mod;

		public override bool IsActive() =>
			SandboxParameters.IsOpen && SandboxMode.Active != null && SandboxToolParameterMenu.instance != null;

		public override void OnPop() => SandboxParameters.Closed();

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, () => {
				SandboxParameters.Close();
				Tts.Speak(STRINGS.ONIACCESS.TOOLTIP.CLOSED, SpeechKind.KeyAnswer);
			});
		}

		public override void Build(GraphBuilder b) {
			var menu = SandboxToolParameterMenu.instance;
			Selector(b, menu.entitySelector);
			Selector(b, menu.elementSelector);
			Selector(b, menu.storySelector);
			Slider(b, menu.noiseScaleSlider);
			Slider(b, menu.noiseDensitySlider);
			Slider(b, menu.massSlider);
			Slider(b, menu.temperatureSlider);
			Slider(b, menu.temperatureAdditiveSlider);
			Slider(b, menu.stressAdditiveSlider);
			Selector(b, menu.diseaseSelector);
			Slider(b, menu.diseaseCountSlider);
			Slider(b, menu.moraleSlider);
			TargetLayer(b, menu.shapeLayerControl);
		}

		// ---- selectors ----

		private void Selector(GraphBuilder b, SelectorValue selector) {
			if (selector.row == null || !selector.row.activeSelf) return;
			var node = GraphNodes.Dropdown(() => selector.labelText, () => SelectorValueText(selector),
				() => PushChild(new SandboxSelectorScreen(selector, this)));
			node.Target = selector.button;
			b.AddItem(ControlId.ForObject(selector.row), node);
		}

		// The option the game shows on the selector's button.
		private static string SelectorValueText(SelectorValue selector) =>
			Spoken.Text(selector.button.GetComponentInChildren<LocText>());

		// ---- sliders ----

		private static void Slider(GraphBuilder b, SliderValue value) {
			if (value.row == null || !value.row.activeSelf || value.slider == null) return;
			var node = GraphNodes.Slider(() => value.labelText, () => SliderText(value), (sign, step) => Step(value, sign, step))
				.WithTooltip(() => value.tooltip);
			node.Target = value.slider;
			b.AddItem(ControlId.ForObject(value.row), node);
		}

		/// <summary>"12.5 kg": the number the game's field beside the slider
		/// shows, and its unit.</summary>
		private static string SliderText(SliderValue value) {
			string number = value.inputField.field.text;
			return string.IsNullOrEmpty(value.unitString)
				? number
				: string.Format(STRINGS.ONIACCESS.SANDBOX.SLIDER_VALUE, number, value.unitString);
		}

		// The game's menu applies a slider's value from its onMove (SetVal in
		// SandboxToolParameterMenu.SpawnSlider: rounded, stored, shown in the
		// field), which the move event Set sends fires, with the slider's own sounds.
		// Answers whether the value moved: at an end of the range the slider's
		// boundary sound is the whole answer.
		private static bool Step(SliderValue value, int sign, AdjustStep step) =>
			Set.SliderStep(value.slider, sign, step);

		// ---- the target layer ----

		// Foreground or background, for tools and elements that can paint a
		// backwall. Enter clicks the other layer's toggle, as the game's row does.
		private static void TargetLayer(GraphBuilder b, SandboxToolParameterMenu_ShapeLayerControl control) {
			if (control == null || !control.row.activeSelf || !control.layerParent.activeSelf) return;
			var node = GraphNodes.Switch(() => STRINGS.UI.SANDBOXTOOLS.SETTINGS.TARGET_LAYER.NAME, () => LayerText(control),
				() => {
					var other = Background(control) ? control.layerMultiToggleForeground : control.layerMultiToggleBackground;
					if (!Press.Click(other))
						Log.Error("SandboxParametersScreen: the game's target layer toggle is not showing");
				});
			node.Target = control.layerMultiToggleForeground;
			b.AddItem(ControlId.ForObject(control.layerParent), node);
		}

		private static bool Background(SandboxToolParameterMenu_ShapeLayerControl control) =>
			control.layerMultiToggleBackground.CurrentState == 1;

		private static string LayerText(SandboxToolParameterMenu_ShapeLayerControl control) => Background(control)
			? (string)STRINGS.UI.SANDBOXTOOLS.SETTINGS.TARGET_LAYER.BACKGROUND_TOOLTIP
			: (string)STRINGS.UI.SANDBOXTOOLS.SETTINGS.TARGET_LAYER.FOREGROUND_TOOLTIP;
	}

	/// <summary>
	/// The options of one sandbox selector. A selector with categories (element,
	/// entity) lists each category with the options it holds; the others (germ,
	/// story trait) list their options. Type-ahead finds options in every
	/// category. Enter picks the option and returns to the parameter menu.
	/// </summary>
	internal sealed class SandboxSelectorScreen: Screen {
		private readonly SelectorValue _selector;
		private readonly SandboxParametersScreen _parent;

		public SandboxSelectorScreen(SelectorValue selector, SandboxParametersScreen parent) {
			_selector = selector;
			_parent = parent;
		}

		public override string Key => "SandboxSelector";
		public override string ScreenName => _selector.labelText;
		public override int Layer => Layers.Mod;

		public override bool IsActive() => true;

		public override void OnPush() => MapInput.PlaySound("HUD_Click_Open");

		public override void OnPop() => MapInput.PlaySound("HUD_Click_Close");

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, () => {
				Tts.Speak(STRINGS.ONIACCESS.TOOLTIP.CLOSED, SpeechKind.KeyAnswer);
				_parent.RemoveChild(this);
			});
		}

		public override void Build(GraphBuilder b) {
			var filters = _selector.filters;
			if (filters == null || filters.Length == 0) {
				Options(b, null, "all");
				return;
			}
			// The game's filters and options are fixed for the selector's life, so
			// their places in its lists are stable keys. A filter can appear twice,
			// and an option twice in one filter.
			for (int i = 0; i < filters.Length; i++) {
				var f = filters[i];
				string group = "filter" + i;
				b.BeginGroup(ControlId.Structural(group), GraphNodes.Group(() => f.Name));
				Options(b, f, group);
				b.EndGroup();
			}
		}

		private void Options(GraphBuilder b, SelectorValue.SearchFilter filter, string group) {
			var options = _selector.options;
			for (int i = 0; i < options.Length; i++) {
				var o = options[i];
				if (filter != null && !filter.condition(o)) continue;
				b.AddItem(ControlId.Referenced(o, group + ":" + i), GraphNodes.Button(() => _selector.getOptionName(o), () => Pick(o)));
			}
		}

		// The game's option buttons are only active while its panel is open and
		// filtered to their category, and opening the panel puts the keyboard in
		// its search field. The pick calls what the option's button calls
		// (SandboxToolParameterMenu.SpawnSelector: onValueChanged, then the panel
		// closes, and the panel is not open here).
		private void Pick(object option) {
			_selector.onValueChanged(option);
			Tts.Speak(STRINGS.ONIACCESS.STATES.SELECTED, SpeechKind.KeyAnswer);
			_parent.RemoveChild(this);
		}
	}
}
