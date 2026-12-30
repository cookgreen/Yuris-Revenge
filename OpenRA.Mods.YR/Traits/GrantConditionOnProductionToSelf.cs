#region Copyright & License Information
/*
 * Written by Cook Green of YR Mod
 * Follows GPLv3 License as the OpenRA engine:
 * 
 * Copyright 2007-2018 The OpenRA Developers (see AUTHORS)
 * This file is part of OpenRA, which is free software. It is made
 * available to you under the terms of the GNU General Public License
 * as published by the Free Software Foundation, either version 3 of
 * the License, or (at your option) any later version. For more
 * information, see COPYING.
 */
#endregion
using OpenRA.Mods.Common.Traits;
using OpenRA.Traits;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenRA.Mods.YR.Traits
{
    //OpenRA also have a trait like this, but that trait will apply to the producted unit itself, 
    //and this trait will apply to the productor itself
    //When OpenRA support this feature, this trait will be removed
    public class GrantConditionOnProductionToSelfInfo : ConditionalTraitInfo
    {
        [Desc("The condition will be granted when these units were produced")]
        public readonly string[] UnitNames;

        [Desc("Condition will be granted")]
        [GrantedConditionReference]
        public readonly string Condition = null;

        [Desc("Condition will be revoked when passed the delay")]
        public readonly int ConditionDelay = 100;
        public override object Create(ActorInitializer init)
        {
            return new GrantConditionOnProductionToSelf(init, this);
        }
    }

    public class GrantConditionOnProductionToSelf : ConditionalTrait<GrantConditionOnProductionToSelfInfo>, INotifyProduction, ITick
    {
        private int delay = -1;
        private GrantConditionOnProductionToSelfInfo info;
        private int conditionToken = Actor.InvalidConditionToken;
        public GrantConditionOnProductionToSelf(ActorInitializer init, GrantConditionOnProductionToSelfInfo info) : base(info)
        {
            this.info = info;
        }

        void ITick.Tick(Actor self)
        {
            if (delay < 0 || delay-- > 0 || conditionToken == Actor.InvalidConditionToken)
                return;

            var expired = conditionToken;
            conditionToken = Actor.InvalidConditionToken;
            self.World.AddFrameEndTask(w =>
            {
                if (!self.Disposed && self.TokenValid(expired))
                    self.RevokeCondition(expired);
            });
        }

        void INotifyProduction.UnitProduced(Actor self, Actor other, CPos exit)
        {
            if (IsTraitDisabled || !info.UnitNames.Contains(other.Info.Name))
                return;

            // Refresh the timer on consecutive production without leaking the old grant.
            if (conditionToken == Actor.InvalidConditionToken)
                conditionToken = self.GrantCondition(info.Condition);

            delay = info.ConditionDelay;
        }
    }
}
