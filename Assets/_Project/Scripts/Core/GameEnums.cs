namespace CockpitRacer.Core
{
    public enum GameState
    {
        Menu,
        Countdown,
        Playing,
        Paused,
        Crashed,
        TimeUp,
        Result
    }

    public enum GameMode
    {
        TimeAttack = 0,
        Endless = 1,
        TwoWay = 2
    }

    public enum CameraViewMode
    {
        Cockpit = 0,
        Hood = 1,
        Chase = 2
    }

    public enum UpgradeType
    {
        Engine = 0,
        Handling = 1,
        Nitro = 2
    }
}

