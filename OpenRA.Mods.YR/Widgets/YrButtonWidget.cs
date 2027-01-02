using OpenRA.Mods.Common.Widgets;
using OpenRA.Primitives;
using OpenRA.Widgets;

namespace OpenRA.Mods.YR.Widgets
{
	// Keep OpenRA's input, hotkeys, tooltips and label drawing. Only the face changes.
	public sealed class YrButtonWidget : ButtonWidget
	{
		public readonly bool Primary;
		public readonly bool IconOnly;

		[ObjectCreator.UseCtor]
		public YrButtonWidget(ModData modData) : base(modData) { }

		YrButtonWidget(YrButtonWidget other) : base(other)
		{
			Primary = other.Primary;
			IconOnly = other.IconOnly;
		}

		public override Widget Clone() => new YrButtonWidget(this);

		public override void DrawBackground(Rectangle rect, bool disabled, bool pressed, bool hover, bool highlighted)
		{
			var active = !disabled && (highlighted || pressed);
			var focus = !disabled && hover;
			if (IconOnly)
			{
				// The faction glyphs are dark, including their disabled variants.
				var top = disabled ? Color.FromArgb(148, 146, 163) :
					active ? Color.FromArgb(255, 216, 128) : focus ? Color.White : Color.FromArgb(225, 222, 240);
				var bottom = disabled ? Color.FromArgb(90, 88, 106) :
					active ? Color.FromArgb(231, 155, 62) : Color.FromArgb(157, 151, 184);
				WidgetUtils.FillRectWithColor(rect, top, top, bottom, bottom);
				return;
			}

			var accent = Primary ? Color.FromArgb(255, 202, 100) : Color.FromArgb(190, 151, 255);
			var start = disabled ? Color.FromArgb(34, 32, 45) : active ? Color.FromArgb(66, 42, 100) :
				focus ? Color.FromArgb(118, 79, 172) : Primary ? Color.FromArgb(93, 53, 157) : Color.FromArgb(52, 45, 74);
			var end = disabled ? start : focus || Primary ? Color.FromArgb(63, 40, 103) : Color.FromArgb(34, 31, 52);
			WidgetUtils.FillRectWithColor(rect, start, end, end, start);
			if (disabled)
				return;

			var line = active || focus || Primary ? accent : Color.FromArgb(107, 86, 144);
			WidgetUtils.FillRectWithColor(new Rectangle(rect.X, rect.Y, focus ? 5 : 3, rect.Height), line);
			if (focus || Primary)
			{
				var mid = rect.Y + rect.Height / 2;
				for (var i = -4; i <= 4; i++)
					WidgetUtils.FillRectWithColor(new Rectangle(rect.Right - 18 - System.Math.Abs(i), mid + i, 2, 1), accent);
			}
		}
	}
}
