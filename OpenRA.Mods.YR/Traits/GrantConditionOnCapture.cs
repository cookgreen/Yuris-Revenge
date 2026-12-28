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
using System.Collections.Generic;
using System.Linq;
using OpenRA.Mods.Common;
using OpenRA.Mods.Common.Traits;
using OpenRA.Traits;

namespace OpenRA.Mods.YR.Traits
{
    public class GrantConditionOnCaptureInfo : ConditionalTraitInfo
    {
        [FieldLoader.Require]
        [GrantedConditionReference]
        [Desc("Grant a condition when a faction capture this actor")]
        public readonly string GrantCaptureCondition;
        public override object Create(ActorInitializer init)
        {
            return new GrantConditionOnCapture(init, this);
        }
    }
    public class GrantConditionOnCapture : ConditionalTrait<GrantConditionOnCaptureInfo>,
        INotifyAddedToWorld, INotifyRemovedFromWorld
    {
        // Tokens are local to their recipient. Two captured buildings may also
        // grant the same condition independently to the same actor.
        readonly Dictionary<Actor, int> grants = new();
        Player owner;

        public GrantConditionOnCapture(ActorInitializer init, GrantConditionOnCaptureInfo info)
            : base(info) { }

        // OpenRA removes and re-adds actors around a change of owner.
        void INotifyAddedToWorld.AddedToWorld(Actor self) => Start(self);
        void INotifyRemovedFromWorld.RemovedFromWorld(Actor self) => Stop(self);
        protected override void TraitEnabled(Actor self) => Start(self);
        protected override void TraitDisabled(Actor self) => Stop(self);

        void Start(Actor self)
        {
            if (owner != null || !self.IsInWorld || self.IsDead || IsTraitDisabled || self.Owner.NonCombatant)
                return;

            owner = self.Owner;
            self.World.ActorAdded += Grant;
            self.World.ActorRemoved += Revoke;
            foreach (var actor in self.World.Actors.ToArray())
                Grant(actor);
        }

        void Grant(Actor actor)
        {
            if (owner == null || actor.Owner != owner || !actor.IsInWorld || grants.ContainsKey(actor))
                return;

            var token = actor.GrantCondition(Info.GrantCaptureCondition);
            if (token != Actor.InvalidConditionToken)
                grants.Add(actor, token);
        }

        void Revoke(Actor actor)
        {
            if (!grants.TryGetValue(actor, out var token))
                return;

            grants.Remove(actor);
            if (!actor.Disposed && actor.TokenValid(token))
                actor.RevokeCondition(token);
        }

        void Stop(Actor self)
        {
            if (owner == null)
                return;

            self.World.ActorAdded -= Grant;
            self.World.ActorRemoved -= Revoke;
            owner = null;
            foreach (var actor in grants.Keys.ToArray())
                Revoke(actor);
        }
    }
}
