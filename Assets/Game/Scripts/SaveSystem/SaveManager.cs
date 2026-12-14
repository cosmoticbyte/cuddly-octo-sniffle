using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using SheruBhai.Inventory;
using SheruBhai.Mission;
using UnityEngine;

namespace SheruBhai.SaveSystem
{
    [Serializable]
    public sealed class SaveData
    {
        public int version = 1;
        public int balance;
        public int totalEarned;
        public int totalSpent;
        public float hour;
        public float volume;
        public float energy = 100f;
        public float hunger = 85f;
        public float thirst = 85f;
        public bool hasPlayerTransform;
        public Vector3 playerPosition;
        public float playerYaw;
        public bool hasBikeTransform;
        public Vector3 bikePosition;
        public float bikeYaw;
        public string trackedMissionId;
        public long savedAtUnixSeconds;
        public List<InventorySlotData> inventory = new List<InventorySlotData>();
        public List<MissionProgress> missions = new List<MissionProgress>();
    }

    public sealed class SaveManager
    {
        [Serializable] private sealed class Envelope { public string payload; public string checksum; }
        private const int MaximumBytes = 1024 * 1024;
        public string SavePath { get; }
        public SaveManager(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory)) throw new ArgumentException("Save directory is required.");
            SavePath = Path.Combine(directory, "foundation-save.json");
        }

        public bool HasValidSave() => TryLoad(out _, out _);

        public bool DeleteSave()
        {
            bool deleted = false;
            try
            {
                if (File.Exists(SavePath)) { File.Delete(SavePath); deleted = true; }
                if (File.Exists(SavePath + ".bak")) { File.Delete(SavePath + ".bak"); deleted = true; }
                if (File.Exists(SavePath + ".tmp")) { File.Delete(SavePath + ".tmp"); }
                return deleted;
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                Debug.LogWarning(exception.Message);
                return false;
            }
        }

        public bool Save(SaveData data, out string error)
        {
            string temporary = SavePath + ".tmp";
            try
            {
                Validate(data);
                Directory.CreateDirectory(Path.GetDirectoryName(SavePath));
                string payload = JsonUtility.ToJson(data);
                string json = JsonUtility.ToJson(new Envelope { payload = payload, checksum = Hash(payload) });
                if (Encoding.UTF8.GetByteCount(json) > MaximumBytes) throw new InvalidDataException("Save exceeds size limit.");
                using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(json);
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                if (File.Exists(SavePath))
                {
                    // A corrupt primary must never overwrite a known-good backup.
                    string backup = Read(SavePath, out _, out _) ? SavePath + ".bak" : null;
                    File.Replace(temporary, SavePath, backup);
                }
                else File.Move(temporary, SavePath);
                error = null;
                return true;
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                error = exception.Message;
                return false;
            }
            finally
            {
                try { if (File.Exists(temporary)) File.Delete(temporary); }
                catch (Exception exception) when (IsStorageError(exception)) { Debug.LogWarning(exception.Message); }
            }
        }

        public bool TryLoad(out SaveData data, out string error)
        {
            if (Read(SavePath, out data, out error)) return true;
            string primaryError = error;
            if (Read(SavePath + ".bak", out data, out string backupError))
            {
                error = "Recovered backup: " + primaryError;
                return true;
            }
            error = primaryError + "; backup: " + backupError;
            return false;
        }

        private static bool Read(string path, out SaveData data, out string error)
        {
            data = null;
            try
            {
                if (!File.Exists(path)) throw new FileNotFoundException("No save at " + path);
                if (new FileInfo(path).Length > MaximumBytes) throw new InvalidDataException("Save too large.");
                var envelope = JsonUtility.FromJson<Envelope>(File.ReadAllText(path));
                if (envelope == null || string.IsNullOrEmpty(envelope.payload) || Hash(envelope.payload) != envelope.checksum)
                    throw new InvalidDataException("Save checksum mismatch.");
                var candidate = JsonUtility.FromJson<SaveData>(envelope.payload);
                if (candidate.inventory == null) candidate.inventory = new List<InventorySlotData>();
                Validate(candidate);
                data = candidate;
                error = null;
                return true;
            }
            catch (Exception exception) when (IsStorageError(exception)) { error = exception.Message; return false; }
        }

        public static void Validate(SaveData data)
        {
            if (data == null || data.version != 1 || data.balance < 0 || data.totalEarned < 0 || data.totalSpent < 0
                || !Finite(data.hour) || data.hour < 0f || data.hour >= 24f
                || !Finite(data.volume) || data.volume < 0f || data.volume > 1f
                || !Finite(data.energy) || data.energy < 0f || data.energy > 100f
                || !Finite(data.hunger) || data.hunger < 0f || data.hunger > 100f
                || !Finite(data.thirst) || data.thirst < 0f || data.thirst > 100f
                || !FiniteVec(data.playerPosition) || !Finite(data.playerYaw)
                || !FiniteVec(data.bikePosition) || !Finite(data.bikeYaw)
                || data.savedAtUnixSeconds < 0
                || data.missions == null)
                throw new InvalidDataException("Unsupported or invalid save data.");

            if (data.hasPlayerTransform && (Mathf.Abs(data.playerPosition.x) > 500f || Mathf.Abs(data.playerPosition.y) > 200f || Mathf.Abs(data.playerPosition.z) > 500f))
                throw new InvalidDataException("Saved player position out of world bounds.");

            if (data.hasBikeTransform && (Mathf.Abs(data.bikePosition.x) > 500f || Mathf.Abs(data.bikePosition.y) > 200f || Mathf.Abs(data.bikePosition.z) > 500f))
                throw new InvalidDataException("Saved vehicle position out of world bounds.");

            var ids = new HashSet<string>();
            foreach (var state in data.missions)
                if (state == null || string.IsNullOrWhiteSpace(state.id) || state.progress < 0 || state.paidReward < 0
                    || !Finite(state.elapsedGameHours) || state.elapsedGameHours < 0f || !ids.Add(state.id))
                    throw new InvalidDataException("Invalid mission state.");

            if (data.inventory != null)
            {
                var itemIds = new HashSet<string>();
                foreach (var slot in data.inventory)
                    if (slot == null || string.IsNullOrWhiteSpace(slot.id)
                        || slot.quantity <= 0 || slot.quantity > PlayerInventory.MaxStack
                        || !itemIds.Add(slot.id))
                        throw new InvalidDataException("Invalid inventory state.");
            }
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static bool FiniteVec(Vector3 v) => Finite(v.x) && Finite(v.y) && Finite(v.z);
        private static bool IsStorageError(Exception error) => error is IOException || error is UnauthorizedAccessException
            || error is ArgumentException || error is NotSupportedException || error is System.Security.SecurityException;
        private static string Hash(string text)
        {
            using (var sha = SHA256.Create()) return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(text)));
        }
    }
}
