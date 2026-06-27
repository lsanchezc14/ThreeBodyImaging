namespace ThreeBodyImaging.DeviceAccess
{
    public static class TelescopeSession
    {
        public static TelescopeV1? Current { get; private set; }

        public static void SetCurrent(TelescopeV1 telescope)
        {
            Current = telescope;
        }

        public static void ClearCurrent(TelescopeV1 telescope)
        {
            if (ReferenceEquals(Current, telescope))
            {
                Current = null;
            }
        }
    }
}