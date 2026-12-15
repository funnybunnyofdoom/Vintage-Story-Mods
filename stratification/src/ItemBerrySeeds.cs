using System;
using System.Collections.Generic;
using System.Text;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Util;

namespace bunnystrat.src
{
    /// <summary>
    /// Berry seeds, code berryseeds-{state}-{type}. "raw" seeds carry a Ripen transition that only
    /// advances while they sit somewhere cold; when it completes they turn into "stratified" seeds.
    /// Either kind can be sown on soil. Raw seeds sown in the ground finish stratifying there.
    /// </summary>
    public class ItemBerrySeeds : Item
    {
        WorldInteraction[] interactions;

        // Caches the last temperature lookup so tooltips and frequent slot updates stay cheap
        BlockPos lastTempPos;
        double lastTempHour = double.NaN;
        float lastTemp;

        bool transitionTimePatched;

        public bool IsStratified => Variant["state"] == "stratified";
        public string BerryType => Variant["type"];

        public override void OnLoaded(ICoreAPI api)
        {
            base.OnLoaded(api);

            if (api.Side != EnumAppSide.Client) return;

            interactions = ObjectCacheUtil.GetOrCreate(api, "bunnystratSeedInteractions", () =>
            {
                List<ItemStack> soils = new List<ItemStack>();
                foreach (Block block in api.World.Blocks)
                {
                    if (block.Code == null) continue;
                    if (block.Code.Domain == "game" && block.Code.Path.StartsWith("soil-") && block.Variant.ContainsKey("fertility"))
                    {
                        soils.Add(new ItemStack(block));
                    }
                }

                return new WorldInteraction[]
                {
                    new WorldInteraction()
                    {
                        ActionLangCode = "heldhelp-plant",
                        MouseButton = EnumMouseButton.Right,
                        Itemstacks = soils.ToArray()
                    }
                };
            });
        }

        #region Stratification (in inventories)

        public override TransitionableProperties[] GetTransitionableProperties(IWorldAccessor world, ItemStack itemstack, Entity forEntity)
        {
            TransitionableProperties[] props = base.GetTransitionableProperties(world, itemstack, forEntity);

            // The JSON holds a placeholder duration; swap in the configured one once the calendar exists
            if (!transitionTimePatched && props != null && world?.Calendar != null)
            {
                float hours = (float)(StratificationModSystem.Config.StratificationMonths * StratificationModSystem.HoursPerMonth(world));
                foreach (var prop in props)
                {
                    if (prop != null && prop.Type == EnumTransitionType.Ripen)
                    {
                        prop.FreshHours = NatFloat.createUniform(Math.Max(1f, hours), 0);
                    }
                }
                transitionTimePatched = true;
            }

            return props;
        }

        public override float GetTransitionRateMul(IWorldAccessor world, ItemSlot inSlot, EnumTransitionType transType)
        {
            float baseRate = base.GetTransitionRateMul(world, inSlot, transType);
            if (transType != EnumTransitionType.Ripen) return baseRate;

            // Something (e.g. a time-freezing container) stopped it entirely
            if (baseRate <= 0) return 0;

            BlockPos pos = GetSlotPosition(inSlot);
            if (pos == null) return 0;

            return GetTemperatureCached(world, pos) <= StratificationModSystem.Config.StratifyBelowTemperature ? 1f : 0f;
        }

        public override float AppendPerishableInfoText(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, TransitionState state, bool nowSpoiling)
        {
            if (state.Props.Type != EnumTransitionType.Ripen)
            {
                return base.AppendPerishableInfoText(inSlot, dsc, world, state, nowSpoiling);
            }

            float threshold = StratificationModSystem.Config.StratifyBelowTemperature;
            float progress = state.FreshHours > 0 ? GameMath.Clamp(state.TransitionedHours / state.FreshHours, 0, 1) : 0;
            dsc.AppendLine(Lang.Get("bunnystrat:stratification-progress", (int)Math.Round(progress * 100)));

            if (inSlot.Inventory is CreativeInventoryTab) return 0;

            if (GetTransitionRateMul(world, inSlot, EnumTransitionType.Ripen) > 0)
            {
                double daysLeft = Math.Max(0, state.FreshHours - state.TransitionedHours) / world.Calendar.HoursPerDay;
                dsc.AppendLine(Lang.Get("bunnystrat:stratification-cold-enough", Math.Round(daysLeft, 1)));
            }
            else
            {
                dsc.AppendLine(Lang.Get("bunnystrat:stratification-too-warm", threshold));
            }

            return 0;
        }

