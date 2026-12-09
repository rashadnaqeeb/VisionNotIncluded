using System;
using System.IO;
using System.Reflection;
using OniAccess.Util;

namespace OniAccess.Modularity {
	/// <summary>
	/// Loads and hot-swaps the feature module (Module/OniAccess.Module.dll under
	/// the mod folder). ONI's DLLLoader loads every DLL at the mod root and locks
	/// it, but never looks in subfolders, so the module lives in Module/ and is
	/// loaded from bytes: the file is never locked, and rebuilding and copying it
	/// while the game runs is safe.
	///
	/// A reload checks the new build before the old one is touched: the bytes
	/// must load, every type must resolve, every method must compile against the
	/// running game and host, and the entry type must construct. Only then is the
	/// old generation disposed and the new one started. If the new one throws
	/// while starting, it is disposed and the old generation is started again, so
	/// a bad build never leaves the game silent.
	///
	/// Mono binds assemblies without a strong name by simple name, so
	/// byte-loading an unchanged name returns the old image. The module project
	/// stamps a fresh assembly name into every build; <see cref="Describe"/>
	/// shows the loaded name so a swap can be verified. Old generations stay in
	/// memory (net48 cannot unload them), which is fine for a dev loop.
	/// </summary>
	public static class ModuleLoader {
		public static Assembly CurrentAssembly { get; private set; }
		public static int Generation { get; private set; }
		public static int FailedReloads { get; private set; }
		public static string LastError { get; private set; }

		private static IModModule _module;
		private static Type _moduleType;
		private static string _path;
		private static System.DateTime _loadedWriteTime;
		private static string _lastTickError;

		/// <summary>Load the first generation. A module that cannot start is an
		/// error: the mod is not working, and the player must find out.</summary>
		public static bool LoadInitial(string modulePath) {
			_path = modulePath;
			if (!Prepare(out var asm, out var type, out var module, out var error)) {
				LastError = "[module] initial load refused: " + error;
				Log.Error(LastError);
				return false;
			}
			if (Start(asm, type, module, out error)) return true;
			Log.Error("[module load] " + error);
			return false;
		}

		/// <summary>Swap to the build now on disk. Returns a report for the dev server.</summary>
		public static string Reload() {
			string current = CurrentAssembly?.GetName().Name;
			string candidate = null;
			try {
				candidate = AssemblyName.GetAssemblyName(_path).Name;
			} catch (Exception e) {
				// Prepare reads the same file next and reports why it cannot be loaded.
				Log.Warn("[reload] could not read the assembly name of " + _path + ": " + e.Message);
			}
			if (current != null && candidate == current)
				return "module: gen " + Generation + " unchanged (" + current + "): rebuild the module before reloading\n";

			// 1. Check the new build. The running generation is untouched.
			_lastTickError = null;
			if (!Prepare(out var asm, out var type, out var module, out var error)) {
				FailedReloads++;
				LastError = "[reload refused] " + error;
				// The old generation still runs, so play is not touched.
				Log.Warn(LastError);
				return "[reload refused] the running module was left alone.\n" + error + "\n";
			}

			// 2. Swap.
			var oldType = _moduleType;
			var oldAsm = CurrentAssembly;
			DisposeCurrent();
			if (Start(asm, type, module, out error)) return Describe();

			// 3. The new build died while starting. Bring the old one back.
			FailedReloads++;
			string report = "[reload failed] the new module threw while loading.\n" + error + "\n";
			if (oldType != null) {
				try {
					var old = (IModModule)Activator.CreateInstance(oldType);
					if (Start(oldAsm, oldType, old, out var rollbackError, countGeneration: false)) {
						Log.Warn("[reload failed] rolled back to " + oldAsm.GetName().Name + ". The new build threw: " + error);
						return report + "Rolled back to " + oldAsm.GetName().Name + ".\n";
					}
					report += "[rollback failed] " + rollbackError + "\n";
				} catch (Exception e) {
					report += "[rollback failed] " + e + "\n";
				}
			}
			// Nothing is running now; do not go on naming the old generation as loaded.
			CurrentAssembly = null;
			_moduleType = null;
			Log.Error(report);
			return report;
		}

		/// <summary>Run the module's frame. A failure costs the player whatever the
		/// frame would have done, so it is an error; the same failure on later
		/// frames is not logged again.</summary>
		public static void Tick() {
			try {
				_module?.Tick();
			} catch (Exception e) {
				string message = e.GetType().Name + ": " + e.Message;
				if (message == _lastTickError) return;
				_lastTickError = message;
				Log.Error("[module tick] " + e);
			}
		}

