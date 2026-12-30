using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace ArknightsAutoChess
{
    [Serializable]
    public sealed class AiProfile
    {
        public string Id = "";
        public string DisplayName = "";
        public string ApiBaseUrl = "https://api.deepseek.com/v1";
        public string ModelName = "deepseek-flash";
        public string ApiKey = "";
        public bool RememberApiKey = true;
        public int PersonaIndex = 0;
        public string CustomPersonaPrompt = "";
        public bool Selected = true;

        public AiProfile Clone()
        {
            return new AiProfile
            {
                Id = string.IsNullOrEmpty(Id) ? Guid.NewGuid().ToString("N") : Id,
                DisplayName = DisplayName ?? "",
                ApiBaseUrl = ApiBaseUrl ?? "https://api.deepseek.com/v1",
                ModelName = ModelName ?? "deepseek-flash",
                ApiKey = ApiKey ?? "",
                RememberApiKey = RememberApiKey,
                PersonaIndex = Mathf.Clamp(PersonaIndex, 0, PvAConfig.PersonaNames.Length - 1),
                CustomPersonaPrompt = CustomPersonaPrompt ?? "",
                Selected = Selected
            };
        }

        public string GetEffectiveName()
        {
            string dn = (DisplayName ?? "").Trim();
            if (!string.IsNullOrEmpty(dn)) return dn;
            return PvAConfig.FormatModelFriendlyName(ModelName);
        }
    }

    [Serializable]
    internal sealed class AiProfileListStorage
    {
        public List<AiProfile> Items = new List<AiProfile>();
    }

    [Serializable]
    public sealed class PvAConfig
    {
        public bool PvAMode;
        public int GameModeIndex; // 0 = PvE, 1 = PvA, 2 = AvA
        public bool IsPvAMode => GameModeIndex == 1;
        public bool IsAvAMode => GameModeIndex == 2;
        public bool EightPlayerLobby; // true = 8-player round-robin with shared card pool
        public int EightPlayerApiMode; // 0 = 全员API (default), 1 = 混合省流, 2 = 离线托管
        public bool UseOfflineBot;
        public string ApiBaseUrl = "https://api.deepseek.com/v1";
        public string ModelName = "deepseek-flash";
        public string ApiKey = "";
        public bool RememberApiKey = true;
        public int PersonaIndex = 0; // 0 = 毒舌嚣张, 1 = 阴阳怪气, 2 = 热血中二
        public int BluePersonaIndex = 0;
        public int RedPersonaIndex = 1;
        public float TimeoutSeconds = 25f;
        public bool UseSeparateRedModel;
        public string RedApiBaseUrl = "https://api.deepseek.com/v1";
        public string RedModelName = "deepseek-flash";
        public string RedApiKey = "";
        public bool AllowAvAInterventions = true;
        public string DisplayLabelOverride = "";
        public string CustomPersonaPrompt = "";
        public List<AiProfile> Profiles = new List<AiProfile>();

        public static readonly string[] PersonaNames = { "毒舌嚣张", "阴阳怪气", "热血中二" };

        private const string PrefPvAMode = "ZCC_PvA_Mode";
        private const string PrefGameMode = "ZCC_PvA_GameMode";
        private const string Pref8P = "ZCC_PvA_8P";
        private const string Pref8PApiMode = "ZCC_PvA_8PApiMode";
        private const string PrefOffline = "ZCC_PvA_Offline";
        private const string PrefBaseUrl = "ZCC_PvA_BaseUrl";
        private const string PrefModel = "ZCC_PvA_Model";
        private const string PrefRemember = "ZCC_PvA_RememberKey";
        private const string PrefKeyEnc = "ZCC_PvA_KeyEnc";
        private const string PrefPersona = "ZCC_PvA_Persona";
        private const string PrefBluePersona = "ZCC_AvA_BluePersona";
        private const string PrefRedPersona = "ZCC_AvA_RedPersona";
        private const string PrefTimeout = "ZCC_PvA_Timeout";
        private const string PrefAvABlackWhistle = "ZCC_AvA_BlackWhistle";
        private const string PrefPersonaPrompt = "ZCC_PvA_PersonaPrompt";
        private const string PrefProfilesJson = "ZCC_PvA_Profiles_v1";

        public void EnsureDefaultProfiles()
        {
            if (Profiles == null) Profiles = new List<AiProfile>();
            if (Profiles.Count == 0)
            {
                Profiles.Add(new AiProfile
                {
                    Id = Guid.NewGuid().ToString("N"),
                    DisplayName = "",
                    ApiBaseUrl = string.IsNullOrWhiteSpace(ApiBaseUrl) ? "https://api.deepseek.com/v1" : ApiBaseUrl.Trim(),
                    ModelName = string.IsNullOrWhiteSpace(ModelName) ? "deepseek-flash" : ModelName.Trim(),
                    ApiKey = (ApiKey ?? "").Trim(),
                    RememberApiKey = RememberApiKey,
                    PersonaIndex = Mathf.Clamp(PersonaIndex, 0, PersonaNames.Length - 1),
                    CustomPersonaPrompt = CustomPersonaPrompt ?? "",
                    Selected = true
                });
            }
            for (int i = 0; i < Profiles.Count; i++)
            {
                if (Profiles[i] == null) Profiles[i] = new AiProfile();
                if (string.IsNullOrEmpty(Profiles[i].Id)) Profiles[i].Id = Guid.NewGuid().ToString("N");
                Profiles[i].PersonaIndex = Mathf.Clamp(Profiles[i].PersonaIndex, 0, PersonaNames.Length - 1);
                if (Profiles[i].CustomPersonaPrompt == null) Profiles[i].CustomPersonaPrompt = "";
            }
        }

        public PvAConfig Clone()
        {
            var copy = new PvAConfig
            {
                PvAMode = PvAMode,
                GameModeIndex = Mathf.Clamp(GameModeIndex, 0, 2),
                EightPlayerLobby = EightPlayerLobby,
                EightPlayerApiMode = Mathf.Clamp(EightPlayerApiMode, 0, 2),
                UseOfflineBot = UseOfflineBot,
                ApiBaseUrl = ApiBaseUrl ?? "",
                ModelName = ModelName ?? "",
                ApiKey = ApiKey ?? "",
                RememberApiKey = RememberApiKey,
                PersonaIndex = Mathf.Clamp(PersonaIndex, 0, PersonaNames.Length - 1),
                BluePersonaIndex = Mathf.Clamp(BluePersonaIndex, 0, PersonaNames.Length - 1),
                RedPersonaIndex = Mathf.Clamp(RedPersonaIndex, 0, PersonaNames.Length - 1),
                TimeoutSeconds = Mathf.Clamp(TimeoutSeconds, 5f, 60f),
                UseSeparateRedModel = UseSeparateRedModel,
                RedApiBaseUrl = RedApiBaseUrl ?? "https://api.deepseek.com/v1",
                RedModelName = RedModelName ?? "deepseek-flash",
                RedApiKey = RedApiKey ?? "",
                AllowAvAInterventions = AllowAvAInterventions,
                DisplayLabelOverride = DisplayLabelOverride ?? "",
                CustomPersonaPrompt = CustomPersonaPrompt ?? "",
                Profiles = new List<AiProfile>()
            };
            if (Profiles != null)
            {
                for (int i = 0; i < Profiles.Count; i++)
                {
                    if (Profiles[i] != null) copy.Profiles.Add(Profiles[i].Clone());
                }
            }
            copy.EnsureDefaultProfiles();
            return copy;
        }

        public void CopyFrom(PvAConfig other)
        {
            if (other == null) return;
            GameModeIndex = Mathf.Clamp(other.GameModeIndex, 0, 2);
            PvAMode = GameModeIndex == 1;
            EightPlayerLobby = other.EightPlayerLobby;
            EightPlayerApiMode = Mathf.Clamp(other.EightPlayerApiMode, 0, 2);
            UseOfflineBot = other.UseOfflineBot;
            ApiBaseUrl = string.IsNullOrWhiteSpace(other.ApiBaseUrl) ? "https://api.deepseek.com/v1" : other.ApiBaseUrl.Trim();
            ModelName = string.IsNullOrWhiteSpace(other.ModelName) ? "deepseek-flash" : other.ModelName.Trim();
            ApiKey = (other.ApiKey ?? "").Trim();
            RememberApiKey = other.RememberApiKey;
            PersonaIndex = Mathf.Clamp(other.PersonaIndex, 0, PersonaNames.Length - 1);
            BluePersonaIndex = Mathf.Clamp(other.BluePersonaIndex, 0, PersonaNames.Length - 1);
            RedPersonaIndex = Mathf.Clamp(other.RedPersonaIndex, 0, PersonaNames.Length - 1);
            TimeoutSeconds = Mathf.Clamp(other.TimeoutSeconds, 5f, 60f);
            UseSeparateRedModel = other.UseSeparateRedModel;
            RedApiBaseUrl = string.IsNullOrWhiteSpace(other.RedApiBaseUrl) ? "https://api.deepseek.com/v1" : other.RedApiBaseUrl.Trim();
            RedModelName = string.IsNullOrWhiteSpace(other.RedModelName) ? "deepseek-flash" : other.RedModelName.Trim();
            RedApiKey = (other.RedApiKey ?? "").Trim();
            AllowAvAInterventions = other.AllowAvAInterventions;
            DisplayLabelOverride = other.DisplayLabelOverride ?? "";
            CustomPersonaPrompt = other.CustomPersonaPrompt ?? "";
            Profiles = new List<AiProfile>();
            if (other.Profiles != null)
            {
                for (int i = 0; i < other.Profiles.Count; i++)
                {
                    if (other.Profiles[i] != null) Profiles.Add(other.Profiles[i].Clone());
                }
            }
            EnsureDefaultProfiles();
            SyncLegacyFieldsFromPrimarySelected();
        }

        private void SyncLegacyFieldsFromPrimarySelected()
        {
            var sel = GetSelectedProfiles();
            if (sel.Count == 0) return;
            var p = sel[0];
            ApiBaseUrl = string.IsNullOrWhiteSpace(p.ApiBaseUrl) ? "https://api.deepseek.com/v1" : p.ApiBaseUrl.Trim();
            ModelName = string.IsNullOrWhiteSpace(p.ModelName) ? "deepseek-flash" : p.ModelName.Trim();
            ApiKey = (p.ApiKey ?? "").Trim();
            RememberApiKey = p.RememberApiKey;
            PersonaIndex = Mathf.Clamp(p.PersonaIndex, 0, PersonaNames.Length - 1);
            CustomPersonaPrompt = p.CustomPersonaPrompt ?? "";
        }

        public void LoadFromPrefs()
        {
            bool legacyPvA = PlayerPrefs.GetInt(PrefPvAMode, 0) == 1;
            GameModeIndex = Mathf.Clamp(PlayerPrefs.GetInt(PrefGameMode, legacyPvA ? 1 : 0), 0, 2);
            PvAMode = GameModeIndex == 1;
            EightPlayerLobby = PlayerPrefs.GetInt(Pref8P, 0) == 1;
            EightPlayerApiMode = Mathf.Clamp(PlayerPrefs.GetInt(Pref8PApiMode, 0), 0, 2);
            UseOfflineBot = PlayerPrefs.GetInt(PrefOffline, 0) == 1;
            ApiBaseUrl = PlayerPrefs.GetString(PrefBaseUrl, "https://api.deepseek.com/v1");
            ModelName = PlayerPrefs.GetString(PrefModel, "deepseek-flash");
            if (string.Equals((ModelName ?? "").Trim(), "deepseek-v4.1-flash-1214", StringComparison.OrdinalIgnoreCase))
            {
                ModelName = "deepseek-flash";
            }
            RememberApiKey = PlayerPrefs.GetInt(PrefRemember, 1) == 1;
            PersonaIndex = Mathf.Clamp(PlayerPrefs.GetInt(PrefPersona, 0), 0, PersonaNames.Length - 1);
            BluePersonaIndex = Mathf.Clamp(PlayerPrefs.GetInt(PrefBluePersona, 0), 0, PersonaNames.Length - 1);
            RedPersonaIndex = Mathf.Clamp(PlayerPrefs.GetInt(PrefRedPersona, 1), 0, PersonaNames.Length - 1);
            TimeoutSeconds = Mathf.Clamp(PlayerPrefs.GetFloat(PrefTimeout, 25f), 5f, 60f);
            AllowAvAInterventions = PlayerPrefs.GetInt(PrefAvABlackWhistle, 1) == 1;
            CustomPersonaPrompt = PlayerPrefs.GetString(PrefPersonaPrompt, "");

            string enc = PlayerPrefs.GetString(PrefKeyEnc, "");
            if (RememberApiKey && !string.IsNullOrEmpty(enc))
            {
                ApiKey = DecryptApiKey(enc);
            }
            else
            {
                ApiKey = "";
            }

            Profiles = new List<AiProfile>();
            string pJson = PlayerPrefs.GetString(PrefProfilesJson, "");
            if (!string.IsNullOrEmpty(pJson))
            {
                try
                {
                    var storage = JsonUtility.FromJson<AiProfileListStorage>(pJson);
                    if (storage != null && storage.Items != null)
                    {
                        for (int i = 0; i < storage.Items.Count; i++)
                        {
                            var raw = storage.Items[i];
                            if (raw == null) continue;
                            var p = raw.Clone();
                            if (string.Equals((p.ModelName ?? "").Trim(), "deepseek-v4.1-flash-1214", StringComparison.OrdinalIgnoreCase))
                                p.ModelName = "deepseek-flash";
                            p.ApiKey = (p.RememberApiKey && !string.IsNullOrEmpty(raw.ApiKey)) ? DecryptApiKey(raw.ApiKey) : "";
                            Profiles.Add(p);
                        }
                    }
                }
                catch { }
            }
            EnsureDefaultProfiles();
        }

        public void SaveToPrefs()
        {
            EnsureDefaultProfiles();
            SyncLegacyFieldsFromPrimarySelected();
            PvAMode = GameModeIndex == 1;
            PlayerPrefs.SetInt(PrefPvAMode, PvAMode ? 1 : 0);
            PlayerPrefs.SetInt(PrefGameMode, Mathf.Clamp(GameModeIndex, 0, 2));
            PlayerPrefs.SetInt(Pref8P, EightPlayerLobby ? 1 : 0);
            PlayerPrefs.SetInt(Pref8PApiMode, Mathf.Clamp(EightPlayerApiMode, 0, 2));
            PlayerPrefs.SetInt(PrefOffline, UseOfflineBot ? 1 : 0);
            PlayerPrefs.SetString(PrefBaseUrl, (ApiBaseUrl ?? "").Trim());
            PlayerPrefs.SetString(PrefModel, (ModelName ?? "").Trim());
            PlayerPrefs.SetInt(PrefRemember, RememberApiKey ? 1 : 0);
            PlayerPrefs.SetInt(PrefPersona, Mathf.Clamp(PersonaIndex, 0, PersonaNames.Length - 1));
            PlayerPrefs.SetInt(PrefBluePersona, Mathf.Clamp(BluePersonaIndex, 0, PersonaNames.Length - 1));
            PlayerPrefs.SetInt(PrefRedPersona, Mathf.Clamp(RedPersonaIndex, 0, PersonaNames.Length - 1));
            PlayerPrefs.SetFloat(PrefTimeout, Mathf.Clamp(TimeoutSeconds, 5f, 60f));
            PlayerPrefs.SetInt(PrefAvABlackWhistle, AllowAvAInterventions ? 1 : 0);
            PlayerPrefs.SetString(PrefPersonaPrompt, (CustomPersonaPrompt ?? "").Trim());

            if (RememberApiKey && !string.IsNullOrEmpty(ApiKey))
            {
                PlayerPrefs.SetString(PrefKeyEnc, EncryptApiKey(ApiKey));
            }
            else
            {
                PlayerPrefs.DeleteKey(PrefKeyEnc);
            }

            var storage = new AiProfileListStorage();
            for (int i = 0; i < Profiles.Count; i++)
            {
                var p = Profiles[i].Clone();
                p.ApiKey = (p.RememberApiKey && !string.IsNullOrEmpty(p.ApiKey)) ? EncryptApiKey(p.ApiKey) : "";
                storage.Items.Add(p);
            }
            PlayerPrefs.SetString(PrefProfilesJson, JsonUtility.ToJson(storage));
            PlayerPrefs.Save();
        }

        public bool IsUsingLiveApi()
        {
            if (UseOfflineBot) return false;
            string url = (ApiBaseUrl ?? "").Trim().ToLowerInvariant();
            bool isLocalOllama = url.Contains("localhost") || url.Contains("127.0.0.1");
            return isLocalOllama || !string.IsNullOrWhiteSpace(ApiKey);
        }

        public string GetChatCompletionsEndpoint()
        {
            string url = (ApiBaseUrl ?? "https://api.deepseek.com/v1").Trim().TrimEnd('/');
            if (url.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase))
                return url;
            return url + "/chat/completions";
        }

        public string GetPersonaName()
        {
            return PersonaNames[Mathf.Clamp(PersonaIndex, 0, PersonaNames.Length - 1)];
        }

        public static string GetPersonaNameByIndex(int idx)
        {
            return PersonaNames[Mathf.Clamp(idx, 0, PersonaNames.Length - 1)];
        }

        public static string GetPresetPersonaGuide(int idx)
        {
            switch (Mathf.Clamp(idx, 0, PersonaNames.Length - 1))
            {
                case 1:
                    return "阴阳怪气：客气礼貌里带刺，喜欢装惊讶、捧杀对手（如'哇，这波站位真有创意呢'）。";
                case 2:
                    return "热血中二：把对局当宿命决战，台词夸张燃向（如'吾之阵营叠层已至巅峰，接招吧！'）。";
                default:
                    return "毒舌嚣张：嘴硬自信、爱嘲讽对手运气与运营，赢了得瑟、输了找借口甩锅发牌员。";
            }
        }

        public string GetEffectivePersonaPrompt(int fallbackPersonaIdx = -1)
        {
            string custom = (CustomPersonaPrompt ?? "").Trim();
            if (!string.IsNullOrEmpty(custom)) return custom;
            return GetPresetPersonaGuide(fallbackPersonaIdx >= 0 ? fallbackPersonaIdx : PersonaIndex);
        }

        public static string FormatModelFriendlyName(string modelName)
        {
            string m = (modelName ?? "").Trim();
            if (string.IsNullOrEmpty(m)) return "LLM AI";
            string lower = m.ToLowerInvariant();
            if (lower.Contains("gemini-helium")) return "Gemini Helium";
            if (lower.Contains("deepseek-flash")) return "DeepSeek Flash";
            if (lower.Contains("deepseek-v4-pro")) return "DeepSeek v4 Pro";
            if (lower.Contains("deepseek-v4.1-flash")) return "DeepSeek v4.1 Flash";
            if (lower.Contains("deepseek-chat")) return "DeepSeek Chat";
            if (lower.Contains("deepseek-reasoner")) return "DeepSeek R1";
            if (m.Length > 20) return m.Substring(0, 20);
            return m;
        }

        public string GetDisplayLabel()
        {
            if (!IsUsingLiveApi()) return "本地策略AI";
            if (!string.IsNullOrWhiteSpace(DisplayLabelOverride)) return DisplayLabelOverride.Trim();
            return FormatModelFriendlyName(ModelName);
        }

        public List<AiProfile> GetSelectedProfiles()
        {
            EnsureDefaultProfiles();
            var sel = new List<AiProfile>();
            for (int i = 0; i < Profiles.Count; i++)
            {
                if (Profiles[i] != null && Profiles[i].Selected) sel.Add(Profiles[i]);
            }
            if (sel.Count == 0 && Profiles.Count > 0) sel.Add(Profiles[0]);
            return sel;
        }

        public PvAConfig BuildConfigForProfile(AiProfile p)
        {
            PvAConfig c = Clone();
            c.UseSeparateRedModel = false;
            if (p != null)
            {
                c.ApiBaseUrl = string.IsNullOrWhiteSpace(p.ApiBaseUrl) ? "https://api.deepseek.com/v1" : p.ApiBaseUrl.Trim();
                c.ModelName = string.IsNullOrWhiteSpace(p.ModelName) ? "deepseek-flash" : p.ModelName.Trim();
                c.ApiKey = (p.ApiKey ?? "").Trim();
                c.PersonaIndex = Mathf.Clamp(p.PersonaIndex, 0, PersonaNames.Length - 1);
                c.BluePersonaIndex = c.PersonaIndex;
                c.RedPersonaIndex = c.PersonaIndex;
                c.CustomPersonaPrompt = p.CustomPersonaPrompt ?? "";
                c.DisplayLabelOverride = p.GetEffectiveName();
            }
            return c;
        }

        public PvAConfig GetSideConfig(int sideIndex)
        {
            if (sideIndex == 1 && UseSeparateRedModel)
            {
                PvAConfig c = Clone();
                c.ApiBaseUrl = string.IsNullOrWhiteSpace(RedApiBaseUrl) ? "https://api.deepseek.com/v1" : RedApiBaseUrl.Trim();
                c.ModelName = string.IsNullOrWhiteSpace(RedModelName) ? "deepseek-flash" : RedModelName.Trim();
                c.ApiKey = (RedApiKey ?? "").Trim();
                c.DisplayLabelOverride = FormatModelFriendlyName(c.ModelName);
                c.UseSeparateRedModel = false;
                return c;
            }
            var sel = GetSelectedProfiles();
            if (sel.Count > 0)
            {
                var p = sideIndex < sel.Count ? sel[sideIndex] : sel[0];
                return BuildConfigForProfile(p);
            }
            return this;
        }

        public string GetAvASideDisplayName(int sideIndex, string otherSideLabel = null)
        {
            string selfLbl = GetSideConfig(sideIndex).GetDisplayLabel();
            string other = !string.IsNullOrEmpty(otherSideLabel)
                ? otherSideLabel
                : GetSideConfig(sideIndex == 0 ? 1 : 0).GetDisplayLabel();
            if (string.Equals(selfLbl, other, StringComparison.OrdinalIgnoreCase))
                return $"{selfLbl} {(sideIndex == 0 ? "01" : "02")}";
            return selfLbl;
        }

        public PvAConfig GetLobbySeatConfig(int aiSeatOrdinal)
        {
            var sel = GetSelectedProfiles();
            if (sel.Count == 0) return Clone();
            return BuildConfigForProfile(sel[Mathf.Abs(aiSeatOrdinal) % sel.Count]);
        }

        public string GetLobbySeatName(int aiSeatOrdinal, int totalAiSeats)
        {
            var sel = GetSelectedProfiles();
            if (sel.Count == 0) return $"AI {aiSeatOrdinal + 1:00}";
            int total = Mathf.Max(1, totalAiSeats);
            string baseName = sel[Mathf.Abs(aiSeatOrdinal) % sel.Count].GetEffectiveName();
            int sameCount = 0;
            int myOccurrence = 0;
            for (int i = 0; i < total; i++)
            {
                string n = sel[i % sel.Count].GetEffectiveName();
                if (string.Equals(n, baseName, StringComparison.OrdinalIgnoreCase))
                {
                    sameCount++;
                    if (i == aiSeatOrdinal) myOccurrence = sameCount;
                }
            }
            if (sameCount > 1) return $"{baseName} {myOccurrence:00}";
            return baseName;
        }

        private static byte[] DeriveAesKey()
        {
            string seed = (SystemInfo.deviceUniqueIdentifier ?? "zcc_local") + "|ZCC_PvA_v1";
            using (var sha = SHA256.Create())
            {
                return sha.ComputeHash(Encoding.UTF8.GetBytes(seed));
            }
        }

        public static string EncryptApiKey(string plain)
        {
            if (string.IsNullOrEmpty(plain)) return "";
            try
            {
                byte[] key = DeriveAesKey();
                byte[] plainBytes = Encoding.UTF8.GetBytes(plain);
                using (var aes = Aes.Create())
                {
                    aes.Key = key;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;
                    aes.GenerateIV();
                    byte[] iv = aes.IV;
                    using (var ms = new MemoryStream())
                    {
                        ms.Write(iv, 0, iv.Length);
                        using (var cs = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
                        {
                            cs.Write(plainBytes, 0, plainBytes.Length);
                            cs.FlushFinalBlock();
                        }
                        return Convert.ToBase64String(ms.ToArray());
                    }
                }
            }
            catch
            {
                return "";
            }
        }

        public static string DecryptApiKey(string cipherBase64)
        {
            if (string.IsNullOrEmpty(cipherBase64)) return "";
            try
            {
                byte[] all = Convert.FromBase64String(cipherBase64);
                if (all.Length <= 16) return "";
                byte[] iv = new byte[16];
                Array.Copy(all, 0, iv, 0, 16);
                byte[] key = DeriveAesKey();
                using (var aes = Aes.Create())
                {
                    aes.Key = key;
                    aes.IV = iv;
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;
                    using (var ms = new MemoryStream(all, 16, all.Length - 16))
                    using (var cs = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Read))
                    using (var sr = new StreamReader(cs, Encoding.UTF8))
                    {
                        return sr.ReadToEnd();
                    }
                }
            }
            catch
            {
                return "";
            }
        }
    }

    public static class MiniJson
    {
        public static object Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            int idx = 0;
            return ParseValue(json, ref idx);
        }

        public static Dictionary<string, object> ExtractJsonObject(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            string s = raw.Trim();

            // Strip <think>...</think> blocks emitted by reasoning models
            s = Regex.Replace(s, @"<think>[\s\S]*?</think>", "", RegexOptions.IgnoreCase).Trim();

            // Strip markdown ```json ... ``` fences
            if (s.StartsWith("```"))
            {
                int firstNl = s.IndexOf('\n');
                if (firstNl >= 0) s = s.Substring(firstNl + 1);
                int lastFence = s.LastIndexOf("```", StringComparison.Ordinal);
                if (lastFence >= 0) s = s.Substring(0, lastFence);
                s = s.Trim();
            }

            // Locate outermost balanced JSON object { ... }
            int start = s.IndexOf('{');
            if (start < 0) return null;
            int depth = 0;
            bool inStr = false;
            bool escape = false;
            int end = -1;
            for (int i = start; i < s.Length; i++)
            {
                char ch = s[i];
                if (escape) { escape = false; continue; }
                if (ch == '\\' && inStr) { escape = true; continue; }
                if (ch == '"') { inStr = !inStr; continue; }
                if (inStr) continue;
                if (ch == '{') depth++;
                else if (ch == '}')
                {
                    depth--;
                    if (depth == 0) { end = i; break; }
                }
            }
            if (end <= start) return null;
            string slice = s.Substring(start, end - start + 1);
            return Parse(slice) as Dictionary<string, object>;
        }

        public static string Escape(string s)
        {
            if (s == null) return "\"\"";
            var sb = new StringBuilder(s.Length + 8);
            sb.Append('"');
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < ' ')
                            sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else
                            sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }

        public static string GetString(Dictionary<string, object> dict, string key, string fallback = "")
        {
            if (dict == null || !dict.TryGetValue(key, out object v) || v == null) return fallback;
            return v is string str ? str : Convert.ToString(v, CultureInfo.InvariantCulture);
        }

        public static int GetInt(Dictionary<string, object> dict, string key, int fallback = 0)
        {
            if (dict == null || !dict.TryGetValue(key, out object v) || v == null) return fallback;
            if (v is double d) return (int)Math.Round(d);
            if (v is int i) return i;
            if (v is long l) return (int)l;
            if (int.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out int p)) return p;
            if (double.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out double dp)) return (int)Math.Round(dp);
            return fallback;
        }

        public static bool GetBool(Dictionary<string, object> dict, string key, bool fallback = false)
        {
            if (dict == null || !dict.TryGetValue(key, out object v) || v == null) return fallback;
            if (v is bool b) return b;
            string s = Convert.ToString(v, CultureInfo.InvariantCulture).Trim().ToLowerInvariant();
            if (s == "true" || s == "1") return true;
            if (s == "false" || s == "0") return false;
            return fallback;
        }

        private static void SkipWs(string s, ref int i)
        {
            while (i < s.Length)
            {
                char c = s[i];
                if (c == ' ' || c == '\t' || c == '\r' || c == '\n') i++;
                else break;
            }
        }

        private static object ParseValue(string s, ref int i)
        {
            SkipWs(s, ref i);
            if (i >= s.Length) return null;
            char c = s[i];
            if (c == '{') return ParseObject(s, ref i);
            if (c == '[') return ParseArray(s, ref i);
            if (c == '"') return ParseString(s, ref i);
            if (c == 't' && MatchLit(s, ref i, "true")) return true;
            if (c == 'f' && MatchLit(s, ref i, "false")) return false;
            if (c == 'n' && MatchLit(s, ref i, "null")) return null;
            return ParseNumber(s, ref i);
        }

        private static bool MatchLit(string s, ref int i, string lit)
        {
            if (i + lit.Length > s.Length) return false;
            for (int k = 0; k < lit.Length; k++)
                if (s[i + k] != lit[k]) return false;
            i += lit.Length;
            return true;
        }

        private static Dictionary<string, object> ParseObject(string s, ref int i)
        {
            var dict = new Dictionary<string, object>(StringComparer.Ordinal);
            i++; // '{'
            while (i < s.Length)
            {
                SkipWs(s, ref i);
                if (i >= s.Length) break;
                if (s[i] == '}') { i++; break; }
                string key = ParseString(s, ref i);
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ':') i++;
                object val = ParseValue(s, ref i);
                if (key != null) dict[key] = val;
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ',') i++;
            }
            return dict;
        }

        private static List<object> ParseArray(string s, ref int i)
        {
            var list = new List<object>();
            i++; // '['
            while (i < s.Length)
            {
                SkipWs(s, ref i);
                if (i >= s.Length) break;
                if (s[i] == ']') { i++; break; }
                list.Add(ParseValue(s, ref i));
                SkipWs(s, ref i);
                if (i < s.Length && s[i] == ',') i++;
            }
            return list;
        }

        private static string ParseString(string s, ref int i)
        {
            SkipWs(s, ref i);
            if (i >= s.Length || s[i] != '"') return "";
            i++; // opening '"'
            var sb = new StringBuilder();
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') break;
                if (c == '\\' && i < s.Length)
                {
                    char esc = s[i++];
                    switch (esc)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (i + 4 <= s.Length)
                            {
                                string hex = s.Substring(i, 4);
                                if (int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int code))
                                    sb.Append((char)code);
                                i += 4;
                            }
                            break;
                        default: sb.Append(esc); break;
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private static double ParseNumber(string s, ref int i)
        {
            int start = i;
            while (i < s.Length)
            {
                char c = s[i];
                if ((c >= '0' && c <= '9') || c == '-' || c == '+' || c == '.' || c == 'e' || c == 'E') i++;
                else break;
            }
            if (i <= start) { i++; return 0d; }
            string tok = s.Substring(start, i - start);
            double.TryParse(tok, NumberStyles.Float, CultureInfo.InvariantCulture, out double val);
            return val;
        }
    }

    public static class PvAAiClient
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [StructLayout(LayoutKind.Sequential)]
        private struct WinHttpCurrentUserIEProxyConfig
        {
            public int fAutoDetect;
            public IntPtr lpszAutoConfigUrl;
            public IntPtr lpszProxy;
            public IntPtr lpszProxyBypass;
        }

        [DllImport("winhttp.dll", SetLastError = true)]
        private static extern bool WinHttpGetIEProxyConfigForCurrentUser(ref WinHttpCurrentUserIEProxyConfig proxyConfig);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr GlobalFree(IntPtr hMem);

        private static string TryReadWindowsIEProxyServer()
        {
            var cfg = new WinHttpCurrentUserIEProxyConfig();
            try
            {
                if (!WinHttpGetIEProxyConfigForCurrentUser(ref cfg)) return null;
                return cfg.lpszProxy != IntPtr.Zero ? Marshal.PtrToStringUni(cfg.lpszProxy) : null;
            }
            catch { return null; }
            finally
            {
                if (cfg.lpszAutoConfigUrl != IntPtr.Zero) GlobalFree(cfg.lpszAutoConfigUrl);
                if (cfg.lpszProxy != IntPtr.Zero) GlobalFree(cfg.lpszProxy);
                if (cfg.lpszProxyBypass != IntPtr.Zero) GlobalFree(cfg.lpszProxyBypass);
            }
        }
