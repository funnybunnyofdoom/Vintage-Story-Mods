namespace bunnystrat.src
{
    /// <summary>
    /// Stored as ModConfig/bunnystratification.json. Durations are in in-game months so they
    /// scale with the world's days-per-month setting.
    /// </summary>
    public class StratificationConfig
    {
        /// <summary>Seeds only stratify while the temperature around them is at or below this (°C).</summary>
        public float StratifyBelowTemperature = 5f;

        /// <summary>How long seeds must spend in the cold before they are stratified.</summary>
        public float StratificationMonths = 1.5f;

        /// <summary>An enclosed, mostly roofed room (a cellar) pulls the outside temperature towards this value (°C).</summary>
        public float CellarTemperature = 4f;

        /// <summary>0 = a cellar is as warm or cold as outside, 1 = a cellar always sits at CellarTemperature.</summary>
        public float CellarInsulation = 0.85f;

        /// <summary>Stratified seeds in the ground only germinate while the temperature is within this range (°C).</summary>
        public float GerminateAboveTemperature = 4f;
        public float GerminateBelowTemperature = 30f;

        /// <summary>Warm time needed after stratification before a seed sprouts.</summary>
        public float GerminationMonths = 0.5f;

        /// <summary>Chance (0 to 1) that a stratified seed actually sprouts. The rest fail.</summary>
        public float GerminationChance = 0.75f;

        /// <summary>
        /// Unstratified seeds left in warm ground this long without ever finishing stratification rot away.
        /// Set to 0 to never rot.
        /// </summary>
        public float UnstratifiedRotMonths = 12f;

        /// <summary>Per trait pair: chance a seed-grown bush gets that trait at all.</summary>
        public float TraitChance = 0.3f;

        /// <summary>When a seed-grown bush does get a trait, the chance it's the good one.</summary>
        public float GoodTraitChance = 0.5f;
    }
}
