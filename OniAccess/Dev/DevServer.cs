#if DEBUG
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using OniAccess.Modularity;
using OniAccess.Util;

namespace OniAccess.Dev {
	/// <summary>
	/// Dev-only driver inside the game: a loopback HTTP server, so a tester that
	/// can neither see the screen nor hear the speech can drive and observe the
	/// live mod. Debug builds only, and even then inert unless ONIACCESS_DEV=1 is
	/// set or the marker file <c>devserver.enable</c> sits in the mod's data
	/// folder (scripts/run-game.sh writes it).
	///
	/// Host routes:
	///   GET  /health                 liveness and state, answered off the main thread.
	///   POST /eval?settle=MS&amp;timeout=MS  body = C#, run on the main thread. The reply ends with
	///                                the lines the code caused to be spoken. Code still running
	///                                after the timeout (default 20000) is interrupted.
	///   POST /wait?timeout=MS        body = C# bool expression, checked every frame until true.
	///   GET  /speech?since=N&amp;wait=MS lines spoken since cursor N; wait blocks for the next one.
	///   GET  /log?since=N&amp;grep=TEXT&amp;level=error  the game's log lines (the mod's and Unity's).
	///   GET  /screenshot?path=P      write the frame to a PNG, reply with its path.
	///   POST /reload                 swap in the module build on disk.
	///   GET  /module                 the loaded module generation.
	///   POST /mute                   body = on | off. Empty reports.
	///   POST /quit                   close the game.
	/// The module adds its own routes on load and they are removed when it is
	/// disposed, so a reload swaps the handlers with the code they call.
	///
	/// The driver's actions stay silent for the player: any request other than
	/// the read-only ones sets <see cref="DriverQuiet"/>, which mutes the mod's
	/// speech output (the /speech ring still gets every line) and everything the
	/// game plays (<see cref="DevAudioMute"/>), and a physical key press or click
	/// clears it. It starts set, since the driver launched the game.
	///
	/// While the server is enabled the game survives errors: <see cref="CrashGuard"/>
	/// keeps the crash reporter's dialog away, and the errors are read with /log.
	///
	/// Work that touches the game runs on the Unity main thread: the HTTP thread
	/// queues a job and blocks until <see cref="Pump"/> runs it.
	/// </summary>
	public sealed class DevServer {
		public static readonly DevServer Instance = new DevServer();

		public const string EnableEnv = "ONIACCESS_DEV";
		public const string PortEnv = "ONIACCESS_DEV_PORT";
		public const string MarkerFile = "devserver.enable"; // under Mod.DataDir
		public const int DefaultPort = 8772; // Tangledeep 8770, WrathAccess 8771, ATS 8773; keep distinct.

		// handler(method, body, query). Runs on the HTTP thread; use OnMain to touch the game.
		private readonly Dictionary<string, Func<string, string, string, string>> _moduleRoutes
			= new Dictionary<string, Func<string, string, string, string>>(StringComparer.OrdinalIgnoreCase);
		private readonly object _routeLock = new object();

		private sealed class Job {
			public Func<string> Work;
			public string Result = "";
			public int State; // 0 pending, 1 running or done, 2 abandoned by a caller that timed out
			public readonly ManualResetEventSlim Done = new ManualResetEventSlim(false);
		}

		private sealed class WaitJob {
			public Func<bool> Predicate;
			public System.DateTime Deadline;
			public int Frames;
			public bool Satisfied;
			public string Error;
			public readonly System.Diagnostics.Stopwatch Timer = System.Diagnostics.Stopwatch.StartNew();
			public readonly ManualResetEventSlim Done = new ManualResetEventSlim(false);
		}

		private readonly LineRing _speech = new LineRing(1000);
		private readonly LineRing _log = new LineRing(4000);
		private readonly LineRing _errors = new LineRing(500);
		private readonly CSharpEvaluator _evaluator = new CSharpEvaluator();
		private readonly ConcurrentQueue<Job> _jobs = new ConcurrentQueue<Job>();
		private readonly List<WaitJob> _waits = new List<WaitJob>();
		private DevHttpServer _http;
		private int _port;
		private long _frame;
		private long _lastPumpTicks;
		private bool _focused;
		private volatile bool _quit;
		private volatile bool _driverQuiet = true;
		private readonly DevAudioMute _audio = new DevAudioMute();
		// The mute flags as the last frame left them, for /health, which must
		// answer when the main thread does not.
		private volatile string _audioMuted = "no";

