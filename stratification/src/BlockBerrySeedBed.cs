using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace bunnystrat.src
{
    /// <summary>Sown berry seeds. Breaking it gives the seed back, with its stratification progress.</summary>
    public class BlockBerrySeedBed : Block
    {
        public override ItemStack[] GetDrops(IWorldAccessor world, BlockPos pos, IPlayer byPlayer, float dropQuantityMultiplier = 1f)
        {
            ItemStack seed = (world.BlockAccessor.GetBlockEntity(pos) as BEBerrySeedBed)?.GetSeedStack() ?? RawSeedStack(world);
            return seed == null ? new ItemStack[0] : new ItemStack[] { seed };
        }

        public override ItemStack OnPickBlock(IWorldAccessor world, BlockPos pos)
        {
            return RawSeedStack(world) ?? base.OnPickBlock(world, pos);
        }

        ItemStack RawSeedStack(IWorldAccessor world)
        {
            Item raw = world.GetItem(new AssetLocation("bunnystrat", "berryseeds-raw-" + Variant["type"]));
            return raw == null ? null : new ItemStack(raw);
        }
    }
}
