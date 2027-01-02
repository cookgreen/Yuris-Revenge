using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
using OpenRA.Graphics;
using OpenRA.Mods.Common.FileSystem;
using OpenRA.Mods.Common.Server;
using OpenRA.Mods.Common.Traits;
using OpenRA.Mods.YR.Traits.SupportPowers;
using OpenRA.Network;
using OpenRA.Primitives;
using OpenRA.Server;
using OpenRA.Traits;
using OpenRA.Widgets;

namespace OpenRA.Mods.YR.UtilityCommands
{
	// No original art required. Exercise the same map cache and server traits as a skirmish.
	public sealed class CheckStartup : IUtilityCommand
	{
		string IUtilityCommand.Name => "--yr-check-startup";
		bool IUtilityCommand.ValidateArguments(string[] args) =>
			args.Length == 1 || (args.Length == 2 && args[1] == "--content");

		[Desc("[--content]", "Check YR lobby and build paths. Add --content to verify installed packages and load cursors.")]
		void IUtilityCommand.Run(Utility utility, string[] args)
		{
			var data = Game.ModData = utility.ModData;
			if (args.Length == 2 && !CheckContent(data))
			{
				Environment.ExitCode = 1;
				return;
			}

			CheckLayoutDimensions(data);
			ChromeMetrics.Initialize(data);
			ChromeProvider.Initialize(data);
			CheckChromeRegions();
			Console.WriteLine($"Loaded {ChromeProvider.Collections.Count} chrome collections.");

			data.MapCache.LoadPreviewImages = false;
			data.MapCache.LoadMaps();
			foreach (var m in data.MapCache.Where(m => m.Class == MapClassification.System && m.Status != MapStatus.Available))
				throw new InvalidDataException($"Unavailable: {m.PackageName} ({m.Title})");

			var maps = data.MapCache.Where(m => m.Status == MapStatus.Available &&
				m.Class == MapClassification.System).ToArray();
			var arena = maps.Single(m => m.Title == "Arena" && m.Visibility.HasFlag(MapVisibility.Lobby));
			Console.WriteLine($"Indexed {maps.Length} system maps. Arena has {arena.SpawnPoints.Length} spawns.");
			if (!maps.Any(m => m.Visibility.HasFlag(MapVisibility.Shellmap)))
				throw new InvalidDataException("No shellmap is available.");

			var settings = new ServerSettings
			{
				Name = "YR startup test",
				Map = arena.Uid,
				AdvertiseOnline = false,
				QueryMapRepository = false,
				EnableGeoIP = false,
				EnableSingleplayer = true,
				ListenPort = 0
			};

			var server = new Server.Server(new List<IPEndPoint> { new IPEndPoint(IPAddress.Loopback, 0) },
				settings, data, ServerType.Skirmish);
			try
			{
				var lobby = server.LobbyInfo;
				if (!SpinWait.SpinUntil(() =>
				{
					lock (lobby)
						return lobby.GlobalSettings.Map != null && lobby.Slots.Count > 0;
				}, TimeSpan.FromSeconds(20)))
					throw new TimeoutException("Skirmish lobby did not initialize.");

				lock (lobby)
				{
					var gs = lobby.GlobalSettings;
					var color = LobbyCommands.SanitizePlayerColor(server, Color.FromArgb(210, 48, 48), 0);
					Console.WriteLine($"Player color validated: {color}");
					if (gs.Map != arena.Uid || !gs.MapStatus.HasFlag(Session.MapStatus.Playable) ||
						lobby.Slots.Count != arena.PlayerCount || arena.SpawnPoints.Length < arena.PlayerCount ||
						gs.OptionOrDefault("startingunits", "") != "none")
						throw new InvalidDataException("Invalid Arena lobby settings.");

					Console.WriteLine($"Arena skirmish ready: {lobby.Slots.Count} slots, {gs.LobbyOptions.Count} options.");
				}

				var rules = arena.LoadRuleset();
				CheckStarts(rules);
				CheckSkirmishBot(rules);
			}
			finally
			{
				server.Shutdown();
			}
		}

		// Unknown size variables silently evaluate to zero and can put the entire sidebar off-screen.
		static void CheckLayoutDimensions(ModData data)
		{
			var legacy = new Regex(@"^\s*(?:X|Y|Width|Height):[^#]*\b(?:PARENT|WINDOW)_(?:RIGHT|BOTTOM)\b");
			foreach (var path in data.Manifest.ChromeLayout)
			{
				using var reader = new StreamReader(data.ModFiles.Open(path));
				var line = 0;
				while (reader.ReadLine() is string value)
				{
					line++;
					if (legacy.IsMatch(value))
						throw new InvalidDataException($"{path}:{line} uses a legacy widget dimension: {value.Trim()}");
				}
			}
		}

