using System;

namespace Shiosai
{
    // A launch choice for a supervised Playtest. Never read this choice from
    // invitations, lobby metadata, a saved profile or a remote Steam command.
    public static class SampleTrip
    {
        public const int Ticket=2;
        public enum Mode { Standard, Alone, Together }

#if (NSJ_STEAM_PLAYTEST || NSJ_NETWORK_LAB) && !NSJ_OTEMACHI_DEMO
        public static readonly Mode Current=Read(Environment.GetCommandLineArgs());
#else
        public static Mode Current=>Mode.Standard;
#endif
#if UNITY_EDITOR || ((NSJ_STEAM_PLAYTEST || NSJ_NETWORK_LAB) && !NSJ_OTEMACHI_DEMO)
        public static Mode Read(string[] args)
        {
            // Conflicting assignments must never enable a connection.
            if(Array.IndexOf(args,"-nsj-otemachi-solo")>=0)return Mode.Alone;
            return Array.IndexOf(args,"-nsj-otemachi-pair")>=0?Mode.Together:Mode.Standard;
        }
#endif
        // Keep the first retail release on the standard routes and save keys.
        // Multiplayer stays available to the private Playtest and network lab.
        // Local QA can exercise the retail menus without a Steam identity.
#if NSJ_OTEMACHI_DEMO || (NSJ_STEAM_RELEASE && !NSJ_STEAM_PLAYTEST)
        public static bool GroupRides=>false;
#elif NSJ_STEAM_PLAYTEST || NSJ_NETWORK_LAB
        public static bool GroupRides=>!Solo;
#else
        public static readonly bool GroupRides=Array.IndexOf(Environment.GetCommandLineArgs(),"-nsj-solo")<0;
#endif
        public static bool Active=>Current!=Mode.Standard;
        public static bool Solo=>Current==Mode.Alone;
        public static bool Pair=>Current==Mode.Together;
        public static int Capacity=>Pair?2:Solo?1:16;
    }
}
