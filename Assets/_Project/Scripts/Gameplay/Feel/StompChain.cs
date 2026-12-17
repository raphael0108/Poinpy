namespace Poinpy.Gameplay
{
    public sealed class StompChain
    {
        private bool stomped;

        public bool RegisterStomp()
        {
            var first = !stomped;
            stomped = true;
            return first;
        }

        public void Reset() => stomped = false;
    }
}
