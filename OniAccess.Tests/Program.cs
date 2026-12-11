using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Xunit;

namespace OniAccess.Tests {
	/// <summary>
	/// The offline test runner. It finds every method marked [Fact] or [Theory]
	/// in this assembly, so a test file needs no entry here: add the file and
	/// its tests run. Each test gets a fresh instance of its class (the
	/// constructor is the setup; IDisposable.Dispose the teardown), as in xUnit,
	/// whose small subset XunitShim.cs provides. A carried test may instead be a
	/// static method returning (name, passed, detail).
	///
	///   OniAccess.Tests.exe [filter] [--exclude-evaluator | --evaluator-only]
	/// A filter runs only the tests whose Class.Method name contains it. The two
	/// switches split the suite for Windows, where the game's assemblies need
	/// .NET 8 and the dev server's evaluator needs .NET Framework: tests in a
	/// class marked [EvaluatorTests] are the second group.
	/// </summary>
	static class Program {
		static int Main(string[] args) {
			bool excludeEvaluator = args.Contains("--exclude-evaluator");
			bool evaluatorOnly = args.Contains("--evaluator-only");
			string filter = args.FirstOrDefault(a => !a.StartsWith("--"));

			// The game's assemblies are resolved from ONI_MANAGED (test.sh and
			// windows/test.ps1 set it).
			var managed = Environment.GetEnvironmentVariable("ONI_MANAGED");
			if (string.IsNullOrEmpty(managed) || !Directory.Exists(managed)) {
				Console.Error.WriteLine("ONI_MANAGED must point at the game's Managed directory.");
				return 2;
			}
			AppDomain.CurrentDomain.AssemblyResolve += (sender, e) => {
				var path = Path.Combine(managed, new AssemblyName(e.Name).Name + ".dll");
				return File.Exists(path) ? Assembly.LoadFrom(path) : null;
			};

			return Run(filter, excludeEvaluator, evaluatorOnly);
		}

		// The game's key names, as far as the tests use them. The game's own table
		// (GameUtil.GetKeycodeLocalized) cannot be used here: the first call to
		// GameUtil brings up GameTags, which registers an empty name for every tag
		// it defines, and tests that read a tag's name would then depend on which
		// test ran first.
		static string OfflineKeyName(KKeyCode key) {
			switch (key) {
				case KKeyCode.Return: return STRINGS.INPUT.ENTER;
				case KKeyCode.Escape: return STRINGS.INPUT.ESCAPE;
				case KKeyCode.Space: return STRINGS.INPUT.SPACE;
				case KKeyCode.Tab: return STRINGS.INPUT.TAB;
				case KKeyCode.MouseScrollUp: return "Mouse Scroll Up";
				case KKeyCode.MouseScrollDown: return "Mouse Scroll Down";
				case KKeyCode.KeypadPlus: return "Num +";
				case KKeyCode.KeypadMinus: return "Num -";
				default: return key.ToString();
			}
		}

		// On .NET Framework (windows/test.ps1's evaluator run) some test classes
		// cannot load, because the game's U60 assemblies use features that
		// runtime lacks (default interface methods among them). Only the
		// [EvaluatorTests] classes run there, so the rest may be skipped; in
		// every other run a type that does not load is an error.
		static IEnumerable<Type> LoadableTypes(bool evaluatorOnly) {
			try {
				return typeof(Program).Assembly.GetTypes();
			} catch (ReflectionTypeLoadException e) when (evaluatorOnly) {
				return e.Types.Where(t => t != null);
			}
		}

		static int Run(string filter, bool excludeEvaluator, bool evaluatorOnly) {
			OniAccess.Speech.TextFilter.KeyName = OfflineKeyName;
			// The game's sounds go through Unity's native code, which the offline tests cannot reach.
			OniAccess.UI.Controls.Press.PlaySound = name => { };
			int passed = 0;
			var failures = new List<string>();
			var types = LoadableTypes(evaluatorOnly).OrderBy(t => t.FullName, StringComparer.Ordinal);
			foreach (var type in types) {
				bool evaluator = type.GetCustomAttribute<EvaluatorTestsAttribute>() != null;
				if (evaluator && excludeEvaluator) continue;
				if (!evaluator && evaluatorOnly) continue;
				var methods = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
					.Where(m => m.GetCustomAttribute<FactAttribute>() != null)
					.OrderBy(m => m.Name, StringComparer.Ordinal);
				foreach (var method in methods) {
					string name = type.Name + "." + method.Name;
					if (filter != null && name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;
					var rows = method.GetCustomAttributes<InlineDataAttribute>().Select(d => d.Data).ToList();
					if (method.GetCustomAttribute<TheoryAttribute>() == null) rows = new List<object[]> { new object[0] };
					else if (rows.Count == 0) { failures.Add(name + ": a [Theory] with no [InlineData]"); continue; }
					foreach (var row in rows) {
						string label = row.Length == 0 ? name : name + "(" + string.Join(", ", row.Select(v => v ?? "null")) + ")";
						string failure = RunOne(type, method, row);
						if (failure == null) passed++;
						else failures.Add(label + ": " + failure);
					}
				}
			}

			foreach (string f in failures) Console.WriteLine("FAIL " + f);
			Console.WriteLine();
			Console.WriteLine(passed + " passed, " + failures.Count + " failed");
			if (passed + failures.Count == 0) {
				Console.WriteLine("No tests ran.");
				return 1;
			}
			return failures.Count == 0 ? 0 : 1;
		}

		static string RunOne(Type type, MethodInfo method, object[] row) {
			object instance = null;
			try {
				if (!method.IsStatic) instance = Activator.CreateInstance(type, nonPublic: true);
				var parameters = method.GetParameters();
				var args = new object[parameters.Length];
				for (int i = 0; i < args.Length; i++)
					args[i] = i < row.Length ? Coerce(row[i], parameters[i].ParameterType) : parameters[i].DefaultValue;
				object result = method.Invoke(instance, args);
				if (result is ValueTuple<string, bool, string> carried && !carried.Item2)
					return carried.Item3;
				return null;
			} catch (TargetInvocationException e) {
				var inner = e.InnerException;
				return inner is XunitException ? inner.Message : inner.ToString();
			} catch (Exception e) {
				return e.ToString();
			} finally {
				try {
					(instance as IDisposable)?.Dispose();
				} catch (Exception e) {
					Console.WriteLine("FAIL " + type.Name + "." + method.Name + " teardown: " + e);
				}
			}
		}

		static object Coerce(object value, Type target) {
			if (value == null || target.IsInstanceOfType(value)) return value;
			var underlying = Nullable.GetUnderlyingType(target) ?? target;
			if (underlying.IsEnum) return Enum.ToObject(underlying, value);
			return Convert.ChangeType(value, underlying);
		}
	}

	/// <summary>Marks a test class whose tests need the dev server's C# evaluator
	/// (Mono.CSharp), which runs on .NET Framework and Mono but not on .NET 8.</summary>
	[AttributeUsage(AttributeTargets.Class)]
	sealed class EvaluatorTestsAttribute: Attribute { }
}
