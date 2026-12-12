using System;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace calendar.src
{
    /// <summary>
    /// Converts calendars from mod versions up to 1.0.2, which had a block variant for every date:
    ///   calendar-{month}-{day}-{material}-{season}-{side}
    /// and, from even older versions, calendar-{month}-{day}-{side} and calendar-{month}-{day}-{x}-{side}.
    /// The current block is calendar-{material}-{side}.
    /// </summary>
    public static class LegacyCalendar
    {
        private const string Domain = "calendar";
        private const string DefaultMaterial = "linen";

        private static readonly string[] Months =
        {
            "january", "february", "march", "april", "may", "june",
            "july", "august", "september", "october", "november", "december"
        };

        public static bool IsLegacy(Block block)
        {
            if (block?.Code == null || block.Code.Domain != Domain) return false;
            string[] parts = block.Code.Path.Split('-');
            return parts.Length >= 4 && parts[0] == "calendar" && Array.IndexOf(Months, parts[1]) >= 0;
        }

        /// <summary>Finds the current calendar block that replaces an old per-date calendar block.</summary>
        public static bool TryGetReplacement(IWorldAccessor world, Block block, out Block replacement)
        {
            replacement = null;
            if (!IsLegacy(block)) return false;

            string[] parts = block.Code.Path.Split('-');
            string side = parts[parts.Length - 1];
            string material = parts.Length >= 6 ? parts[3] : DefaultMaterial;

            replacement = world.GetBlock(new AssetLocation(Domain, "calendar-" + material + "-" + side))
                       ?? world.GetBlock(new AssetLocation(Domain, "calendar-" + DefaultMaterial + "-" + side));
            return replacement != null && !replacement.IsMissing;
        }

        /// <summary>Replaces old calendar item stacks in a player's inventories with the new block.</summary>
        public static void MigratePlayerInventory(ICoreServerAPI sapi, IServerPlayer player)
        {
            // A failed migration must never stop a player from joining.
            try
            {
                var inventories = player?.InventoryManager?.Inventories;
                if (inventories == null) return;

                foreach (IInventory inv in inventories.Values)
                {
                    // The creative inventory is generated, holds nothing to migrate, and throws when enumerated.
                    if (inv == null || inv.ClassName == GlobalConstants.creativeInvClassName) continue;

                    try
                    {
                        MigrateInventory(sapi, inv);
                    }
                    catch (Exception e)
                    {
                        sapi.Logger.Warning("[calendar] Skipped migrating old calendars in inventory {0} of {1}: {2}", inv.InventoryID, player.PlayerName, e.Message);
                    }
                }
            }
            catch (Exception e)
            {
                sapi.Logger.Warning("[calendar] Skipped migrating old calendars for {0}: {1}", player?.PlayerName, e.Message);
            }
        }

        private static void MigrateInventory(ICoreServerAPI sapi, IInventory inv)
        {
            int count = inv.Count;
            for (int i = 0; i < count; i++)
            {
                ItemSlot slot = inv[i];
                if (slot?.Itemstack?.Block is not Block block) continue;
                if (!TryGetReplacement(sapi.World, block, out Block replacement)) continue;

                // Item stacks always use the north-facing variant, like freshly crafted calendars.
                Block north = sapi.World.GetBlock(replacement.CodeWithVariant("side", "north")) ?? replacement;
                slot.Itemstack = new ItemStack(north, slot.Itemstack.StackSize);
                slot.MarkDirty();
            }
        }
    }
}
