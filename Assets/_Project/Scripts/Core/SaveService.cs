using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CockpitRacer.Core
{
    [Serializable]
    public class CarUpgradeData
    {
        public string carId;
        public int engineLevel;
        public int handlingLevel;
        public int nitroLevel;
    }

    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int coins = 300;
        public int bestScore = 0;
        public float bestDistanceKm = 0f;
        public string selectedCarId = "car_urban_s";
        public string selectedEnvId = "bridge_day";
        public int selectedMode = 0; // GameMode.TimeAttack
        public List<string> ownedCars = new List<string> { "car_urban_s" };
        public List<string> ownedEnvs = new List<string> { "bridge_day", "bridge_sunset" };
        public List<CarUpgradeData> upgrades = new List<CarUpgradeData>();

        public bool useTilt = false;
        public bool showTouchControls = true;
        public bool mirrorsEnabled = true;
        public float masterVolume = 0.85f;
    }

    public static class SaveService
    {
        public const int MaxUpgradeLevel = 5;
        private static SaveData _data;
        private static string SavePath => Path.Combine(Application.persistentDataPath, "cockpit_racer_save.json");

        public static SaveData Data
        {
            get
            {
                if (_data == null) Load();
                return _data;
            }
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    _data = JsonUtility.FromJson<SaveData>(json);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveService] Failed reading save, creating fresh profile: {e.Message}");
            }

            if (_data == null)
            {
                _data = new SaveData();
                Save();
            }

            if (_data.ownedCars == null || _data.ownedCars.Count == 0)
                _data.ownedCars = new List<string> { "car_urban_s" };
            if (_data.ownedEnvs == null || _data.ownedEnvs.Count == 0)
                _data.ownedEnvs = new List<string> { "bridge_day", "bridge_sunset" };
            if (_data.upgrades == null)
                _data.upgrades = new List<CarUpgradeData>();
        }

        public static void Save()
        {
            if (_data == null) return;
            try
            {
                string tmp = SavePath + ".tmp";
                string json = JsonUtility.ToJson(_data, true);
                File.WriteAllText(tmp, json);
                if (File.Exists(SavePath)) File.Delete(SavePath);
                File.Move(tmp, SavePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveService] Failed writing save: {e.Message}");
            }
        }

        public static bool IsCarOwned(string carId) => Data.ownedCars.Contains(carId);
        public static bool IsEnvOwned(string envId) => Data.ownedEnvs.Contains(envId);

        public static CarUpgradeData GetUpgrade(string carId)
        {
            var list = Data.upgrades;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].carId == carId) return list[i];
            }
            var entry = new CarUpgradeData { carId = carId };
            list.Add(entry);
            return entry;
        }

        public static int GetUpgradeLevel(string carId, UpgradeType type)
        {
            var u = GetUpgrade(carId);
            switch (type)
            {
                case UpgradeType.Engine: return u.engineLevel;
                case UpgradeType.Handling: return u.handlingLevel;
                case UpgradeType.Nitro: return u.nitroLevel;
                default: return 0;
            }
        }

        public static int GetUpgradeCost(int currentLevel)
        {
            return 100 + currentLevel * 120;
        }

        public static bool TryUpgradeCar(string carId, UpgradeType type)
        {
            int level = GetUpgradeLevel(carId, type);
            if (level >= MaxUpgradeLevel) return false;
            int cost = GetUpgradeCost(level);
            if (Data.coins < cost) return false;

            Data.coins -= cost;
            var u = GetUpgrade(carId);
            switch (type)
            {
                case UpgradeType.Engine: u.engineLevel++; break;
                case UpgradeType.Handling: u.handlingLevel++; break;
                case UpgradeType.Nitro: u.nitroLevel++; break;
            }
            Save();
            GameEvents.RaiseCoins(Data.coins);
            return true;
        }

        public static bool TryUnlockCar(string carId, int cost)
        {
            if (IsCarOwned(carId)) return true;
            if (Data.coins < cost) return false;
            Data.coins -= cost;
            Data.ownedCars.Add(carId);
            Data.selectedCarId = carId;
            Save();
            GameEvents.RaiseCoins(Data.coins);
            return true;
        }

        public static bool TryUnlockEnv(string envId, int cost)
        {
            if (IsEnvOwned(envId)) return true;
            if (Data.coins < cost) return false;
            Data.coins -= cost;
            Data.ownedEnvs.Add(envId);
            Data.selectedEnvId = envId;
            Save();
            GameEvents.RaiseCoins(Data.coins);
            return true;
        }

        public static void AddCoins(int amount)
        {
            if (amount <= 0) return;
            Data.coins += amount;
            Save();
            GameEvents.RaiseCoins(Data.coins);
        }

        public static void RecordRunStats(int score, float distanceKm)
        {
            bool dirty = false;
            if (score > Data.bestScore) { Data.bestScore = score; dirty = true; }
            if (distanceKm > Data.bestDistanceKm) { Data.bestDistanceKm = distanceKm; dirty = true; }
            if (dirty) Save();
        }
    }
}

