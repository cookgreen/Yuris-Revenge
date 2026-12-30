using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using OpenRA.Graphics;
using OpenRA.Mods.Common.Traits;
using OpenRA.Network;
using OpenRA.Primitives;
using OpenRA.Mods.Common.Server;
using OpenRA.Server;
using OpenRA.Traits;
using OpenRA.Widgets;

namespace OpenRA.Mods.YR.UtilityCommands
{
	// No original art required. Exercise the same map cache and server traits as a skirmish.
	public sealed class CheckStartup : IUtilityCommand
	{
		string IUtilityCommand.Name => "--yr-check-startup";
		bool IUtilityCommand.ValidateArguments(string[] args) => args.Length == 1;

		[Desc("Check YR chrome, skirmish lobby and starting build paths without loading artwork.")]
		void IUtilityCommand.Run(Utility utility, string[] args)
		{
			var data = Game.ModData = utility.ModData;
			ChromeMetrics.Initialize(data);
			ChromeProvider.Initialize(data);
			Console.WriteLine($"Loaded {ChromeProvider.Collections.Count} chrome collections.");

			data.MapCache.LoadPreviewImages = false;
			data.MapCache.LoadMaps();
			foreach (var m in data.MapCache.Where(m => m.Class == MapClassification.System && m.Status != MapStatus.Available))
				Console.WriteLine($"Unavailable: {m.PackageName} ({m.Title})");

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

				CheckStarts(arena.LoadRuleset());
			}
			finally
			{
				server.Shutdown();
			}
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
				{ "Yuris", new[] { "pcv", "yacnst", "yapowr", "yabrck", "yarefn", "yaweap", "init", "ltnk" } }
			};

			if (!paths.Keys.All(side => factions.Any(f => f.Side == side)))
				throw new InvalidDataException("Missing a playable side.");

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

				var queues = rules.Actors[SystemActors.Player].TraitInfos<ProductionQueueInfo>().Select(q => q.Type).ToHashSet();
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

				Console.WriteLine($"{faction.InternalName}: four starts, {string.Join(" -> ", path)}");
			}
		}
	}
}
