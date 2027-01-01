using Raylib_cs;

namespace NCoreEngine.Core
{
    public static class TimeAndStats
    {
        public static float DeltaTime { get; private set; }
        public static float TotalElapsed { get; private set; }
        public static int CurrentFps => Raylib.GetFPS();
        public static long FrameCount { get; private set; }

        public static void Tick()
        {
            DeltaTime = Raylib.GetFrameTime();
            TotalElapsed += DeltaTime;
            FrameCount++;
        }

        public static void ResetSession()
        {
            TotalElapsed = 0f;
            FrameCount = 0;
        }
    }
}