        /// <summary>Where in the world a slot is: a player's inventory, a container, or an item lying on the ground.</summary>
        public static BlockPos GetSlotPosition(ItemSlot slot)
        {
            if (slot is EntityItemSlot eis) return eis.Ei?.Pos?.AsBlockPos;

            InventoryBase inv = slot?.Inventory;
            if (inv is InventoryBasePlayer playerInv) return playerInv.Player?.Entity?.Pos?.AsBlockPos;

            return inv?.Pos;
        }

        float GetTemperatureCached(IWorldAccessor world, BlockPos pos)
        {
            double hour = Math.Floor(world.Calendar.TotalHours);
            if (lastTempPos != null && hour == lastTempHour && lastTempPos.Equals(pos)) return lastTemp;

            lastTemp = StratificationModSystem.GetSeedTemperature(world.Api, pos);
            lastTempPos = pos.Copy();
            lastTempHour = hour;
            return lastTemp;
        }

        #endregion

        #region Sowing

        public override void OnHeldInteractStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, bool firstEvent, ref EnumHandHandling handHandling)
        {
            if (blockSel == null || !firstEvent)
            {
                base.OnHeldInteractStart(slot, byEntity, blockSel, entitySel, firstEvent, ref handHandling);
                return;
            }

            IWorldAccessor world = byEntity.World;
            IBlockAccessor ba = world.BlockAccessor;

            Block soil = ba.GetBlock(blockSel.Position);
            if (blockSel.Face != BlockFacing.UP || !soil.Variant.ContainsKey("fertility"))
            {
                base.OnHeldInteractStart(slot, byEntity, blockSel, entitySel, firstEvent, ref handHandling);
                return;
            }

            Block seedBed = world.GetBlock(new AssetLocation("bunnystrat", "berryseedbed-" + BerryType));
            if (seedBed == null) return;

            BlockPos plantPos = blockSel.Position.UpCopy();
            Block above = ba.GetBlock(plantPos);
            if (above.Id != 0 && !above.IsReplacableBy(seedBed))
            {
                base.OnHeldInteractStart(slot, byEntity, blockSel, entitySel, firstEvent, ref handHandling);
                return;
            }

            IPlayer byPlayer = (byEntity as EntityPlayer)?.Player;
            if (byPlayer != null && !world.Claims.TryAccess(byPlayer, plantPos, EnumBlockAccessFlags.BuildOrBreak))
            {
                return;
            }

            handHandling = EnumHandHandling.PreventDefault;
            ((byEntity as EntityPlayer)?.Player as IClientPlayer)?.TriggerFpAnimation(EnumHandInteract.HeldItemInteract);

            if (world.Side != EnumAppSide.Server) return;

            // Bring the stack's cold progress up to date before it goes into the ground
            if (!IsStratified) UpdateAndGetTransitionState(world, slot, EnumTransitionType.Ripen);
            if (slot.Itemstack == null) return;

            ItemStack sown = slot.Itemstack.Clone();
            sown.StackSize = 1;

            ba.SetBlock(seedBed.BlockId, plantPos, sown);
            world.PlaySoundAt(new AssetLocation("sounds/block/plant"), plantPos, -0.4, null);

            if (byPlayer?.WorldData?.CurrentGameMode != EnumGameMode.Creative)
            {
                slot.TakeOut(1);
                slot.MarkDirty();
            }
        }

        /// <summary>How far along this stack's cold stratification is, from 0 to 1.</summary>
        public float GetStratificationProgress(IWorldAccessor world, ItemStack stack)
        {
            if (IsStratified) return 1f;

            TransitionState state = UpdateAndGetTransitionState(world, new DummySlot(stack), EnumTransitionType.Ripen);
            if (state == null || state.FreshHours <= 0) return 0f;

            return GameMath.Clamp(state.TransitionedHours / state.FreshHours, 0, 1);
        }

        #endregion

        public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
        {
            base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);

            var cfg = StratificationModSystem.Config;
            if (IsStratified)
            {
                dsc.AppendLine(Lang.Get("bunnystrat:seeds-info-stratified", cfg.GerminateAboveTemperature));
            }
            else
            {
                dsc.AppendLine(Lang.Get("bunnystrat:seeds-info-raw", cfg.StratifyBelowTemperature, Math.Round(cfg.StratificationMonths, 1)));
            }
            dsc.AppendLine(Lang.Get("bunnystrat:seeds-info-plant"));
        }

        public override WorldInteraction[] GetHeldInteractionHelp(ItemSlot inSlot)
        {
            return (interactions ?? new WorldInteraction[0]).Append(base.GetHeldInteractionHelp(inSlot));
        }
    }
}