		/// <summary>True once the server is listening. Module code uses it to skip
		/// dev-only hooks in a normal Debug run.</summary>
		public bool Enabled { get; private set; }

		/// <summary>True while the driver has the game; the module mutes speech
		/// output while it holds. Set by driving requests, cleared by physical input.</summary>
		public bool DriverQuiet => _driverQuiet;

		public void RegisterRoute(string route, Func<string, string, string, string> handler) {
			lock (_routeLock) _moduleRoutes[route] = handler;
		}

		public void UnregisterRoute(string route) {
			lock (_routeLock) _moduleRoutes.Remove(route);
		}

		public void ClearModuleRoutes() {
			lock (_routeLock) _moduleRoutes.Clear();
		}

		/// <summary>Run work on the Unity main thread (next Pump) and block for its result.</summary>
		public string OnMain(Func<string> work, int timeoutSeconds = 30) {
			var job = new Job { Work = work };
			_jobs.Enqueue(job);
			if (!job.Done.Wait(TimeSpan.FromSeconds(timeoutSeconds))) {
				// Abandon it if it has not started: the caller will retry, and the work must not run twice.
				if (Interlocked.CompareExchange(ref job.State, 2, 0) == 0)
					return "[timeout] the main thread did not run the job within " + timeoutSeconds + "s (loading, or frozen?). It was cancelled; retry.\n";
				job.Done.Wait(); // it started just now: let it finish
			}
			job.Done.Dispose();
			return job.Result;
		}

		/// <summary>Record one spoken line. The module's speech layer calls this for
		/// every line, muted or not: the tester cannot hear, so this is how speech
		/// is observed.</summary>
		public void TapSpeech(string line) => _speech.Add(line);

		/// <summary>The cursor a later /speech?since= call would pass to see only newer lines.</summary>
		public long SpeechCursor => _speech.Next;

		/// <summary>The lines in the speech ring from <paramref name="since"/> on, for module routes.</summary>
		public string SpeechSince(long since) => _speech.Render(since, out _);

		// Enabled by the env var or a marker file the dev launcher drops. The marker
		// works however the game is launched: a Steam launch spawns a process that
		// does not inherit the env var.
		private static bool DevEnabled(out string how) {
			how = null;
			if (Environment.GetEnvironmentVariable(EnableEnv) == "1") {
				how = "env";
				return true;
			}
			if (File.Exists(Path.Combine(Mod.DataDir, MarkerFile))) {
				how = "marker";
				return true;
			}
			return false;
		}

		/// <summary>Stand up the server if enabled; otherwise stay inert.</summary>
		public void Start(HarmonyLib.Harmony harmony) {
			if (!DevEnabled(out string how)) return;

			// Keep the player loop running while the window is not focused: the
			// tester drives the game from another process.
			UnityEngine.Application.runInBackground = true;

			_port = DefaultPort;
			string p = Environment.GetEnvironmentVariable(PortEnv);
			if (!string.IsNullOrEmpty(p)) int.TryParse(p, out _port);

			UnityEngine.Application.logMessageReceivedThreaded += OnLog;
			CrashGuard.Install(harmony);
			try {
				_http = new DevHttpServer(_port, HandleRequest);
				_http.Start();
				Enabled = true;
				HoldAudio(); // before the first frame, if FMOD is already up
				Log.Info($"Dev server on http://127.0.0.1:{_port} (gate: {how})");
			} catch (Exception e) {
				// Dev-only infrastructure: the player's session is unaffected, the
				// launcher's health poll reports the outage.
				Log.Warn($"Dev server failed to start: {e}");
			}
		}

		private void OnLog(string message, string stackTrace, UnityEngine.LogType type) {
			bool bad = type == UnityEngine.LogType.Error || type == UnityEngine.LogType.Exception || type == UnityEngine.LogType.Assert;
			string line = "[" + type + "] " + message;
			if (bad && !string.IsNullOrEmpty(stackTrace))
				line += "\n    " + stackTrace.TrimEnd().Replace("\n", "\n    ");
			_log.Add(line);
			if (bad) _errors.Add(line);
		}

