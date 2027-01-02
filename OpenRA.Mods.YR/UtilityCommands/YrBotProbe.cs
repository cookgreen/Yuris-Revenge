using System;
using System.Linq;
using OpenRA.Traits;
using OpenRA.Widgets;
using OpenRA.Mods.Common.Widgets;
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
			if (t == 2) w.GameOver += () => { Console.WriteLine("RESULT " + string.Join(",", w.Players.Select(p => p.InternalName + ":" + p.WinState))); Game.Exit(); };
			if (t == 55 || t == 180) Game.TakeScreenshot();
			if (w.Type == WorldType.Shellmap)
			{
				if (t == 88 && (Game.Renderer.Resolution.Width == 1280 || Game.Renderer.Resolution.Width == 1440))
				{
					Console.WriteLine("CLICK Skirmish");
					Ui.Root.Get<ButtonWidget>("QUICK_SKIRMISH_BUTTON").OnClick();
				}
				if (t == 160 && Game.Renderer.Resolution.Width == 1024)
					Ui.Root.Get<ButtonWidget>("SINGLEPLAYER_BUTTON").OnClick();
				if (t == 150 || t == 220 || t == 310)
				{
					Console.WriteLine("MENU "+t+" lobby="+(Ui.Root.GetOrNull<Widget>("SERVER_LOBBY") != null)+" chooser="+(Ui.Root.GetOrNull<Widget>("MAPCHOOSER_PANEL") != null));
					Game.TakeScreenshot();
				}
				if (t == 178 && Game.Renderer.Resolution.Width == 1440)
				{
					var start = Ui.Root.Get<ButtonWidget>("START_GAME_BUTTON");
					Console.WriteLine("START enabled=" + !start.IsDisabled());
					if (!start.IsDisabled())
					{
						start.OnClick();
						Game.RunAfterDelay(8500, () => { Console.WriteLine("WORLD player=" + (Ui.Root.GetOrNull<Widget>("PLAYER_WIDGETS") != null)); Game.TakeScreenshot(); });
						Game.RunAfterDelay(12500, Game.Exit);
					}
				}
				if (t == 193 && Game.Renderer.Resolution.Width == 1280)
					Ui.Root.Get<ButtonWidget>("CHANGEMAP_BUTTON").OnClick();
				if (t == 245 && Game.Renderer.Resolution.Width == 1280)
					Ui.Root.Get<ButtonWidget>("BUTTON_CANCEL").OnClick();
				if (t == 276 && Game.Renderer.Resolution.Width == 1280)
					Ui.Root.Get<ButtonWidget>("DISCONNECT_BUTTON").OnClick();
				if (t == 100 && Game.Renderer.Resolution.Width == 1366)
					Ui.Root.Get<ButtonWidget>("SETTINGS_BUTTON").OnClick();
				if (t >= 390) Game.Exit();
				return;
			}
			if (t == 12 && w.LocalPlayer != null)
				w.Selection.Combine(w, w.Actors.Where(a => a.Owner == w.LocalPlayer && a.Info.Name == "ltnk").ToArray(), false, false);
			if (w.Map.Title == "hud" && t > 205) Game.Exit();
			if (t == 325)
				foreach (var unit in w.Actors.Where(x => x.Info.Name == "yuri" || (x.Owner.InternalName == "Victims" && x.Info.Name == "pcv")).ToArray())
					unit.Kill(unit);
			if ((t == 150 || t == 500) && w.LocalPlayer != null)
			{
				var a = w.LocalPlayer.PlayerActor;
				foreach (var power in a.Trait<SupportPowerManager>().Powers.Values.Where(x => x.Ready))
				{
					Console.WriteLine($"POWER {power.Key}");
					w.IssueOrder(new Order(power.Key, a, Target.FromCell(w, power.Key != "LightningStorm" && t == 150 ? new CPos(80, 4) : new CPos(45, 2)), false));
				}
			}
			if (t == 2 || t == 250 || t == 310 || t == 450 || t == 700)
			{
				foreach (var a in w.Actors.Where(x => new[] { "brute", "engineer", "yuri", "pcv" }.Contains(x.Info.Name) || x.Info.Name == "gacnst" || x.Info.Name == "mtnk"))
					Console.WriteLine($"CHECK {t} {a.Info.Name} {a.Location} {a.Owner.InternalName} health={a.TraitOrDefault<IHealth>()?.HP}");
			}
			if (t == 310 || t == 450 || t == 700) Console.WriteLine("STATES " + string.Join(",", w.Players.Select(p => p.InternalName + ":" + p.WinState)));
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
