using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Xunit;

namespace OniAccess.Tests {
	/// <summary>
	/// Runs every method marked [Fact] or [Theory] in this assembly, so a test
	/// file written that way needs no entry in Program.cs. Each test gets a
	/// fresh instance of its class (the constructor is the setup,
	/// IDisposable.Dispose the teardown), as in xUnit, whose small subset
	/// XunitShim.cs provides.
	/// </summary>
	static class FactRunner {
		public static IEnumerable<(string, bool, string)> All() {
			var types = typeof(FactRunner).Assembly.GetTypes().OrderBy(t => t.FullName, StringComparer.Ordinal);
			foreach (var type in types) {
				var methods = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
					.Where(m => m.GetCustomAttribute<FactAttribute>() != null)
					.OrderBy(m => m.Name, StringComparer.Ordinal);
				foreach (var method in methods) {
					string name = type.Name + "." + method.Name;
					var rows = method.GetCustomAttributes<InlineDataAttribute>().Select(d => d.Data).ToList();
					if (method.GetCustomAttribute<TheoryAttribute>() == null) {
						rows = new List<object[]> { new object[0] };
					} else if (rows.Count == 0) {
						yield return (name, false, "a [Theory] with no [InlineData]");
						continue;
					}
					foreach (var row in rows) {
						string label = row.Length == 0 ? name : name + "(" + string.Join(", ", row.Select(v => v ?? "null")) + ")";
						string failure = RunOne(type, method, row);
						yield return (label, failure == null, failure ?? "OK");
					}
				}
			}
		}

		private static string RunOne(Type type, MethodInfo method, object[] row) {
			object instance = null;
			string failure = null;
			try {
				if (!method.IsStatic) instance = Activator.CreateInstance(type, nonPublic: true);
				var parameters = method.GetParameters();
				var args = new object[parameters.Length];
				for (int i = 0; i < args.Length; i++)
					args[i] = i < row.Length ? Coerce(row[i], parameters[i].ParameterType) : parameters[i].DefaultValue;
				method.Invoke(instance, args);
			} catch (TargetInvocationException e) {
				var inner = e.InnerException;
				failure = inner is XunitException ? inner.Message : inner.ToString();
			} catch (Exception e) {
				failure = e.ToString();
			} finally {
				try {
					(instance as IDisposable)?.Dispose();
				} catch (Exception e) {
					failure = (failure == null ? "" : failure + "; ") + "teardown: " + e;
				}
			}
			return failure;
		}

		private static object Coerce(object value, Type target) {
			if (value == null || target.IsInstanceOfType(value)) return value;
			var underlying = Nullable.GetUnderlyingType(target) ?? target;
			if (underlying.IsEnum) return Enum.ToObject(underlying, value);
			return Convert.ChangeType(value, underlying);
		}
	}
}