		/// <summary>Run queued main-thread jobs and frame waits. Called once per frame by the host Ticker.</summary>
		public void Pump() {
			if (!Enabled) return;
			UnityEngine.Application.runInBackground = true; // cheap insurance against a reset
			_frame++;
			Interlocked.Exchange(ref _lastPumpTicks, System.DateTime.UtcNow.Ticks);
			_focused = UnityEngine.Application.isFocused;
			// Key injection patches GetKeyDown and GetKey only, so anyKeyDown is the hardware.
			if (_driverQuiet && UnityEngine.Input.anyKeyDown) _driverQuiet = false;
			HoldAudio();

			// Only the jobs queued before this frame run now; one queued during the
			// pump waits for the next frame, which lets a route let one frame pass
			// between two steps (key injection relies on it).
			int pending = _jobs.Count;
			while (pending-- > 0 && _jobs.TryDequeue(out Job job)) {
				if (Interlocked.CompareExchange(ref job.State, 1, 0) != 0) continue; // abandoned
				try {
					job.Result = job.Work() ?? "";
				} catch (Exception e) {
					job.Result = "[host error] " + e + "\n";
				}
				job.Done.Set();
			}

			for (int i = _waits.Count - 1; i >= 0; i--) {
				var w = _waits[i];
				w.Frames++;
				try {
					w.Satisfied = _evaluator.RunPredicate(w.Predicate, out bool aborted);
					if (aborted) w.Error = "the expression ran too long and was interrupted";
				} catch (Exception e) {
					w.Error = e.GetBaseException().Message;
				}
				if (w.Satisfied || w.Error != null || System.DateTime.UtcNow >= w.Deadline) {
					_waits.RemoveAt(i);
					w.Done.Set();
				}
			}

			if (_quit) UnityEngine.Application.Quit();
		}

		private static Dictionary<string, string> ParseQuery(string query) {
			var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			if (string.IsNullOrEmpty(query)) return map;
			foreach (string kv in query.Split('&')) {
				if (kv.Length == 0) continue;
				int eq = kv.IndexOf('=');
				string k = eq < 0 ? kv : kv.Substring(0, eq);
				string v = eq < 0 ? "" : kv.Substring(eq + 1);
				map[Uri.UnescapeDataString(k)] = Uri.UnescapeDataString(v.Replace('+', ' '));
			}
			return map;
		}

		/// <summary>Parse a route's query string into a map, for module routes.</summary>
		public static Dictionary<string, string> Query(string query) => ParseQuery(query);

		private static long QueryLong(Dictionary<string, string> q, string name, long fallback) =>
			q.TryGetValue(name, out string v) && long.TryParse(v, out long n) ? n : fallback;

