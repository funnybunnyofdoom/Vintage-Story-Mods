using System.Text;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace calendar.src
{
    /// <summary>
    /// A placed calendar. The block itself only varies by material and facing; the day, month and season
    /// are drawn on the client from the world calendar, so the server never has to swap blocks to update it.
    /// </summary>
    public class BlockEntityCalendar : BlockEntity
    {
        private CalendarModSystem modSystem;

        public override void Initialize(ICoreAPI api)
        {
            base.Initialize(api);
            modSystem = api.ModLoader.GetModSystem<CalendarModSystem>();

            if (api.Side == EnumAppSide.Server)
            {
                // Calendars from older versions of the mod were one block per date. Swap them for the new block
                // once the chunk has finished loading.
                if (LegacyCalendar.TryGetReplacement(api.World, Block, out Block replacement))
                {
                    RegisterDelayedCallback(_ => MigrateLegacyBlock(replacement), 0);
                }
            }
            else
            {
                modSystem.Track(this);
            }
        }

        private void MigrateLegacyBlock(Block replacement)
        {
            Block current = Api.World.BlockAccessor.GetBlock(Pos);
            if (!LegacyCalendar.IsLegacy(current)) return;

            Api.World.BlockAccessor.ExchangeBlock(replacement.BlockId, Pos);
            MarkDirty(true);
        }

        public override bool OnTesselation(ITerrainMeshPool mesher, ITesselatorAPI tessThreadTesselator)
        {
            if (modSystem == null || LegacyCalendar.IsLegacy(Block)) return false;

            CalendarDate date = CalendarDate.Now(Api.World, Pos);
            MeshData mesh = modSystem.GetOrCreateMesh(tessThreadTesselator, Block, date);
            if (mesh == null) return false;

            mesher.AddMeshData(mesh);
            return true; // replaces the block's default (static) mesh
        }

        public override void GetBlockInfo(IPlayer forPlayer, StringBuilder dsc)
        {
            base.GetBlockInfo(forPlayer, dsc);
            CalendarDate date = CalendarDate.Now(Api.World, Pos);
            dsc.AppendLine(Lang.Get("calendar:" + date.Month) + " " + date.Day);
        }

        public override void OnBlockRemoved()
        {
            base.OnBlockRemoved();
            modSystem?.Untrack(this);
        }

        public override void OnBlockUnloaded()
        {
            base.OnBlockUnloaded();
            modSystem?.Untrack(this);
        }
    }
}
