using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Vintagestory.API.Common;
using Vintagestory.API.Client;
using Vintagestory.API.Server;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Util;
using Vintagestory.API.MathTools;

namespace roadworks.src
{
    public class RoadToolMod : ModSystem
    {
        public override void Start(ICoreAPI api)
        {
            base.Start(api);
            api.RegisterItemClass("roadtool", typeof(RoadToolItem));
            
        }

    }

    public class RoadToolItem : Item
    {
        WorldInteraction[] interactions;

        public override void OnLoaded(ICoreAPI api)
        {
            base.OnLoaded(api);

            if (api.Side != EnumAppSide.Client) return;
            ICoreClientAPI capi = api as ICoreClientAPI;

            interactions = ObjectCacheUtil.GetOrCreate(api, "roadtoolInteractions", () =>
            {
                List<ItemStack> stacks = new List<ItemStack>();

                foreach (Block block in api.World.Blocks)
                {
                    if (block.Code == null) continue;

                    if (block.Code.Path.StartsWith("soil"))
                    {
                        stacks.Add(new ItemStack(block));
                    }
                    else if (block.Code.Path.StartsWith("unfinishedasphalt"))
                    {
                        stacks.Add(new ItemStack(block));
                    }
                    else if (block.Code.Path.StartsWith("cob-"))
                    {
                        stacks.Add(new ItemStack(block));
                    }
                    else if (block.Code.Path.StartsWith("forestfloor"))
                    {
                        stacks.Add(new ItemStack(block));
                    }
                }

                return new WorldInteraction[]
                {
                    new WorldInteraction()
                    {
                        ActionLangCode = "roadworks:heldhelp-pave",
                        MouseButton = EnumMouseButton.Right,
                        Itemstacks = stacks.ToArray()
                    }
                };
            });
        }
        public override void OnHeldInteractStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, bool firstEvent, ref EnumHandHandling handling)
        {
            if (blockSel == null) return;
            if (byEntity.Controls.ShiftKey && byEntity.Controls.CtrlKey)
            {
                base.OnHeldInteractStart(slot, byEntity, blockSel, entitySel, firstEvent, ref handling);
                return;
            }

            BlockPos pos = blockSel.Position;
            Block block = byEntity.World.BlockAccessor.GetBlock(pos);

            if (block.Code.Path.StartsWith("soil") || block.Code.Path.Contains("unfinishedasphalt") || block.Code.Path.StartsWith("forestfloor") || block.Code.Path.Contains("packeddirt") || block.Code.Path.StartsWith("cob-") || block.Code.Path.StartsWith("gravel-") || block.Code.Path.StartsWith("cobblestone-"))
            {
                handling = EnumHandHandling.PreventDefault;
            }
        }

        public override bool OnHeldInteractStep(float secondsUsed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel)
        {
            if (blockSel == null) return false;



            IPlayer byPlayer = (byEntity as EntityPlayer).Player;

            // The swing is played by the "hoe" heldTpUseAnimation set in itemtypes/roadtool.json.
            // (EntityControls.UsingHeldItemTransformBefore is obsolete and no longer has any effect.)

            if (secondsUsed > 0.35f && secondsUsed < 0.87f)
            {
                Vec3d dir = new Vec3d().AheadCopy(1, 0, byEntity.Pos.Yaw - GameMath.PI);
                Vec3d pos = blockSel.Position.ToVec3d().Add(0.5 + dir.X, 1.03, 0.5 + dir.Z);

                pos.X -= dir.X * secondsUsed * 1 / 0.75f * 1.2f;
                pos.Z -= dir.Z * secondsUsed * 1 / 0.75f * 1.2f;

                byEntity.World.SpawnCubeParticles(blockSel.Position, pos, 0.25f, 3, 0.5f, byPlayer);
            }

            if (secondsUsed > 0.6f && byEntity.World.Side == EnumAppSide.Server)
            {
                
                DoPave(secondsUsed, slot, byEntity, blockSel, entitySel);
            }

            return secondsUsed < 1;
        }

        public override bool OnHeldInteractCancel(float secondsUsed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, EnumItemUseCancelReason cancelReason)
        {
            return false;
        }

        public virtual void DoPave(float secondsUsed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel)
        {
            if (blockSel == null) return;
            BlockPos pos = blockSel.Position;
            Block block = byEntity.World.BlockAccessor.GetBlock(pos);

            if (!block.Code.Path.StartsWith("soil") && !block.Code.Path.Contains("unfinishedasphalt") && !block.Code.Path.StartsWith("forestfloor") && !block.Code.Path.Contains("packeddirt") && !block.Code.Path.StartsWith("cob-") && !block.Code.Path.StartsWith("gravel-") && !block.Code.Path.StartsWith("cobblestone-")) return;

            Block topaveblock;
            if (block.Code.Path.StartsWith("soil") || block.Code.Path.StartsWith("forestfloor") || block.Code.Path.Contains("packeddirt") || block.Code.Path.StartsWith("cob-"))
            {
                topaveblock = byEntity.World.GetBlock(new AssetLocation("roadworks:roadblock-free-dirt"));
            }
            else if (block.Code.Path.Contains("unfinishedasphalt"))
            {
                topaveblock = byEntity.World.GetBlock(new AssetLocation("roadworks:roadblock-free-asphalt"));
            }
            else if (block.Code.Path.Contains("gravel"))
            {
                // Layered gravel (gravel-{rock}-land-{layer}) also starts with "gravel-", so read the rock variant
                string rockType = GetRockType(block);

                // Use the rock type to get the corresponding road block
                topaveblock = byEntity.World.GetBlock(new AssetLocation($"roadworks:roadblockgravel-free-{rockType}"));
            }
            else if (block.Code.Path.Contains("cobblestone"))
            {
                string rockType = GetRockType(block);

                // Use the rock type to get the corresponding road block
                topaveblock = byEntity.World.GetBlock(new AssetLocation($"roadworks:roadblockcobblestone-free-{rockType}"));
            }
            else
            {
                topaveblock = null; //This is the error case. It should never be else.
            }


            IPlayer byPlayer = (byEntity as EntityPlayer).Player;
            if (topaveblock == null || byPlayer == null) return;




            // BlockSounds.Place is now a SoundAttributes struct, not an AssetLocation.
            if (block.Sounds != null) byEntity.World.PlaySoundAt(block.Sounds.Place, pos, 0, null);

            byEntity.World.BlockAccessor.SetBlock(topaveblock.BlockId, pos);
            slot.Itemstack.Collectible.DamageItem(byEntity.World, byEntity, byPlayer.InventoryManager.ActiveHotbarSlot);

            if (slot.Empty)
            {
                byEntity.World.PlaySoundAt(new AssetLocation("sounds/effect/toolbreak"), byEntity.Pos.X, byEntity.Pos.Y, byEntity.Pos.Z);
            }

            byEntity.World.BlockAccessor.MarkBlockDirty(pos);
        }

        private static string GetRockType(Block block)
        {
            string rockType = block.Variant["rock"];
            if (!string.IsNullOrEmpty(rockType)) return rockType;

            // Fall back to the last part of the code, e.g. gravel-granite
            string[] pathParts = block.Code.Path.Split('-');
            return pathParts[pathParts.Length - 1];
        }

        public override WorldInteraction[] GetHeldInteractionHelp(ItemSlot inSlot)
        {
            WorldInteraction[] baseHelp = base.GetHeldInteractionHelp(inSlot);
            return interactions == null ? baseHelp : interactions.Append(baseHelp);
        }
    }
}
