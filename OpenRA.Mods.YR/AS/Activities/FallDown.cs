#region Copyright & License Information
/*
 * Copyright 2015- OpenRA.Mods.AS Developers (see AUTHORS)
 * This file is a part of a third-party plugin for OpenRA, which is
 * free software. It is made available to you under the terms of the
 * GNU General Public License as published by the Free Software
 * Foundation. For more information, see COPYING.
 */
#endregion

using OpenRA.Activities;
using OpenRA.Mods.Common.Traits;
using OpenRA.Traits;

namespace OpenRA.Mods.AS.Activities
{
	public class FallDown : Activity
	{
		readonly IPositionable pos;
		readonly WPos dropPosition;
		readonly int fallRate;

		public FallDown(Actor self, WPos dropPosition, int fallRate, Actor ignoreActor = null)
		{
			pos = self.Trait<IPositionable>();
			IsInterruptible = false;
			this.dropPosition = dropPosition;
			this.fallRate = fallRate;
		}

		protected override void OnFirstRun(Actor self)
		{
			pos.SetPosition(self, dropPosition);
		}

		public override bool Tick(Actor self)
		{
			var position = self.CenterPosition;
			var height = self.World.Map.DistanceAboveTerrain(position).Length;
			if (height > fallRate && fallRate > 0)
			{
				pos.SetCenterPosition(self, position - new WVec(0, 0, fallRate));
				return false;
			}

			// OpenRA advances to the next activity when Tick returns true.
			// Queuing this activity again creates a cycle on the first landing.
			pos.SetPosition(self, position - new WVec(0, 0, height));
			return true;
		}
	}
}
