#region Copyright & License Information
/*
 * Modded by Cook Green of YR Mod.
 * Modded from SpawnActorPower.cs but change a lot
 * 
 * Copyright 2007-2018 The OpenRA Developers (see AUTHORS)
 * This file is part of OpenRA, which is free software. It is made
 * available to you under the terms of the GNU General Public License
 * as published by the Free Software Foundation, either version 3 of
 * the License, or (at your option) any later version. For more
 * information, see COPYING.
 */
#endregion
using OpenRA.Effects;
using OpenRA.Mods.Common;
using OpenRA.Mods.Common.Effects;
using OpenRA.Mods.Common.Traits;
using OpenRA.Mods.Common.Traits.Render;
using OpenRA.Primitives;
using OpenRA.Traits;
using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenRA.Mods.YR.Traits.SupportPowers
{
    public class TransformActorsPowerInfo : SupportPowerWithNotifyInfo
    {
        [Desc("Which actor did you want to transfrom to?")]
        public readonly string Actor = null;
        [Desc("Effect Range")]
        public readonly int Range = 10;

        public readonly string EffectImage = null;
        [SequenceReference("EffectImage", allowNullImage: true)]
        public readonly string EffectSequence = "idle";

        [PaletteReference]
        public readonly string EffectPalette = "player";

        [Desc("Some actor you didn't want to transform")]
        public readonly string ExcludeActor = "brute,jumpjet";
        public override object Create(ActorInitializer init)
        {
            return new TransformActorsPower(init.Self, this);
        }
    }
    /// <summary>
    /// Transform the victim actors to other actors
    /// </summary>
    public class TransformActorsPower : SupportPowerWithNotify
    {
        readonly TransformActorsPowerInfo info;
        readonly HashSet<string> excluded;

        public TransformActorsPower(Actor self, TransformActorsPowerInfo info) : base(self, info)
        {
            this.info = info;
            excluded = new HashSet<string>((info.ExcludeActor ?? "").Split(',',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), StringComparer.OrdinalIgnoreCase);
        }

        public override void Activate(Actor self, Order order, SupportPowerManager manager)
        {
            base.Activate(self, order, manager);
            if (string.IsNullOrEmpty(info.Actor))
                return;

            var owner = self.Owner;
            var location = order.Target.CenterPosition;
            self.World.AddFrameEndTask(w =>
            {
                PlayLaunchSounds();
                var positions = new List<WPos>();
                foreach (var victim in w.FindActorsInCircle(location, WDist.FromCells(info.Range)))
                {
                    if (victim.IsDead || !victim.IsInWorld || excluded.Contains(victim.Info.Name) ||
                        !victim.TraitsImplementing<WithInfantryBody>().Any())
                        continue;

                    var pos = victim.CenterPosition;
                    victim.Kill(self);
                    if (!victim.IsDead)
                        continue;

                    positions.Add(pos);
                    if (!string.IsNullOrEmpty(info.EffectSequence) && !string.IsNullOrEmpty(info.EffectPalette))
                    {
                        var palette = info.EffectPalette == "player" ? "player" + owner.InternalName : info.EffectPalette;
                        w.Add(new SpriteEffect(pos, w, info.EffectImage ?? victim.Info.Name, info.EffectSequence, palette));
                    }
                }

                // Each launch resolves independently, even if the source is sold during the animation.
                if (positions.Count == 0)
                    return;

                w.Add(new DelayedAction(105, () =>
                {
                    if (owner.WinState == WinState.Lost)
                        return;

                    foreach (var pos in positions)
                        w.CreateActor(info.Actor, new TypeDictionary
                        {
                            new CenterPositionInit(pos),
                            new LocationInit(w.Map.CellContaining(pos)),
                            new OwnerInit(owner),
                            new FacingInit(WAngle.FromFacing(128))
                        });
                }));
            });
        }
    }
}