		static void CheckChromeRegions()
		{
			// GetImage throws for missing keys before the map preview can fall back.
			static void Require(string name, string key)
			{
				if (!ChromeProvider.Collections.TryGetValue(name, out var collection) || !collection.Regions.ContainsKey(key))
					throw new InvalidDataException($"Missing UI sprite {name}/{key}.");
			}

			foreach (var key in new[] { "spawn-claimed", "spawn-unclaimed", "spawn-disabled" })
				Require("lobby-bits", key);

			Require("dropdown-separators", "separator");
			Require("dropdown-decorations", "marker");
			foreach (var side in new[] { "allies", "soviets", "yuris" })
			{
				foreach (var state in new[] { "", "-highlighted" })
				{
					foreach (var key in new[] { "attack-move", "force-move", "force-attack", "guard", "deploy", "scatter", "stop", "queue-orders" })
						Require("command-icons-" + side + state, key);

					foreach (var key in new[] { "attack-anything", "defend", "return-fire", "hold-fire" })
						Require("stance-icons-" + side + state, key);
				}
			}
		}

		static bool CheckContent(ModData data)
		{
			var loader = (ContentInstallerFileSystemLoader)data.FileSystemLoader;
			var ok = true;
			foreach (var name in loader.ContentPackages.Keys.Where(k => !k.StartsWith('~')))
			{
				try
				{
					using var package = data.ModFiles.OpenPackage(name);
					if (package == null)
						throw new InvalidDataException("Unsupported package format.");
				}
				catch (Exception ex)
				{
					var parts = name.Split('|', 2);
					var root = loader.SystemPackages.FirstOrDefault(kv => kv.Value == parts[0]).Key;
					var path = parts.Length == 2 && root != null && root.StartsWith("~^SupportDir|", StringComparison.Ordinal)
						? Path.Combine(Platform.ResolvePath(root[1..]), parts[1]) : name;
					Console.Error.WriteLine($"Cannot load {path} ({ex.Message})");
					ok = false;
				}
			}

			if (!ok)
				return false;

			// Deploying any of the three MCVs opens this sample from audio.bag.
			using (var sound = data.ModFiles.Open("uplace.wav"))
			using (var reader = new BinaryReader(sound))
				if (new string(reader.ReadChars(4)) != "RIFF" || sound.Length < 44)
					throw new InvalidDataException("Invalid deployment sound stream.");

			var provider = new CursorProvider(data);
			if (!provider.HasCursorSequence("default"))
				throw new InvalidDataException("No default cursor.");

			Console.WriteLine($"Loaded {provider.Cursors.Count} cursor sequences.");
			return true;
		}

		static void CheckSkirmishBot(Ruleset rules)
		{
			var player = rules.Actors[SystemActors.Player];
			var builders = player.TraitInfo<BaseBuilderBotModuleInfo>();
			var harvesters = player.TraitInfo<HarvesterBotModuleInfo>();
			var units = player.TraitInfo<UnitBuilderBotModuleInfo>();
			var squads = player.TraitInfo<SquadManagerBotModuleInfo>();
			if (builders.AdditionalMinimumRefineryCount != 0 || !builders.ProductionTypes.Contains("yabrck") ||
				!harvesters.RefineryTypes.Contains("yarefn") || !harvesters.HarvesterTypes.Contains("slav") ||
				!units.UnitsToBuild.TryGetValue("slav", out var share) || share <= 0)
				throw new InvalidDataException("Yuri AI must be able to train a worker with one refinery and a barracks.");

			foreach (var miner in new[] { "slav", "cmin", "harv" })
				if (!squads.ExcludeFromSquadsTypes.Contains(miner))
					throw new InvalidDataException($"Harvester {miner} must not be assigned to attack squads.");

			var mutator = rules.Actors["yagntc"].TraitInfo<TransformActorsPowerInfo>();
			if (mutator.Range <= 0 || !rules.Actors.ContainsKey(mutator.Actor))
				throw new InvalidDataException("Genetic Mutator requires a positive range and a valid replacement actor.");

			var powers = rules.Actors.Values.SelectMany(a => a.TraitInfos<SupportPowerInfo>())
				.Select(p => p.OrderName).ToHashSet(StringComparer.Ordinal);
			var decisions = player.TraitInfo<SupportPowerBotModuleInfo>().Decisions;
			foreach (var decision in decisions)
				if (!powers.Contains(decision.OrderName))
					throw new InvalidDataException($"Unknown AI support power order: {decision.OrderName}");

			Console.WriteLine($"Checked skirmish AI economy and {decisions.Count} support power orders.");
		}

