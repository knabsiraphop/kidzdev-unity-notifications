namespace KidzDev.Unity.Notifications
{
    // Hand-rolled — string.GetHashCode() is not guaranteed stable across Mono/IL2CPP runtimes,
    // and the derived Android notification id must survive app updates.
    internal static class Fnv1a32
    {
        private const uint OffsetBasis = 2166136261;
        private const uint Prime = 16777619;

        public static int Hash(string value)
        {
            unchecked
            {
                uint hash = OffsetBasis;
                for (int i = 0; i < value.Length; i++)
                {
                    hash ^= value[i];
                    hash *= Prime;
                }
                return (int)(hash & 0x7FFFFFFF);
            }
        }
    }
}