		// Runs on an HTTP thread.
		private string HandleRequest(string method, string path, string body) {
			string route = path;
			string query = "";
			int qi = path.IndexOf('?');
			if (qi >= 0) {
				route = path.Substring(0, qi);
				query = path.Substring(qi + 1);
			}
			var q = ParseQuery(query);

			if (route == "/health" || route == "/") return Health();

			if (route == "/speech" && method == "GET") {
				long since = QueryLong(q, "since", 0);
				long wait = QueryLong(q, "wait", 0);
				if (wait > 0) _speech.WaitFor(since, (int)wait);
				string lines = _speech.Render(since, out long next);
				return "cursor: " + next + "\n" + lines;
			}

			if (route == "/log" && method == "GET") {
				q.TryGetValue("grep", out string grep);
				q.TryGetValue("level", out string level);
				var ring = level == "error" ? _errors : _log;
				string lines = ring.Render(QueryLong(q, "since", 0), out long next, string.IsNullOrEmpty(grep) ? null : grep);
				return "cursor: " + next + "\n" + lines;
			}

			if (route == "/module" && method == "GET") return ModuleLoader.Describe();

			// Everything below drives the game: stay silent for the player.
			if (route != "/mute") _driverQuiet = true;

			if (route == "/eval" && method == "POST") {
				if (string.IsNullOrWhiteSpace(body)) return "[empty] POST C# source as the request body\n";
				long cursor = _speech.Next;
				string result = Eval(body, (int)QueryLong(q, "timeout", 20000));
				return result + SpokenSince(cursor, (int)QueryLong(q, "settle", 100));
			}

			if (route == "/wait" && method == "POST") return Wait(body, (int)QueryLong(q, "timeout", 10000));

			if (route == "/screenshot" && method == "GET") {
				q.TryGetValue("path", out string shotPath);
				return Screenshot(shotPath);
			}

			if (route == "/reload" && method == "POST")
				return OnMain(() => {
					string result = ModuleLoader.Reload();
					_evaluator.Reset(); // the next eval binds against the fresh generation
					return result;
				}, 60);

			if (route == "/mute" && method == "POST") {
				string b = (body ?? "").Trim().ToLowerInvariant();
				if (b == "on") _driverQuiet = true;
				else if (b == "off") _driverQuiet = false;
				else if (b != "") return "[bad request] body: on | off (empty reports)\n";
				// On the main thread, so that the reply is what the audio flags say after the change.
				return OnMain(() => {
					HoldAudio();
					return "speech muted: " + (_driverQuiet ? "yes" : "no") + "\n"
						+ "audio muted: " + _audioMuted + "\n";
				});
			}

			if (route == "/quit" && method == "POST") {
				_quit = true;
				return "quitting\n";
			}

			Func<string, string, string, string> moduleHandler;
			lock (_routeLock) _moduleRoutes.TryGetValue(route, out moduleHandler);
			if (moduleHandler != null) return moduleHandler(method, body, query);

			var sb = new StringBuilder("[404] " + method + " " + route + "\nhost routes: /health /eval /wait /speech /log /screenshot /reload /module /mute /quit\nmodule routes:");
			lock (_routeLock)
				foreach (string r in _moduleRoutes.Keys) sb.Append(' ').Append(r);
			return sb.Append('\n').ToString();
		}

		/// <summary>Run an eval on the main thread with a watchdog: code that is still
		/// running after <paramref name="timeoutMs"/> is interrupted, so a loop that
		/// never ends cannot freeze the game for good.</summary>
		private string Eval(string body, int timeoutMs) {
			var job = new Job { Work = () => _evaluator.Eval(body) };
			_jobs.Enqueue(job);
			var waited = System.Diagnostics.Stopwatch.StartNew();
			bool interrupted = false;
			long interruptedAt = 0;
			while (!job.Done.Wait(100)) {
				if (Volatile.Read(ref job.State) == 0) {
					// Not started: the main thread is busy elsewhere (loading). Cancel after 30 seconds.
					if (waited.ElapsedMilliseconds > 30000 && Interlocked.CompareExchange(ref job.State, 2, 0) == 0)
						return "[timeout] the main thread did not run the eval within 30s (loading, or frozen?). It was cancelled; retry.\n";
					continue;
				}
				if (!interrupted && _evaluator.RunningMs > timeoutMs) {
					interrupted = _evaluator.Interrupt();
					interruptedAt = waited.ElapsedMilliseconds;
				} else if (interrupted && waited.ElapsedMilliseconds - interruptedAt > 10000) {
					// The abort did not land: the code is stuck somewhere it cannot be interrupted.
					return "[hung] the eval ran past " + timeoutMs + " ms and could not be interrupted. The game's main thread is stuck: stop and relaunch.\n";
				}
			}
			job.Done.Dispose();
			return job.Result;
		}

		// The game's audio follows the speech mute: silent while the driver has
		// the game, back the frame the player presses a key or clicks.
		private void HoldAudio() {
			_audio.Tick(_driverQuiet);
			_audioMuted = _audio.Describe();
		}

