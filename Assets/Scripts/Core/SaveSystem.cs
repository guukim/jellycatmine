using System;
using System.Collections.Generic;
using System.IO;
using JellyMine.Market;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace JellyMine.Core
{
    [Serializable]
    public class JellyMineSaveData
    {
        public long gold;
        public int strawberryCount;
        public int lemonCount;
        public int grapeCount;
        public int goldenCount;

        public string lastMarketRefreshHour;
        public float strawberryMultiplier = 1.0f;
        public float lemonMultiplier = 1.0f;
        public float grapeMultiplier = 1.0f;

        public List<float> strawberryHistory = new List<float>();
        public List<float> lemonHistory = new List<float>();
        public List<float> grapeHistory = new List<float>();
    }

    [DefaultExecutionOrder(-50)]
    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance { get; private set; }

        private const string SaveFileName = "jellymine_save.json";

        [Header("연결 참조")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private MarketManager marketManager;

        private bool _isResetting;

        public string SaveFilePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            ResolveManagers();
            LoadGame();
            SubscribeAutoSaveEvents();
        }

        private void Update()
        {
            if (WasF4Pressed())
            {
                ResetSaveAndGame();
            }
        }

        private void OnApplicationQuit()
        {
            if (!_isResetting)
            {
                SaveGame();
            }
        }

        private void OnDestroy()
        {
            UnsubscribeAutoSaveEvents();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void ResolveManagers()
        {
            if (gameManager == null)
            {
                gameManager = GameManager.Instance;
            }

            if (marketManager == null)
            {
                marketManager = MarketManager.Instance;
            }
        }

        private void SubscribeAutoSaveEvents()
        {
            if (gameManager != null)
            {
                gameManager.OnJelliesSold += HandleJelliesSold;
            }

            if (marketManager != null)
            {
                marketManager.OnMarketRefreshed += HandleMarketRefreshed;
            }
        }

        private void UnsubscribeAutoSaveEvents()
        {
            if (gameManager != null)
            {
                gameManager.OnJelliesSold -= HandleJelliesSold;
            }

            if (marketManager != null)
            {
                marketManager.OnMarketRefreshed -= HandleMarketRefreshed;
            }
        }

        private void HandleJelliesSold(int _, long __)
        {
            SaveGame();
        }

        private void HandleMarketRefreshed()
        {
            SaveGame();
        }

        public void SaveGame()
        {
            ResolveManagers();
            if (gameManager == null || marketManager == null)
            {
                return;
            }

            try
            {
                JellyMineSaveData data = new JellyMineSaveData
                {
                    gold = gameManager.Gold,
                    strawberryCount = gameManager.GetJellyCount(JellyType.Strawberry),
                    lemonCount = gameManager.GetJellyCount(JellyType.Lemon),
                    grapeCount = gameManager.GetJellyCount(JellyType.Grape),
                    goldenCount = gameManager.GetJellyCount(JellyType.Golden),
                    lastMarketRefreshHour = marketManager.LastRefreshHourKey,
                    strawberryMultiplier = marketManager.GetMultiplier(JellyType.Strawberry),
                    lemonMultiplier = marketManager.GetMultiplier(JellyType.Lemon),
                    grapeMultiplier = marketManager.GetMultiplier(JellyType.Grape),
                    strawberryHistory = marketManager.GetHistoryCopy(JellyType.Strawberry),
                    lemonHistory = marketManager.GetHistoryCopy(JellyType.Lemon),
                    grapeHistory = marketManager.GetHistoryCopy(JellyType.Grape)
                };

                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(SaveFilePath, json);
                Debug.Log($"[저장시스템] 게임 데이터 저장 완료 -> {SaveFilePath}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[저장시스템] 저장 중 오류가 발생했습니다: {ex.Message}");
            }
        }

        public bool LoadGame()
        {
            ResolveManagers();
            if (!File.Exists(SaveFilePath))
            {
                Debug.Log($"[저장시스템] 저장 파일이 없어 새 게임으로 시작합니다. ({SaveFilePath})");
                return false;
            }

            try
            {
                string json = File.ReadAllText(SaveFilePath);
                JellyMineSaveData data = JsonUtility.FromJson<JellyMineSaveData>(json);
                if (data == null)
                {
                    Debug.LogWarning("[저장시스템] 저장 파일이 비어 있어 새 게임으로 시작합니다.");
                    return false;
                }

                if (gameManager != null)
                {
                    gameManager.LoadState(
                        data.gold,
                        data.strawberryCount,
                        data.lemonCount,
                        data.grapeCount,
                        data.goldenCount);
                }

                if (marketManager != null)
                {
                    marketManager.LoadMarketState(
                        data.lastMarketRefreshHour,
                        data.strawberryMultiplier,
                        data.lemonMultiplier,
                        data.grapeMultiplier,
                        data.strawberryHistory,
                        data.lemonHistory,
                        data.grapeHistory);
                }

                Debug.Log($"[저장시스템] 저장 데이터 불러오기 완료! (골드: {data.gold:N0}, 마지막 시세 시각: {data.lastMarketRefreshHour})");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[저장시스템] 불러오기 중 오류가 발생했습니다: {ex.Message}");
                return false;
            }
        }

        public void ResetSaveAndGame()
        {
            _isResetting = true;
            try
            {
                if (File.Exists(SaveFilePath))
                {
                    File.Delete(SaveFilePath);
                }

                ResolveManagers();
                if (gameManager != null)
                {
                    gameManager.ResetState();
                }

                if (marketManager != null)
                {
                    marketManager.ResetMarketState();
                }

                Debug.Log("[저장시스템] [F4] 저장 파일을 삭제하고 게임을 초기화했습니다.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[저장시스템] 초기화 중 오류가 발생했습니다: {ex.Message}");
            }
            finally
            {
                _isResetting = false;
            }
        }

        private static bool WasF4Pressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.f4Key.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.F4);
#else
            return false;
#endif
        }
    }
}
