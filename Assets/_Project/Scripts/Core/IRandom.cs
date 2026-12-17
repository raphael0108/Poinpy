namespace Poinpy.Core
{
    public interface IRandom
    {
        float Value { get; }

        int Range(int min, int maxExclusive);
    }
}