		private string Health() {
			long last = Interlocked.Read(ref _lastPumpTicks);
			double ago = last == 0 ? -1 : (System.DateTime.UtcNow.Ticks - last) / 10000.0;
			return "ok\n"
				+ "version: " + Mod.Version + "\n"
				+ "mod folder: " + Mod.ModDir + "\n"
				+ "frame: " + _frame + "\n"
				+ "last frame ms ago: " + (ago < 0 ? "never" : ago.ToString("0")) + "\n"
				+ "window focused: " + (_focused ? "yes" : "no") + "\n"
				+ "module: " + (ModuleLoader.CurrentAssembly != null ? "gen " + ModuleLoader.Generation + " " + ModuleLoader.CurrentAssembly.GetName().Name : "none") + "\n"
				+ "speech muted: " + (_driverQuiet ? "yes" : "no") + "\n"
				+ "audio muted: " + _audioMuted + "\n"
				+ "crash dialog: " + (Mod.CrashDialogUp ? "up" : "not up") + ", host speech: " + CrashDialog.HostSpeech.Describe() + "\n"
				+ "crash guard: "+ (CrashGuard.Installed ? "on, errors do not end the session" : "off") + "\n"
				+ "errors logged: " + _errors.Next + " (GET /log?level=error)\n"
				+ "eval assemblies: " + _evaluator.Compiles + " (never unloaded; restart the game when this reaches tens of thousands)\n"
				+ "evals interrupted: " + _evaluator.Aborts + "\n"
				+ "speech cursor: " + _speech.Next + "\n"
				+ "log cursor: " + _log.Next + "\n";
		}

		/// <summary>The lines spoken since <paramref name="cursor"/>, after waiting for
		/// speech to go quiet for <paramref name="settleMs"/>. Appended to replies, so
		/// one request both acts and listens.</summary>
		public string SpokenSince(long cursor, int settleMs) {
			if (settleMs > 0) {
				// Wait until no new line has arrived for settleMs, but never longer than 5 seconds.
				var total = System.Diagnostics.Stopwatch.StartNew();
				long seen = _speech.Next;
				while (total.ElapsedMilliseconds < 5000) {
					_speech.WaitFor(seen, settleMs);
					long now = _speech.Next;
					if (now == seen) break;
					seen = now;
				}
			}
			string lines = _speech.Render(cursor, out _);
			return lines.Length == 0 ? "spoken: nothing\n" : "spoken:\n" + lines;
		}

		private string Wait(string body, int timeoutMs) {
			if (string.IsNullOrWhiteSpace(body)) return "[empty] POST a C# bool expression as the request body\n";
			var job = new WaitJob { Deadline = System.DateTime.UtcNow.AddMilliseconds(timeoutMs) };
			string compileError = OnMain(() => {
				job.Predicate = _evaluator.CompilePredicate(body, out string error);
				if (job.Predicate == null) return error ?? "did not compile";
				_waits.Add(job);
				return "";
			});
			if (compileError.Length > 0) return "[compile] " + compileError + "\n";
			if (!job.Done.Wait(timeoutMs + 5000)) {
				// Past its deadline and not released: either frames stopped, or the expression itself never returns.
				if (_evaluator.RunningMs > 5000) _evaluator.Interrupt();
				if (!job.Done.Wait(25000)) return "[timeout] the main thread stopped running frames\n";
			}
			job.Done.Dispose();
			if (job.Error != null) return "[exception] " + job.Error + "\n";
			return "satisfied: " + (job.Satisfied ? "yes" : "no") + "\nframes: " + job.Frames + "\nelapsed ms: " + job.Timer.ElapsedMilliseconds + "\n";
		}

		// ScreenCapture writes over the next frames: ask on the main thread, then
		// wait here for the file to appear and its size to settle.
		private string Screenshot(string path) {
			if (string.IsNullOrEmpty(path)) path = Path.Combine(Path.GetTempPath(), "oniaccess_shot.png");
			string asked = OnMain(() => {
				if (File.Exists(path)) File.Delete(path);
				UnityEngine.ScreenCapture.CaptureScreenshot(path);
				return "requested";
			});
			if (asked != "requested") return asked;

			var timer = System.Diagnostics.Stopwatch.StartNew();
			while (timer.Elapsed.TotalSeconds < 8) {
				if (File.Exists(path)) {
					long size = new FileInfo(path).Length;
					if (size > 0) {
						Thread.Sleep(60);
						if (new FileInfo(path).Length == size) return path + "\n";
					}
				}
				Thread.Sleep(50);
			}
			return "[timeout] screenshot not written within 8s\n";
		}
	}
}
#endif
