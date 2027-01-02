using System;
using System.Linq;
using OpenRA.Traits;
using OpenRA.Mods.Common.Traits;

namespace OpenRA.Mods.YR
{
	public class YrBotProbeInfo : TraitInfo<YrBotProbe> { }
	public class YrBotProbe : ITick
	{
		public void Tick(Actor self)
		{
			var w = self.World;
			var t = w.WorldTick;
			if (t == 150 && w.LocalPlayer != null)
			{
				var a = w.LocalPlayer.PlayerActor;
				foreach (var power in a.Trait<SupportPowerManager>().Powers.Values.Where(x => x.Ready))
				{
					Console.WriteLine($"POWER {power.Key}");
					w.IssueOrder(new Order(power.Key, a, Target.FromCell(w, power.Key == "Psychicdominator" ? new CPos(80, 4) : new CPos(45, 2)), false));
				}
			}
			if (t == 2 || t == 250)
			{
				foreach (var a in w.Actors.Where(x => x.Info.Name == "engineer" || x.Info.Name == "gacnst" || x.Info.Name == "mtnk"))
					Console.WriteLine($"CHECK {t} {a.Info.Name} {a.Location} {a.Owner.InternalName} health={a.TraitOrDefault<IHealth>()?.HP}");
			}
			if (t % 250 != 0 && t != 2) return;
			if (t == 250 || t == 3000 || t == 15000) Console.WriteLine($"PROGRESS {t} clouds={w.Actors.Count(x=>x.Info.Name == "viruscloud")}");
			foreach (var p in w.Players.Where(p => p.IsBot))
			{
				var a = w.Actors.Where(b => b.Owner == p && b.IsInWorld && !b.IsDead).ToArray();
				var r = p.PlayerActor.Trait<PlayerResources>();
				var s = p.PlayerActor.Trait<PlayerStatistics>();
				var q = p.PlayerActor.TraitsImplementing<ProductionQueue>().Select(b => b.CurrentItem()?.Item).Where(b => b != null);
				Console.WriteLine($"BOT {t} {p.InternalName} funds={r.Cash+r.Resources} earned={r.Earned} spent={r.Spent} kills={s.UnitsKilled}+{s.BuildingsKilled} queue={string.Join(",",q)} actors={string.Join(",",a.GroupBy(b=>b.Info.Name).Select(g=>g.Key+"*"+g.Count()))}");
			}

			if (t >= 15000) Game.Exit();
		}
	}

	public class YrHitProbeInfo : TraitInfo<YrHitProbe> { }
	public class YrHitProbe : INotifyDamage
	{
		bool hit;
		void INotifyDamage.Damaged(Actor self, AttackInfo e)
		{
			if (hit || e.Attacker == null || e.Damage.Value <= 0 || e.Attacker.Owner == self.Owner) return;
			hit = true;
			Console.WriteLine($"HIT {self.World.WorldTick} {e.Attacker.Owner.InternalName} {e.Attacker.Info.Name} -> {self.Owner.InternalName} {self.Info.Name} {e.Damage.Value}");
		}
	}
}
