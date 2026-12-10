using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using OniAccess.Screens;
using OniAccess.Screens.Details;
using OniAccess.UI.Graph;
using UnityEngine;
using Xunit;

namespace OniAccess.Tests.Details {
	/// <summary>
	/// The registry of side screen sections against the game's own assembly:
	/// every side screen class the game has is read by a section, read by
	/// another tab, declared never shown with its reason, or listed as owed by a
	/// thread of the rewrite. A class a game update adds fails here.
	/// </summary>
	public class SideScreenRegistrationTests: IDisposable {
		public SideScreenRegistrationTests() {
			Clear();
			SideScreenCatalog.RegisterAll();
		}

		public void Dispose() => Clear();

		private static void Clear() {
			SideScreens.Reset();
			SecondaryScreens.Reset();
			ScreenManager.Reset();
		}

		// The classes come from the game, not from a list kept here.
		private static List<Type> GameSideScreenClasses() {
			Type[] types;
			try {
				types = typeof(SideScreenContent).Assembly.GetTypes();
			} catch (ReflectionTypeLoadException e) {
				// Types whose dependencies are not on the test's path are null here.
				types = e.Types.Where(t => t != null).ToArray();
			}
			return types.Where(t => typeof(SideScreenContent).IsAssignableFrom(t) && t != typeof(SideScreenContent))
				.OrderBy(t => t.Name).ToList();
		}

		[Fact]
		public void TheGameHasSideScreenClasses() {
			// Guards the test itself: an empty list would pass everything below.
			Assert.True(GameSideScreenClasses().Count >= 80, "side screen classes found in the game's assembly");
		}

		[Fact]
		public void EveryConcreteSideScreenClassHasALineOfItsOwn() {
			// Its own line, not a base class's: a class a game update derives from
			// a registered one must be looked at too.
			var missing = GameSideScreenClasses()
				.Where(t => !t.IsAbstract && SideScreens.Own(t) == null)
				.Select(t => t.Name).ToList();
			Assert.True(missing.Count == 0, "side screen classes with no section, no other tab, no \"never shown\" reason and no pending line: "
				+ string.Join(", ", missing));
		}

		[Fact]
		public void AnAbstractClassHasNoLine() {
			// A line on an abstract class would be inherited by every class that
			// derives from it and has none, a Workshop mod's included.
			foreach (var type in GameSideScreenClasses().Where(t => t.IsAbstract))
				Assert.Null(SideScreens.Own(type));
		}

		[Fact]
		public void AClassReadByItsBaseUsesTheBaseSection() {
			SideScreens.Reset();
			var receptacle = new ReceptacleProbe();
			SideScreens.Register(receptacle);
			SideScreens.ReadByBase<IncubatorSideScreen>();
			Assert.Equal(SideScreens.Kind.BaseSection, SideScreens.Own(typeof(IncubatorSideScreen)).Kind);
			Assert.True(ReferenceEquals(receptacle, SideScreens.Find(typeof(IncubatorSideScreen)).Section));
			// With no base entry there is nothing to read it.
			SideScreens.Reset();
			SideScreens.ReadByBase<IncubatorSideScreen>();
			Assert.Null(SideScreens.Find(typeof(IncubatorSideScreen)));
		}

		[Fact]
		public void EntriesThatAreNotSectionsSayWhy() {
			foreach (var entry in SideScreens.Entries) {
				if (entry.Kind == SideScreens.Kind.Section) {
					Assert.NotNull(entry.Section);
					Assert.Equal(entry.ScreenType, entry.Section.ScreenType);
				} else {
					Assert.False(string.IsNullOrWhiteSpace(entry.Note), entry.ScreenType.Name + " says why it has no section");
				}
			}
		}

		[Fact]
		public void TheErrandsTabReadsTheTodoSideScreen() {
			Assert.Equal(SideScreens.Kind.OtherTab, SideScreens.Find(typeof(MinionTodoSideScreen)).Kind);
		}

		private sealed class ReceptacleProbe: SideScreenSection<ReceptacleSideScreen> {
			protected override void Build(GraphBuilder b, ReceptacleSideScreen screen, GameObject target) { }
		}

		private sealed class IncubatorProbe: SideScreenSection<IncubatorSideScreen> {
			protected override void Build(GraphBuilder b, IncubatorSideScreen screen, GameObject target) { }
		}

		[Fact]
		public void LookupIsByExactTypeThenTheNearestRegisteredBase() {
			SideScreens.Reset();
			var receptacle = new ReceptacleProbe();
			SideScreens.Register(receptacle);
			// IncubatorSideScreen derives from ReceptacleSideScreen.
			Assert.True(ReferenceEquals(receptacle, SideScreens.Find(typeof(IncubatorSideScreen)).Section));
			Assert.True(ReferenceEquals(receptacle, SideScreens.Find(typeof(ReceptacleSideScreen)).Section));
			Assert.Null(SideScreens.Find(typeof(TimerSideScreen)));

			var incubator = new IncubatorProbe();
			SideScreens.Register(incubator);
			Assert.True(ReferenceEquals(incubator, SideScreens.Find(typeof(IncubatorSideScreen)).Section));
			Assert.True(ReferenceEquals(receptacle, SideScreens.Find(typeof(PlanterSideScreen)).Section));
		}

		[Fact]
		public void AClassCannotHaveTwoEntries() {
			SideScreens.Reset();
			SideScreens.Pending<ReceptacleSideScreen>("S2");
			bool threw = false;
			try {
				SideScreens.Register(new ReceptacleProbe());
			} catch (ArgumentException) {
				threw = true;
			}
			Assert.True(threw, "registering a section for a class still listed as pending is refused");
		}

		// The secondary screens the game opens with DetailsScreen.SetSecondarySideScreen.
		// They are plain KScreens held in prefab fields, so the assembly cannot list them.
		private static readonly Type[] SecondaryScreenClasses = {
			typeof(SelectedRecipeQueueScreen), typeof(OwnablesSecondSideScreen),
			typeof(AssignmentGroupControllerSideScreen), typeof(SelectModuleSideScreen),
		};

		[Fact]
		public void EverySecondaryScreenIsRegisteredOrOwed() {
			foreach (var type in SecondaryScreenClasses)
				Assert.True(SecondaryScreens.IsRegistered(type) || SecondaryScreens.PendingOwner(type) != null,
					type.Name + " has a screen or a pending line");
		}
	}
}
