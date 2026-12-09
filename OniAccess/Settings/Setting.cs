using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace OniAccess.Settings {
	/// <summary>
	/// One mod setting (or category) in the persisted tree. The leaf types
	/// (<see cref="BoolSetting"/>, <see cref="IntSetting"/>, <see cref="ChoiceSetting"/>,
	/// <see cref="StringSetting"/>, <see cref="JsonSetting"/>, the key bindings) carry a typed value;
	/// <see cref="CategorySetting"/> nests children. <see cref="FullPath"/> (the dot-path down the
	/// tree) is the serialization key, so reorganizing the menu doesn't break saved settings as long
	/// as keys are stable. A label is a <c>LocString</c> read at the moment it is spoken, or comes
	/// from a live <see cref="LabelProvider"/>.
	/// </summary>
	public abstract class Setting {
		public string Key { get; }
		public CategorySetting Parent { get; internal set; }

		private readonly LocString _label;

		/// <summary>Restore this setting to its registration-time default (the Reset buttons in the
		/// mod menu). Value types Set() their stored Default (firing Changed so live consumers apply);
		/// categories recurse; bindings restore the default combos.</summary>
		public virtual void ResetToDefault() { }

		/// <summary>Live label override (e.g. a binding showing its current key); wins over the
		/// label given at construction.</summary>
		public Func<string> LabelProvider { get; set; }

		public string Label => LabelProvider != null ? LabelProvider() : Resolve(_label);

		/// <summary>A line that says what the setting does, spoken with it as its description. Null
		/// for a setting whose name says enough.</summary>
		public LocString Description { get; set; }

		/// <summary>The description as it reads now, or null when there is none.</summary>
		public string DescriptionText => Description == null ? null : Resolve(Description);

		/// <summary>
		/// The text of a mod string as it reads now. The game replaces a translated string's static
		/// field with a new object when it loads a translation, so the object a setting was given at
		/// registration can hold the English for good; its key still names the string in the game's
		/// table, which is what <c>LocString.ToString()</c> reads. A string with no key (plain text,
		/// such as a voice's name) is its own text.
		/// </summary>
		public static string Resolve(LocString text)
			=> text.key.IsValid() && Strings.TryGet(text.key, out var entry) ? entry.String : text.text;

		/// <summary>Whether this node's key is part of its serialized path. UI-only grouping categories
		/// can opt out so reorganizing the menu doesn't move saved keys.</summary>
		public virtual bool IncludeInPath => true;

		/// <summary>Order among its siblings in the settings menu: lower comes first, equal ones keep
		/// the order they were added in.</summary>
		public int SortPriority { get; set; }

		/// <summary>When true the settings menu skips this node (state edited indirectly).</summary>
		public bool Hidden { get; set; }

		/// <summary>Asked on every render of the settings menu: false leaves the node out for now (a
		/// speech rate while a screen reader speaks). Null means always shown.</summary>
		public Func<bool> VisibleWhen { get; set; }

		/// <summary>Whether the settings menu shows this node right now.</summary>
		public bool Visible => !Hidden && (VisibleWhen == null || VisibleWhen());

		protected Setting(string key, LocString label) {
			Key = key;
			_label = label;
		}

		public string FullPath {
			get {
				var parentPath = (Parent == null || Parent.IsRoot) ? string.Empty : Parent.FullPath;
				if (!IncludeInPath) return parentPath;
				if (string.IsNullOrEmpty(parentPath)) return Key;
				return parentPath + "." + Key;
			}
		}

		public virtual bool IsRoot => false;

		/// <summary>The value to serialize (null for categories and buttons, which hold none; null for a
		/// nullable override that inherits, which saves as JSON null).</summary>
		public abstract object BoxedValue { get; }

		/// <summary>Whether the setting holds its registration-time default. Only settings that differ
		/// from their default are written to the file, so a default changed in a later version takes
		/// effect on a machine that never changed the setting. Categories and buttons hold no value and
		/// always answer true.</summary>
		public abstract bool IsDefault { get; }

		/// <summary>Load a value from deserialized JSON (a Newtonsoft JToken). A value of the wrong
		/// JSON type throws (<see cref="WrongType"/>): the mod never writes one, so the file is damaged
		/// or the setting changed its kind, and <see cref="ModSettings"/> reports it.</summary>
		public abstract void LoadValue(object value);

		/// <summary>The exception for a saved value this kind of setting cannot hold.</summary>
		protected static InvalidDataException WrongType(object value, string expected)
			=> new InvalidDataException("expected " + expected + ", found "
				+ (value is JToken token ? token.ToString(Formatting.None) : value == null ? "nothing" : value.GetType().Name));
	}
}
