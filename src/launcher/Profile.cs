// Steam groups. Parts 1 and 2 share the same executable.
internal static class AutoProfile {
    internal const string Id="WKOA032";
#if GATE33
    internal const int Book=2;
#elif CHAPTER3
    internal const int Book=3;
#elif CHAPTER4
    internal const int Book=4;
#else
#error Select GATE33, CHAPTER3 or CHAPTER4
#endif
}
