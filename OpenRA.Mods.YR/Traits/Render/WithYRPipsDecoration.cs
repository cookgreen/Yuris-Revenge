using System.Collections.Generic;
using OpenRA.Graphics;
using OpenRA.Mods.Common.Traits.Render;
using OpenRA.Traits;

namespace OpenRA.Mods
{
	public enum PipType { Transparent, Green, Yellow, Gray, Red, Blue, Ammo, AmmoEmpty, Disguise }

	public interface IPips
	{
		IEnumerable<PipType> GetPips(Actor self);
	}

	public class WithYRPipsDecorationInfo : WithDecorationBaseInfo
	{
		public readonly string Image = "pips";
		[PaletteReference]
		public readonly string Palette = "pips";

		public override object Create(ActorInitializer init) => new WithYRPipsDecoration(init.Self, this);
	}

	public class WithYRPipsDecoration : WithDecorationBase<WithYRPipsDecorationInfo>
	{
		readonly Animation pips;

		public WithYRPipsDecoration(Actor self, WithYRPipsDecorationInfo info)
			: base(self, info)
		{
			pips = new Animation(self.World, info.Image);
		}

		protected override IEnumerable<IRenderable> RenderDecoration(Actor self, WorldRenderer wr, int2 screenPos)
		{
			var palette = wr.Palette(Info.Palette);
			foreach (var source in self.TraitsImplementing<IPips>())
			{
				var offset = screenPos;
				var height = 0;
				foreach (var pip in source.GetPips(self))
				{
					pips.PlayRepeating(pip == PipType.Transparent ? "pip-empty" : "pip-" + pip.ToString().ToLowerInvariant());
					var size = pips.Image.Size.XY.ToInt2();
					yield return new UISpriteRenderable(pips.Image, self.CenterPosition, offset - size / 2, 0, palette);
					offset += new int2(size.X, 0);
					height = size.Y;
				}

				screenPos += new int2(0, height);
			}
		}
	}
}
