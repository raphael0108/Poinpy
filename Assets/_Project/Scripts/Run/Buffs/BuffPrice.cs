namespace Poinpy.Run
{
    public readonly struct BuffPrice
    {
        public readonly int Amount;
        public readonly bool Free;
        public readonly bool Affordable;

        public BuffPrice(int amount, bool free, bool affordable)
        {
            Amount = amount < 0 ? 0 : amount;
            Free = free;
            Affordable = free || affordable;
        }

        public int Cost => Free ? 0 : Amount;

        public int Missing(int coins) => Affordable ? 0 : Amount - coins;

        public static BuffPrice Gratis => new BuffPrice(0, true, true);
    }
}