#endif

        private static IWebProxy ResolveProxyForUri(Uri uri, bool isWindows)
        {
            if (uri == null || uri.IsLoopback) return null;
            try
            {
                IWebProxy defProxy = WebRequest.DefaultWebProxy;
                if (defProxy != null && !defProxy.IsBypassed(uri))
                {
                    Uri mapped = defProxy.GetProxy(uri);
                    if (mapped != null && !Uri.Equals(mapped, uri))
                    {
                        return defProxy;
                    }
                }
            }
            catch { }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (isWindows)
            {
                try
                {
                    string server = TryReadWindowsIEProxyServer();
                    if (!string.IsNullOrWhiteSpace(server))
                    {
                        string chosen = server.Trim();
                        if (chosen.Contains("="))
                        {
                            string scheme = uri.Scheme.ToLowerInvariant();
                            string httpVal = null;
                            string httpsVal = null;
                            foreach (var part in chosen.Split(';'))
                            {
                                var kv = part.Split(new[] { '=' }, 2);
                                if (kv.Length != 2) continue;
                                string k = kv[0].Trim().ToLowerInvariant();
                                string v = kv[1].Trim();
                                if (k == "https") httpsVal = v;
                                else if (k == "http") httpVal = v;
                            }
                            chosen = (scheme == "https" && !string.IsNullOrEmpty(httpsVal)) ? httpsVal : (!string.IsNullOrEmpty(httpVal) ? httpVal : "");
                        }
                        if (!string.IsNullOrWhiteSpace(chosen))
                        {
                            if (!chosen.Contains("://")) chosen = "http://" + chosen;
                            if (Uri.TryCreate(chosen, UriKind.Absolute, out Uri proxyUri))
                            {
                                return new WebProxy(proxyUri);
                            }
                        }
                    }
                }
                catch { }
            }
#endif
            return null;
        }

        public static IEnumerator RequestChatCompletion(
            PvAConfig cfg,
            string systemPrompt,
            string userPrompt,
            float temperature,
            int maxTokens,
            Action<bool, string, string> onDone)
        {
            if (cfg == null)
            {
                onDone?.Invoke(false, "", "配置为空");
                yield break;
            }

            string endpoint = cfg.GetChatCompletionsEndpoint();
            string apiKey = (cfg.ApiKey ?? "").Trim();
            string modelName = cfg.ModelName;
            int timeoutSec = Mathf.Clamp(Mathf.CeilToInt(cfg.TimeoutSeconds), 5, 60);
            bool isWindows = Application.platform == RuntimePlatform.WindowsEditor ||
                             Application.platform == RuntimePlatform.WindowsPlayer;

            var task = Task.Run(() =>
            {
                bool ok = false;
                string content = "";
                string errorMsg = "";

                if (!Uri.TryCreate(endpoint, UriKind.Absolute, out Uri uri))
                {
                    return (false, "", "无效的 API Base URL");
                }

                IWebProxy proxy = ResolveProxyForUri(uri, isWindows);

                for (int attempt = 0; attempt < 2; attempt++)
                {
                    bool useJsonFormat = attempt == 0;
                    bool disableThinking = attempt == 0;
                    string payload = BuildPayload(modelName, systemPrompt, userPrompt, temperature, maxTokens, useJsonFormat, disableThinking);
                    byte[] bodyBytes = Encoding.UTF8.GetBytes(payload);

                    try
                    {
                        var req = (HttpWebRequest)WebRequest.Create(uri);
                        req.Method = "POST";
                        req.ContentType = "application/json; charset=utf-8";
                        req.ContentLength = bodyBytes.Length;
                        req.Timeout = timeoutSec * 1000;
                        req.ReadWriteTimeout = timeoutSec * 1000;
                        req.KeepAlive = !uri.IsLoopback;
                        req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                        req.Proxy = proxy;
                        if (!string.IsNullOrEmpty(apiKey))
                        {
                            req.Headers[HttpRequestHeader.Authorization] = "Bearer " + apiKey;
                        }

                        using (var reqStream = req.GetRequestStream())
                        {
                            reqStream.Write(bodyBytes, 0, bodyBytes.Length);
                        }

                        using (var resp = (HttpWebResponse)req.GetResponse())
                        using (var respStream = resp.GetResponseStream())
                        using (var sr = new StreamReader(respStream, Encoding.UTF8))
                        {
                            string respText = sr.ReadToEnd();
                            var parsed = MiniJson.Parse(respText) as Dictionary<string, object>;
                            if (parsed != null && parsed.TryGetValue("choices", out object choicesObj) && choicesObj is List<object> choices && choices.Count > 0)
                            {
                                if (choices[0] is Dictionary<string, object> ch0 && ch0.TryGetValue("message", out object msgObj) && msgObj is Dictionary<string, object> msg)
                                {
                                    content = MiniJson.GetString(msg, "content", "");
                                    if (!string.IsNullOrWhiteSpace(content))
                                    {
                                        ok = true;
                                        break;
                                    }
                                }
                            }
                            errorMsg = "响应缺少 choices[0].message.content";
                            break;
                        }
                    }
                    catch (WebException wex)
                    {
                        long code = 0;
                        string errBody = "";
                        if (wex.Response is HttpWebResponse errResp)
                        {
                            code = (long)errResp.StatusCode;
                            try
                            {
                                using (var es = errResp.GetResponseStream())
                                using (var sr = new StreamReader(es, Encoding.UTF8))
                                {
                                    errBody = sr.ReadToEnd();
                                }
                            }
                            catch { }
                        }

                        if (attempt == 0 && code == 400 && !string.IsNullOrEmpty(errBody) &&
                            (errBody.IndexOf("response_format", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             errBody.IndexOf("thinking", StringComparison.OrdinalIgnoreCase) >= 0))
                        {
                            continue;
                        }

                        if (code == 401 || code == 403) errorMsg = $"认证失败 (HTTP {code})，请检查 API Key";
                        else if (code == 404) errorMsg = "接口或模型不存在 (HTTP 404)，请检查 Base URL / 模型名";
                        else if (code == 429) errorMsg = "触发限流或额度不足 (HTTP 429)";
                        else if (code > 0) errorMsg = $"HTTP {code}: {wex.Message}";
                        else if (wex.Status == WebExceptionStatus.Timeout) errorMsg = "请求超时";
                        else errorMsg = $"网络错误: {wex.Message}";
                        break;
                    }
                    catch (Exception ex)
                    {
                        errorMsg = $"网络或超时错误: {ex.Message}";
                        break;
                    }
                }

                return (ok, content, errorMsg);
            });

            while (!task.IsCompleted)
            {
                yield return null;
            }

            if (task.IsFaulted)
            {
                string msg = task.Exception != null ? task.Exception.GetBaseException().Message : "请求异常";
                onDone?.Invoke(false, "", $"网络或超时错误: {msg}");
                yield break;
            }

            var result = task.Result;
            onDone?.Invoke(result.Item1, result.Item2, result.Item3);
        }

        public static IEnumerator TestConnection(PvAConfig cfg, Action<bool, string, string> onDone)
        {
            if (cfg == null)
            {
                onDone?.Invoke(false, "配置为空", "");
                yield break;
            }

            string persona = cfg.GetEffectivePersonaPrompt();
            string sys = $"你是自走棋游戏《舟铲铲》里的拟人化AI对手，发言性格要求：{persona}" +
                         "请严格只输出一个JSON对象：{\"trash_talk\":\"一句20~40字符合发言性格、不带脏话的中文开场发言\"}。";
            string usr = "连接测试成功，现在向人类玩家说一句开场发言！";

            float t0 = Time.realtimeSinceStartup;
            bool ok = false;
            string content = "";
            string err = "";
            yield return RequestChatCompletion(cfg, sys, usr, 0.85f, 160, (s, c, e) =>
            {
                ok = s;
                content = c;
                err = e;
            });
            int ms = Mathf.RoundToInt((Time.realtimeSinceStartup - t0) * 1000f);

            if (!ok)
            {
                onDone?.Invoke(false, $"连接失败 ({ms}ms)：{err}", "");
                yield break;
            }

            var obj = MiniJson.ExtractJsonObject(content);
            string line = obj != null ? MiniJson.GetString(obj, "trash_talk", "") : content.Trim();
            if (line.Length > 80) line = line.Substring(0, 80);
            if (string.IsNullOrWhiteSpace(line)) line = "连接成功，准备接受制裁吧！";
            onDone?.Invoke(true, $"连接成功 ({ms}ms) · {cfg.ModelName}", line);
        }

        public static IEnumerator RequestStrategyInterview(
            PvAConfig cfg,
            string sideLabel,
            int personaIdx,
            string matchContext,
            string playerQuestion,
            Action<bool, string> onDone)
        {
            if (cfg == null || !cfg.IsUsingLiveApi())
            {
                onDone?.Invoke(false, "");
                yield break;
            }
            string persona = cfg.GetEffectivePersonaPrompt(personaIdx);
            string sys = $"你是自走棋《舟铲铲》AvA 斗蛐蛐赛场上的【{sideLabel}】，发言性格要求：{persona}" +
                         "场下人类观众兼裁判正在采访你，请用符合该发言性格的口吻回答（可以评价局势、介绍体系或回应对手，不带脏话），" +
                         "严格只输出JSON：{\"reply\":\"30~65字以内的拟人化中文回答\"}。";
            string usr = $"当前赛况：{matchContext}\n观众提问：{playerQuestion}";
            bool ok = false;
            string content = "";
            yield return RequestChatCompletion(cfg, sys, usr, 0.85f, 220, (s, c, e) =>
            {
                ok = s;
                content = c;
            });
            if (!ok)
            {
                onDone?.Invoke(false, "");
                yield break;
            }
            var obj = MiniJson.ExtractJsonObject(content);
            string reply = obj != null ? MiniJson.GetString(obj, "reply", "") : content.Trim();
            if (reply.Length > 100) reply = reply.Substring(0, 100);
            onDone?.Invoke(!string.IsNullOrWhiteSpace(reply), reply);
        }

        public static IEnumerator RequestSpectatorMessageReply(
            PvAConfig cfg,
            string sideLabel,
            int personaIdx,
            string stateJson,
            string spectatorMsg,
            bool canActNow,
            Action<bool, string, string, List<Dictionary<string, object>>> onDone)
        {
            if (cfg == null || !cfg.IsUsingLiveApi())
            {
                onDone?.Invoke(false, "ignore", "", null);
                yield break;
            }
            string persona = cfg.GetEffectivePersonaPrompt(personaIdx);
            string actRule = canActNow
                ? "当前处于备战阶段，你可以自行判断是否采纳建议。若决定 obey 或 partial，请在 actions 中输出 1~4 条可执行操作（op 可选 buy/buy_xp/refresh/sell/deploy/bench/move）；若决定 ignore（拒绝/吐槽回去），actions 必须为空数组 []。"
                : "当前处于交战阶段，无法操作商店，只能表态并回应观众（decision 可为 obey/partial/ignore 表示是否记住下回合参考，actions 必须为空数组 []）。";
            string sys =
                $"你是《舟铲铲》AvA 竞猜赛场上的【{sideLabel}】。发言性格要求：{persona}\n" +
                "一位场下观众刚刚点名给你发了吐槽/建议。你有完全自主权：可以听话照做(obey)、部分听取(partial)或直接拒绝/怼回去(ignore)。\n" +
                actRule + "\n" +
                "严格只输出一个JSON对象：{\"decision\":\"obey|partial|ignore\",\"reply\":\"18~60字符合发言性格、有梗不带脏话的拟人化回复\",\"actions\":[]}";
            string usr = $"当前盘面状态：{stateJson}\n观众点名消息：{spectatorMsg}";

            bool ok = false;
            string content = "";
            yield return RequestChatCompletion(cfg, sys, usr, 0.85f, 360, (s, c, e) =>
            {
                ok = s;
                content = c;
            });
            if (!ok)
            {
                onDone?.Invoke(false, "ignore", "", null);
                yield break;
            }
            var obj = MiniJson.ExtractJsonObject(content);
            if (obj == null)
            {
                string raw = content.Trim();
                if (raw.Length > 70) raw = raw.Substring(0, 70);
                onDone?.Invoke(!string.IsNullOrWhiteSpace(raw), "ignore", raw, null);
                yield break;
            }
            string decision = MiniJson.GetString(obj, "decision", "ignore").Trim().ToLowerInvariant();
            if (decision != "obey" && decision != "partial" && decision != "ignore") decision = "ignore";
            string reply = MiniJson.GetString(obj, "reply", "").Trim();
            if (reply.Length > 90) reply = reply.Substring(0, 90);
            List<Dictionary<string, object>> actions = null;
            if (canActNow && decision != "ignore" && obj.TryGetValue("actions", out object actsObj) && actsObj is List<object> acts)
            {
                actions = new List<Dictionary<string, object>>();
                for (int i = 0; i < acts.Count && i < 6; i++)
                    if (acts[i] is Dictionary<string, object> d) actions.Add(d);
            }
            onDone?.Invoke(!string.IsNullOrWhiteSpace(reply), decision, reply, actions);
        }

        private static string BuildPayload(string model, string systemPrompt, string userPrompt, float temperature, int maxTokens, bool includeResponseFormat, bool disableThinking)
        {
            string m = string.IsNullOrWhiteSpace(model) ? "deepseek-flash" : model.Trim();
            string mLower = m.ToLowerInvariant();
            var sb = new StringBuilder(1024);
            sb.Append('{');
            sb.Append("\"model\":").Append(MiniJson.Escape(m));
            sb.Append(",\"temperature\":").Append(temperature.ToString("0.00", CultureInfo.InvariantCulture));
            sb.Append(",\"max_tokens\":").Append(Mathf.Clamp(maxTokens, 64, 2000));
            if (includeResponseFormat)
            {
                sb.Append(",\"response_format\":{\"type\":\"json_object\"}");
            }
            if (disableThinking && (mLower.StartsWith("deepseek-flash") || mLower.StartsWith("deepseek-v4")))
            {
                sb.Append(",\"thinking\":{\"type\":\"disabled\"}");
            }
            sb.Append(",\"messages\":[");
            sb.Append("{\"role\":\"system\",\"content\":").Append(MiniJson.Escape(systemPrompt ?? "")).Append('}');
            sb.Append(",{\"role\":\"user\",\"content\":").Append(MiniJson.Escape(userPrompt ?? "")).Append('}');
            sb.Append("]}");
            return sb.ToString();
        }
    }
}
