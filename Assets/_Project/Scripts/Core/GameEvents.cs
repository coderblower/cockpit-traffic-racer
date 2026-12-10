using System;

namespace CockpitRacer.Core
{
    /// <summary>
    /// Decoupled, zero-allocation event bus connecting Gameplay, Audio, and UI.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<GameState> StateChanged;
        public static event Action<int> ScoreChanged;
        public static event Action<float> DistanceChanged;
        public static event Action<float> TimeChanged;
        public static event Action<int, float, float> CheckpointReached; // kmCount, lastKmTimeSec, bonusSec
        public static event Action<int, float> SpeedChanged;             // gear, speedKmh
        public static event Action<float, bool> NitroChanged;            // normalized01, isActive
        public static event Action<int, int> NearMissTriggered;          // awardedPoints, combo
        public static event Action<int> CoinsChanged;                    // totalSavedCoins
        public static event Action<CameraViewMode> CameraModeChanged;
        public static event Action<bool> HeadlightsToggled;
        public static event Action Crashed;

        public static void RaiseState(GameState state) => StateChanged?.Invoke(state);
        public static void RaiseScore(int score) => ScoreChanged?.Invoke(score);
        public static void RaiseDistance(float km) => DistanceChanged?.Invoke(km);
        public static void RaiseTime(float secondsLeft) => TimeChanged?.Invoke(secondsLeft);
        public static void RaiseCheckpoint(int kmCount, float lastKmSec, float bonusSec)
            => CheckpointReached?.Invoke(kmCount, lastKmSec, bonusSec);
        public static void RaiseSpeed(int gear, float speedKmh) => SpeedChanged?.Invoke(gear, speedKmh);
        public static void RaiseNitro(float norm01, bool active) => NitroChanged?.Invoke(norm01, active);
        public static void RaiseNearMiss(int points, int combo) => NearMissTriggered?.Invoke(points, combo);
        public static void RaiseCoins(int totalCoins) => CoinsChanged?.Invoke(totalCoins);
        public static void RaiseCameraMode(CameraViewMode mode) => CameraModeChanged?.Invoke(mode);
        public static void RaiseHeadlights(bool on) => HeadlightsToggled?.Invoke(on);
        public static void RaiseCrash() => Crashed?.Invoke();
    }
}

