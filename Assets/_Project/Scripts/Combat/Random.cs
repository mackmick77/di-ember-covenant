namespace EmberCovenant.Combat
{
    /// <summary>Dice for combat. Inject a fixed implementation in tests to make rolls predictable.</summary>
    public interface IRandom
    {
        /// <summary>An integer from <paramref name="min"/> to <paramref name="max"/>, both inclusive.</summary>
        int Range(int min, int max);

        /// <summary>A number in [0, 100) used for hit and crit rolls. A roll below the chance succeeds.</summary>
        double Percent();
    }

    public sealed class SystemRandom : IRandom
    {
        private readonly System.Random _rng;

        public SystemRandom() => _rng = new System.Random();
        public SystemRandom(int seed) => _rng = new System.Random(seed);

        public int Range(int min, int max) => _rng.Next(min, max + 1);
        public double Percent() => _rng.NextDouble() * 100;
    }
}