		static void CheckStarts(Ruleset rules)
		{
			var world = rules.Actors[SystemActors.World];
			var starts = world.TraitInfos<StartingUnitsInfo>();
			var factions = world.TraitInfos<FactionInfo>().Where(f => f.Selectable && f.RandomFactionMembers.Count == 0).ToArray();
			var paths = new Dictionary<string, string[]>
			{
				{ "Allies", new[] { "amcv", "gacnst", "gapowr", "gapile", "garefn", "gaweap", "e1", "mtnk" } },
				{ "Soviets", new[] { "smcv", "nacnst", "napowr", "nahand", "narefn", "naweap", "e2", "htnk" } },
				{ "Yuris", new[] { "pcv", "yacnst", "yapowr", "yabrck", "yarefn", "slav", "yaweap", "init", "ltnk" } }
			};

			if (factions.Length != 10 || !paths.Keys.All(side => factions.Any(f => f.Side == side)))
				throw new InvalidDataException("Expected ten playable factions across all three sides.");

			foreach (var path in paths.Values)
			{
				foreach (var id in path)
				{
					var required = rules.Actors[id].TraitInfo<MustBeDestroyedInfo>().RequiredForShortGame;
					if (required != (id == path[0] || rules.Actors[id].HasTraitInfo<BuildingInfo>()))
						throw new InvalidDataException($"Incorrect short-game victory requirement for {id}.");
				}
			}

			var queues = rules.Actors[SystemActors.Player].TraitInfos<ProductionQueueInfo>().Select(q => q.Type).ToHashSet();
			foreach (var faction in factions)
			{
				var path = paths[faction.Side];
				foreach (var level in new[] { "none", "light", "medium", "heavy" })
				{
					var start = starts.Single(s => s.Class == level && s.Factions.Contains(faction.InternalName));
					if (start.BaseActor != path[0] || !start.SupportActors.All(a => rules.Actors.ContainsKey(a)))
						throw new InvalidDataException($"Invalid {level} start for {faction.InternalName}.");
				}

				if (rules.Actors[path[0]].TraitInfo<TransformsInfo>().IntoActor != path[1])
					throw new InvalidDataException($"{path[0]} cannot deploy into {path[1]}.");

				var available = new HashSet<string>();
				var producers = new HashSet<string>();
				foreach (var id in path.Skip(1))
				{
					var actor = rules.Actors[id];
					if (id != path[1])
					{
						var build = actor.TraitInfo<BuildableInfo>();
						if (!build.Queue.Any(q => queues.Contains(q) && producers.Contains(q)))
							throw new InvalidDataException($"{id} has no available production queue.");

						foreach (var requirement in build.Prerequisites)
						{
							var key = requirement.TrimStart('~');
							if (available.Contains(key.TrimStart('!')) == key.StartsWith('!'))
								throw new InvalidDataException($"{id} needs {requirement} for {faction.InternalName}.");
						}
					}

					foreach (var p in actor.TraitInfos<ProvidesPrerequisiteInfo>())
						if (p.Factions.Count == 0 || p.Factions.Contains(faction.InternalName))
							available.Add(p.Prerequisite ?? id);
					foreach (var producer in actor.TraitInfos<ProductionInfo>())
						producers.UnionWith(producer.Produces);
				}

				// Yuri trains workers manually. The other refineries supply a free miner.
				var refinery = rules.Actors[path[4]];
				var miner = faction.Side == "Yuris" ? "slav" : refinery.TraitInfo<FreeActorInfo>().Actor;
				var worker = rules.Actors[miner];
				if (!worker.HasTraitInfo<DockClientManagerInfo>() || !worker.HasTraitInfo<StoresResourcesInfo>() ||
					!worker.TraitInfo<HarvesterInfo>().Type.Overlaps(refinery.TraitInfo<DockHostInfo>().Type))
					throw new InvalidDataException($"{miner} cannot unload at {path[4]}.");

				Console.WriteLine($"{faction.InternalName}: four starts, {string.Join(" -> ", path)}");
			}
		}
	}
}
