using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// The subset of xUnit's surface the tests use, so tests written for WOTR and
// ATS (which run on xUnit) carry over unchanged while the suite stays one
// .NET Framework program that Mono runs. Program.cs is the runner.
namespace Xunit {
	[AttributeUsage(AttributeTargets.Method)]
	public class FactAttribute: Attribute { }

	[AttributeUsage(AttributeTargets.Method)]
	public sealed class TheoryAttribute: FactAttribute { }

	[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
	public sealed class InlineDataAttribute: Attribute {
		public object[] Data { get; }
		public InlineDataAttribute(params object[] data) { Data = data ?? new object[] { null }; }
	}

	public sealed class XunitException: Exception {
		public XunitException(string message) : base(message) { }
	}

	public static class Assert {
		private static void Fail(string message) => throw new XunitException(message);

		private static string Show(object value) {
			if (value == null) return "null";
			if (value is string s) return "\"" + s + "\"";
			if (value is IEnumerable e) return "[" + string.Join(", ", e.Cast<object>().Select(Show)) + "]";
			return value.ToString();
		}

		private static bool AreEqual(object expected, object actual) {
			if (expected == null || actual == null) return expected == null && actual == null;
			if (expected.Equals(actual)) return true;
			if (expected is string || actual is string) return false;
			if (expected is IEnumerable a && actual is IEnumerable b) {
				var x = a.Cast<object>().ToList();
				var y = b.Cast<object>().ToList();
				if (x.Count != y.Count) return false;
				for (int i = 0; i < x.Count; i++)
					if (!AreEqual(x[i], y[i])) return false;
				return true;
			}
			return false;
		}

		public static void True(bool condition, string message = null) {
			if (!condition) Fail(message ?? "expected true");
		}

		public static void False(bool condition, string message = null) {
			if (condition) Fail(message ?? "expected false");
		}

		public static void Equal<T>(T expected, T actual) {
			if (!AreEqual(expected, actual)) Fail("expected " + Show(expected) + ", got " + Show(actual));
		}

		public static void Equal(double expected, double actual, int precision) {
			if (Math.Round(expected, precision) != Math.Round(actual, precision))
				Fail("expected " + expected + ", got " + actual);
		}

		public static void NotEqual<T>(T expected, T actual) {
			if (AreEqual(expected, actual)) Fail("expected a value other than " + Show(expected));
		}

		public static void Null(object value) {
			if (value != null) Fail("expected null, got " + Show(value));
		}

		public static void NotNull(object value) {
			if (value == null) Fail("expected a value, got null");
		}

		public static void Same(object expected, object actual) {
			if (!ReferenceEquals(expected, actual)) Fail("expected the same instance: " + Show(expected) + ", got " + Show(actual));
		}

		public static void NotSame(object expected, object actual) {
			if (ReferenceEquals(expected, actual)) Fail("expected different instances");
		}

		public static void Empty(IEnumerable collection) {
			var items = collection.Cast<object>().ToList();
			if (items.Count != 0) Fail("expected empty, got " + Show(items));
		}

		public static void NotEmpty(IEnumerable collection) {
			if (!collection.Cast<object>().Any()) Fail("expected a non-empty collection");
		}

		public static T Single<T>(IEnumerable<T> collection) {
			var items = collection.ToList();
			if (items.Count != 1) Fail("expected one element, got " + items.Count + ": " + Show(items));
			return items[0];
		}

		public static void Contains<T>(T expected, IEnumerable<T> collection) {
			if (!collection.Any(item => AreEqual(expected, item))) Fail("expected " + Show(collection) + " to contain " + Show(expected));
		}

		public static void DoesNotContain<T>(T expected, IEnumerable<T> collection) {
			if (collection.Any(item => AreEqual(expected, item))) Fail("expected " + Show(collection) + " not to contain " + Show(expected));
		}

		public static void Contains(string expectedSubstring, string actual) {
			if (actual == null || actual.IndexOf(expectedSubstring, StringComparison.Ordinal) < 0)
				Fail("expected " + Show(actual) + " to contain " + Show(expectedSubstring));
		}

		public static void DoesNotContain(string expectedSubstring, string actual) {
			if (actual != null && actual.IndexOf(expectedSubstring, StringComparison.Ordinal) >= 0)
				Fail("expected " + Show(actual) + " not to contain " + Show(expectedSubstring));
		}

		public static void StartsWith(string expectedStart, string actual) {
			if (actual == null || !actual.StartsWith(expectedStart, StringComparison.Ordinal))
				Fail("expected " + Show(actual) + " to start with " + Show(expectedStart));
		}

		public static void EndsWith(string expectedEnd, string actual) {
			if (actual == null || !actual.EndsWith(expectedEnd, StringComparison.Ordinal))
				Fail("expected " + Show(actual) + " to end with " + Show(expectedEnd));
		}

		public static void InRange<T>(T actual, T low, T high) where T : IComparable<T> {
			if (actual.CompareTo(low) < 0 || actual.CompareTo(high) > 0)
				Fail("expected " + actual + " in [" + low + ", " + high + "]");
		}

		public static T IsType<T>(object value) {
			if (value == null || value.GetType() != typeof(T))
				Fail("expected type " + typeof(T).Name + ", got " + (value == null ? "null" : value.GetType().Name));
			return (T)value;
		}

		public static T IsAssignableFrom<T>(object value) {
			if (!(value is T)) Fail("expected a " + typeof(T).Name + ", got " + (value == null ? "null" : value.GetType().Name));
			return (T)value;
		}

		public static T Throws<T>(System.Action action) where T : Exception {
			try {
				action();
			} catch (T expected) when (expected.GetType() == typeof(T)) {
				return expected;
			} catch (Exception other) {
				Fail("expected " + typeof(T).Name + ", got " + other.GetType().Name + ": " + other.Message);
			}
			Fail("expected " + typeof(T).Name + ", nothing was thrown");
			return null;
		}

		public static T ThrowsAny<T>(System.Action action) where T : Exception {
			try {
				action();
			} catch (T expected) {
				return expected;
			} catch (Exception other) {
				Fail("expected " + typeof(T).Name + ", got " + other.GetType().Name + ": " + other.Message);
			}
			Fail("expected " + typeof(T).Name + ", nothing was thrown");
			return null;
		}

		public static void All<T>(IEnumerable<T> collection, System.Action<T> check) {
			int i = 0;
			foreach (var item in collection) {
				try {
					check(item);
				} catch (XunitException e) {
					Fail("item " + i + " (" + Show(item) + "): " + e.Message);
				}
				i++;
			}
		}

		public static void Collection<T>(IEnumerable<T> collection, params System.Action<T>[] checks) {
			var items = collection.ToList();
			if (items.Count != checks.Length) Fail("expected " + checks.Length + " elements, got " + items.Count + ": " + Show(items));
			for (int i = 0; i < items.Count; i++) {
				try {
					checks[i](items[i]);
				} catch (XunitException e) {
					Fail("element " + i + ": " + e.Message);
				}
			}
		}
	}
}
