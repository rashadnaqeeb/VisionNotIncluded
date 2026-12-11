using System.Collections.Generic;
using System.Linq;

namespace OniAccess.Settings {
	/// <summary>A node that nests child settings (a tree branch). Not persisted itself.</summary>
	public class CategorySetting: Setting {
		private readonly List<Setting> _children = new List<Setting>();
		public override bool IncludeInPath { get; }

		public IReadOnlyList<Setting> Children => _children;

		public CategorySetting(string key, LocString label, bool includeInPath = true)
			: base(key, label) {
			IncludeInPath = includeInPath;
		}

		/// <summary>Add a child. The children are kept in the order they are shown:
		/// by <see cref="Setting.SortPriority"/>, lower first, and in the order they
		/// were added among equals. Set the priority before adding.</summary>
		public CategorySetting Add(Setting child) {
			child.Parent = this;
			int at = _children.Count;
			while (at > 0 && _children[at - 1].SortPriority > child.SortPriority) at--;
			_children.Insert(at, child);
			return this;
		}

		/// <summary>Remove a child and its subtree.</summary>
		public void Remove(Setting child) {
			if (_children.Remove(child)) child.Parent = null;
		}

		public T Get<T>(string key) where T : Setting
			=> _children.OfType<T>().FirstOrDefault(c => c.Key == key);

		public Setting GetByKey(string key) => _children.FirstOrDefault(c => c.Key == key);

		public override object BoxedValue => null;
		public override bool IsDefault => true; // not persisted itself; its leaves are
		public override void LoadValue(object value) { }
	}
}
