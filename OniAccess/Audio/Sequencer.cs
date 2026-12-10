using System.Collections.Generic;
using FMOD;
using FMODUnity;
using UnityEngine;

namespace OniAccess.Audio {
	/// <summary>
	/// Plays a short sequence of sounds on the game's FMOD core system: a
	/// sound, a wait, a stop, in order. The first steps run at once; after a
	/// wait the rest run on a later frame, from <see cref="Tick"/>. A wait
	/// counts real time from the moment it is reached, as Unity's
	/// <c>WaitForSecondsRealtime</c> did for 1.8.2's coroutines, so the
	/// spacing of the tones is the same.
	///
	/// Starting a new sequence cancels the one running: its waiting steps are
	/// dropped and the channels it started are stopped. A sequence that has
	/// run to its end lets its sounds ring out and forgets their channels,
	/// unless it <see cref="Holds"/> them until the next start.
	///
	/// No allocation per sequence: the steps and channels live in arrays kept
	/// from one sequence to the next.
	/// </summary>
	internal sealed class Sequencer {
		private enum Kind: byte { Play, Wait, Stop }

		private struct Step {
			public Kind Kind;
			public Sound Sound;
			public string Name;
			public float Volume, Pan, Pitch, Seconds;
		}

		private readonly string _name;
		private Step[] _steps = new Step[16];
		private int _count, _next;
		private bool _started, _running, _waiting;
		private float _resumeAt;
		private readonly List<Channel> _channels = new List<Channel>(8);

		/// <summary>Whether the channels of a finished sequence are kept, so the
		/// next start stops them (a one-shot that a second one replaces).</summary>
		public bool Holds { get; set; }

		public Sequencer(string name) {
			_name = name;
		}

		/// <summary>Stop what is playing and drop what is waiting. The first
		/// step added after a start does this itself: the steps added then make
		/// a new sequence.</summary>
		public void Cancel() {
			_started = false;
			_running = false;
			_waiting = false;
			_count = 0;
			_next = 0;
			StopChannels();
		}

		public void Play(Sound sound, string name, float volume, float pan = 0f, float pitch = 1f) =>
			Add(new Step { Kind = Kind.Play, Sound = sound, Name = name, Volume = volume, Pan = pan, Pitch = pitch });

		public void Wait(float seconds) => Add(new Step { Kind = Kind.Wait, Seconds = seconds });

		/// <summary>
		/// A direction sound: each tone for its 55 ms, stopped, then 10 ms of
		/// silence before the next. <paramref name="volume"/> is the setting's;
		/// each step's own volume is a fraction of it.
		/// </summary>
		public void Tones(Sound[] tones, ToneStep[] steps, float volume) {
			for (int i = 0; i < steps.Length; i++) {
				if (i > 0) Wait(DirectionTones.GapSeconds);
				var step = steps[i];
				Play(tones[step.Tone], DirectionTones.Name(step.Tone), volume * step.Volume, step.Pan);
				Wait(DirectionTones.SegmentSeconds);
				Stop();
			}
		}

		/// <summary>A step that stops every sound this sequence has started so far.</summary>
		public void Stop() => Add(new Step { Kind = Kind.Stop });

		/// <summary>Run the steps added since <see cref="Cancel"/>, as far as the first wait.</summary>
		public void Start() {
			_started = true;
			_next = 0;
			_waiting = false;
			_running = _count > 0;
			if (_running) Run();
		}

		public void Tick() {
			if (_running) Run();
		}

		private void Add(Step step) {
			if (_started) Cancel();
			if (_count == _steps.Length) System.Array.Resize(ref _steps, _count * 2);
			_steps[_count++] = step;
		}

		private void Run() {
			while (_next < _count) {
				ref var step = ref _steps[_next];
				switch (step.Kind) {
					case Kind.Wait:
						float now = Time.realtimeSinceStartup;
						if (!_waiting) {
							_waiting = true;
							_resumeAt = now + step.Seconds;
							return;
						}
						if (now < _resumeAt) return;
						_waiting = false;
						break;
					case Kind.Stop:
						StopChannels();
						break;
					default:
						PlayNow(ref step);
						break;
				}
				_next++;
			}
			_running = false;
			if (!Holds) _channels.Clear();
		}

		private void PlayNow(ref Step step) {
			// Started paused and set before it is heard, so its first samples are
			// at the right volume, place and pitch.
			var result = RuntimeManager.CoreSystem.playSound(step.Sound, default(ChannelGroup), true, out var channel);
			if (result != RESULT.OK) {
				// The player misses this one sound; the next landing tries again.
				Util.Log.Warn($"Audio {_name}: FMOD playSound failed for '{step.Name}': {result}");
				return;
			}
			channel.setVolume(step.Volume);
			channel.setPan(step.Pan);
			if (step.Pitch != 1f) channel.setPitch(step.Pitch);
			channel.setPaused(false);
			_channels.Add(channel);
			AudioTrace.Write($"{_name}: {step.Name}, volume {step.Volume:0.00}, pan {step.Pan:0.00}");
		}

		private void StopChannels() {
			// A channel whose sound has ended has been reused or freed by FMOD;
			// stopping it again is harmless (it answers an invalid handle).
			for (int i = 0; i < _channels.Count; i++) _channels[i].stop();
			_channels.Clear();
		}
	}
}