		public static string Describe() {
			if (_module == null) return "module: none loaded\nlast error: " + (LastError ?? "none") + "\n";
			System.DateTime onDisk = File.Exists(_path) ? File.GetLastWriteTime(_path) : System.DateTime.MinValue;
			return "module: gen " + Generation
				+ "\nassembly: " + CurrentAssembly.GetName().Name
				+ "\nfile: " + _path
				+ "\nwritten: " + onDisk.ToString("yyyy-MM-dd HH:mm:ss")
				+ "\nstale: " + (onDisk != _loadedWriteTime ? "yes, a newer build is on disk" : "no")
				+ "\nfailed reloads: " + FailedReloads
				+ (LastError != null ? "\nlast error: " + LastError : "") + "\n";
		}

		/// <summary>Read, load and construct, without starting anything.</summary>
		private static bool Prepare(out Assembly asm, out Type type, out IModModule module, out string error) {
			asm = null;
			type = null;
			module = null;
			error = null;
			try {
				if (!File.Exists(_path)) {
					error = "not found: " + _path;
					return false;
				}
				byte[] bytes = File.ReadAllBytes(_path);
				string pdbPath = Path.ChangeExtension(_path, ".pdb");
				byte[] pdb = File.Exists(pdbPath) ? File.ReadAllBytes(pdbPath) : null;
				asm = pdb != null ? Assembly.Load(bytes, pdb) : Assembly.Load(bytes);
				// GetTypes resolves every type definition: a build against a missing
				// game type or base class fails here.
				foreach (var t in asm.GetTypes()) {
					if (typeof(IModModule).IsAssignableFrom(t) && !t.IsAbstract && !t.IsInterface) {
						type = t;
						break;
					}
				}
				if (type == null) {
					error = "no IModModule implementor in " + asm.GetName().Name;
					return false;
				}
#if DEBUG
				error = CompileAll(asm);
				if (error != null) return false;
#endif
				module = (IModModule)Activator.CreateInstance(type);
				return true;
			} catch (ReflectionTypeLoadException e) {
				var sb = new System.Text.StringBuilder(e.Message);
				foreach (var le in e.LoaderExceptions)
					if (le != null) sb.Append("\n  ").Append(le.Message);
				error = sb.ToString();
				return false;
			} catch (Exception e) {
				error = e.ToString();
				return false;
			}
		}

#if DEBUG
		/// <summary>Compile every method of the new build now, while the old one
		/// still runs. A method that names a field, method or type the game or the
		/// host no longer has fails to compile, and that is found here instead of
		/// at its first call in the middle of play. Debug builds only: it costs a
		/// moment per load.</summary>
		private static string CompileAll(Assembly asm) {
			const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
			var failures = new System.Text.StringBuilder();
			int count = 0;
			foreach (var t in asm.GetTypes()) {
				if (t.ContainsGenericParameters) continue;
				foreach (var member in t.GetMembers(all)) {
					var method = member as MethodBase;
					if (method == null || method.IsAbstract || method.ContainsGenericParameters) continue;
					if ((method.GetMethodImplementationFlags() & MethodImplAttributes.InternalCall) != 0) continue;
					if ((method.Attributes & MethodAttributes.PinvokeImpl) != 0) continue; // a native import: resolved at first call
					try {
						method.MethodHandle.GetFunctionPointer(); // asks the runtime to compile it
					} catch (Exception e) {
						if (count++ < 20)
							failures.Append("\n  ").Append(t.FullName).Append('.').Append(method.Name).Append(": ").Append(e.GetBaseException().Message);
					}
				}
			}
			if (count == 0) return null;
			return count + " method(s) do not compile against the running game and host:" + failures + (count > 20 ? "\n  ..." : "");
		}
#endif

		private static bool Start(Assembly asm, Type type, IModModule module, out string error, bool countGeneration = true) {
			error = null;
			if (countGeneration) Generation++;
			try {
				module.Load();
			} catch (Exception e) {
				error = e.ToString();
				if (countGeneration) Generation--;
				// A Load that died partway has already hooked some things; Dispose takes them back out.
				try {
					module.Dispose();
				} catch (Exception de) {
					Log.Error("[module] dispose after failed load: " + de);
				}
				HostCleanup();
				LastError = "[module load] " + error;
				return false;
			}
			CurrentAssembly = asm;
			_moduleType = type;
			_module = module;
			// After a rollback the file on disk is still the build that failed: keep reporting it as stale.
			if (countGeneration) _loadedWriteTime = File.GetLastWriteTime(_path);
			Log.Info("[module] gen " + Generation + " loaded: " + asm.GetName().Name);
			return true;
		}

		private static void DisposeCurrent() {
			if (_module == null) return;
			try {
				_module.Dispose();
			} catch (Exception e) {
				// A hook left behind doubles speech or keys for the rest of the session.
				Log.Error("[module dispose] gen " + Generation + ": " + e);
			}
			_module = null;
			HostCleanup();
		}

		/// <summary>The host unwinds again what the module should have unwound
		/// itself: nothing module-shaped may stay registered in the host after a
		/// generation ends.</summary>
		private static void HostCleanup() {
#if DEBUG
			Dev.DevServer.Instance.ClearModuleRoutes();
#endif
		}
	}
}
