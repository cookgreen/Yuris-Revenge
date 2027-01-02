using System;
using System.Linq;
using OpenRA.Traits;
using OpenRA.Mods.Common.Traits;

namespace OpenRA.Mods.YR
{
	public class YrLocalProbeInfo : TraitInfo<YrLocalProbe> { }
	public class YrLocalProbe : ITick
	{
		static void Inspect(OpenRA.Widgets.Widget widget, int depth = 0)
		{
			if (depth < 5 || widget.Id == "SIDEBAR_BACKGROUND_TOP" || widget.Id == "PRODUCTION_PALETTE" || widget.Id == "MAIN_MENU")
				Console.WriteLine($"UI{depth} {widget.Id} visible={widget.IsVisible()} children={widget.Children.Count} bounds={widget.RenderBounds}");
			foreach (var child in widget.Children)
				Inspect(child, depth + 1);
		}

		int last = -100;
		int stage;
		public void Tick(Actor self)
		{
			var w = self.World;
			int t = w.WorldTick;
			if (t == 12 || t == 120) Inspect(OpenRA.Widgets.Ui.Root);
			if (t == 25 || t == 140 || t == 600) Game.TakeScreenshot();
			if (t == 5 || t % 100 == 0) Console.WriteLine($"LOCAL {w.Type} tick {t}");
			if (w.Type != WorldType.Regular)
			{
				if (t > 185) Game.Exit();
				return;
			}

			var p = w.LocalPlayer;
			if (p == null || t < 10 || t % 5 != 0) return;
			var a = w.Actors.Where(b => b.Owner == p && b.IsInWorld && !b.IsDead).ToArray();
			if (t == 10 || t % 100 == 0) Console.WriteLine($"OWNED {t} {string.Join(",", a.Select(b => b.Info.Name))}");
			if (t >= 5200) { Game.Exit(); return; }
			if (t - last < 15) return;
			if (t % 50 == 0)
			{
				var wallet = p.PlayerActor.Trait<PlayerResources>();
				Console.WriteLine($"Cash {wallet.Cash} resources {wallet.Resources}");
				foreach (var miner in a.Where(b => b.Info.Name == "slav" || b.Info.Name == "cmin" || b.Info.Name == "harv"))
					Console.WriteLine($"Miner {miner.Location} {miner.CurrentActivity} load {miner.Trait<Harvester>().Fullness}");
			}
			var mcv = a.FirstOrDefault(b => b.Info.Name == "pcv" || b.Info.Name == "amcv" || b.Info.Name == "smcv");
			if (mcv != null)
			{
				mcv.Trait<Transforms>().DeployTransform(false);
				Console.WriteLine("Deploy " + mcv.Info.Name);
				last = t;
				return;
			}
			var yard = a.FirstOrDefault(b => b.Info.Name.EndsWith("cnst", StringComparison.Ordinal));
			if (yard == null) return;
			var path = yard.Info.Name == "yacnst" ? new[] { "yapowr", "yabrck", "yarefn", "init", "slav", "yaweap", "ltnk" } :
				yard.Info.Name == "gacnst" ? new[] { "gapowr", "gapile", "garefn", "e1", "gaweap", "mtnk" } :
				new[] { "napowr", "nahand", "narefn", "e2", "naweap", "htnk" };
			if (stage == path.Length)
			{
				Console.WriteLine($"PRODUCTION COMPLETE {t}"); Game.Exit(); return;
			}
			var id = path[stage];
			if (a.Any(b => b.Info.Name == id))
			{
				stage++;
				Console.WriteLine($"Built {id} tick {t}");
				Game.TakeScreenshot();
				last = t;
				return;
			}
			var player = p.PlayerActor;
			var info = w.Map.Rules.Actors[id];
			var q = player.TraitsImplementing<ProductionQueue>().FirstOrDefault(b => b.BuildableItems().Any(z => z.Name == id));
			if (q == null) return;
			if (q.CurrentItem() == null)
			{
				w.IssueOrder(Order.StartProduction(player, id, 1)); last = t;
				Console.WriteLine($"Queued {id} tick {t}");
				return;
			}
			if (!q.CurrentItem().Done || !info.HasTraitInfo<BuildingInfo>()) return;
			var bi = info.TraitInfo<BuildingInfo>();
			for (int r = 3; r < 10; r++)
				for (int i = -r; i <= r; i++)
					for (int j = -r; j <= r; j++)
					{
						var c = yard.Location + new CVec(i,j);
						if (!w.CanPlaceBuilding(c, info, bi, null) || !bi.IsCloseEnoughToBase(w, p, info, c)) continue;
						w.IssueOrder(new Order("PlaceBuilding", player, Target.FromCell(w, c), false) { TargetString = id, ExtraData = player.ActorID });
						last = t;
						Console.WriteLine($"Place {id} at {c} tick {t}");
						return;
					}
		}
	}
}
