using System;
using UnityEngine;

namespace JellyMine.Core
{
    public enum CatType
    {
        Cheese = 0,
        Calico = 1,
        Black = 2
    }

    public enum DecoType
    {
        PuddingTrampoline = 0,
        CatnipCushion = 1,
        SnackBowl = 2
    }

    public enum IslandThemeType
    {
        SpringCherry = 0,
        StarryNight = 1,
        SweetBakery = 2
    }

    public enum PanelType
    {
        None = 0,
        SafetySign = 1,
        JellyBanner = 2,
        DangerSign = 3
    }

    [Serializable]
    public struct PlacedDecoRecord
    {
        public int x;
        public int y;
        public DecoType decoType;
        public string skinId;

        public PlacedDecoRecord(int x, int y, DecoType decoType, string skinId = null)
        {
            this.x = x;
            this.y = y;
            this.decoType = decoType;
            this.skinId = DecoCatalog.ResolveSkinId(skinId, decoType);
        }
    }

    public static class ShopCatalog
    {
        public static readonly CatType[] AllCatTypes =
        {
            CatType.Cheese,
            CatType.Calico,
            CatType.Black
        };

        public static readonly DecoType[] AllDecoTypes =
        {
            DecoType.PuddingTrampoline,
            DecoType.CatnipCushion,
            DecoType.SnackBowl
        };

        public static readonly IslandThemeType[] AllThemeTypes =
        {
            IslandThemeType.SpringCherry,
            IslandThemeType.StarryNight,
            IslandThemeType.SweetBakery
        };

        public static readonly PanelType[] BuyablePanelTypes =
        {
            PanelType.SafetySign,
            PanelType.JellyBanner,
            PanelType.DangerSign
        };

        public static string GetCatName(CatType type)
        {
            switch (type)
            {
                case CatType.Cheese: return "치즈냥";
                case CatType.Calico: return "삼색이";
                case CatType.Black: return "깜장이";
                default: return type.ToString();
            }
        }

        public static string GetCatDescription(CatType type)
        {
            switch (type)
            {
                case CatType.Cheese: return "성실한 기본 채굴·운반 고양이";
                case CatType.Calico: return "먹보: 10% 냠! → 10초 채굴 2배";
                case CatType.Black: return "폭탄마: 15% 펑! 3개 채굴 (3초 기절)";
                default: return string.Empty;
            }
        }

        public static long GetCatCost(CatType type)
        {
            switch (type)
            {
                case CatType.Cheese: return 100L;
                case CatType.Calico: return 150L;
                case CatType.Black: return 300L;
                default: return 100L;
            }
        }

        public static Color GetCatFallbackTint(CatType type)
        {
            return Color.white;
        }

        public static string GetDecoName(DecoType type)
        {
            switch (type)
            {
                case DecoType.PuddingTrampoline: return "푸딩 트램펄린";
                case DecoType.CatnipCushion: return "캣닙 방석";
                case DecoType.SnackBowl: return "고양이 밥그릇";
                default: return type.ToString();
            }
        }

        public static string GetDecoShortName(DecoType type)
        {
            switch (type)
            {
                case DecoType.PuddingTrampoline: return "푸딩";
                case DecoType.CatnipCushion: return "캣닙방석";
                case DecoType.SnackBowl: return "밥그릇";
                default: return type.ToString();
            }
        }

        public static string GetDecoDescription(DecoType type)
        {
            switch (type)
            {
                case DecoType.PuddingTrampoline: return "놀이(보잉~) → 랜덤 젤리 1~2개 보너스!";
                case DecoType.CatnipCushion: return "낮잠(Zzz) → 15초간 이동/채굴 속도 1.5배!";
                case DecoType.SnackBowl: return "식사(냠냠) → 다음 2회 채굴 젤리 +1개!";
                default: return string.Empty;
            }
        }

        public static long GetDecoCost(DecoType type)
        {
            switch (type)
            {
                case DecoType.PuddingTrampoline: return 120L;
                case DecoType.CatnipCushion: return 100L;
                case DecoType.SnackBowl: return 110L;
                default: return 100L;
            }
        }

        public static string GetThemeName(IslandThemeType type)
        {
            switch (type)
            {
                case IslandThemeType.SpringCherry: return "봄 벚꽃 섬";
                case IslandThemeType.StarryNight: return "별밤 광산 섬";
                case IslandThemeType.SweetBakery: return "스위트 베이커리";
                default: return type.ToString();
            }
        }

        public static string GetThemeDescription(IslandThemeType type)
        {
            switch (type)
            {
                case IslandThemeType.SpringCherry: return "포근한 벚꽃과 풀잎이 어우러진 기본 섬";
                case IslandThemeType.StarryNight: return "초승달 등불과 별빛이 반짝이는 밤의 광산";
                case IslandThemeType.SweetBakery: return "바삭한 와플과 생크림으로 꾸며진 달콤한 섬";
                default: return string.Empty;
            }
        }

        public static long GetThemeCost(IslandThemeType type)
        {
            switch (type)
            {
                case IslandThemeType.SpringCherry: return 0L;
                case IslandThemeType.StarryNight: return 200L;
                case IslandThemeType.SweetBakery: return 300L;
                default: return 0L;
            }
        }

        public static string GetPanelName(PanelType type)
        {
            switch (type)
            {
                case PanelType.SafetySign: return "안전제일";
                case PanelType.JellyBanner: return "젤리광산";
                case PanelType.DangerSign: return "폭발주의";
                default: return "없음";
            }
        }

        public static string GetPanelDescription(PanelType type)
        {
            switch (type)
            {
                case PanelType.SafetySign: return "안전모가 걸린 엉성한 나무 안전 간판";
                case PanelType.JellyBanner: return "리본으로 묶은 천 현수막 젤리광산 간판";
                case PanelType.DangerSign: return "반창고와 그을음이 묻은 폭발주의 경고판";
                default: return string.Empty;
            }
        }

        public static long GetPanelCost(PanelType type)
        {
            switch (type)
            {
                case PanelType.SafetySign: return 80L;
                case PanelType.JellyBanner: return 100L;
                case PanelType.DangerSign: return 120L;
                default: return 0L;
            }
        }

        public static long GetPickaxeUpgradeCost(int currentLevel)
        {
            int safeLevel = Mathf.Max(1, currentLevel);
            return safeLevel * 80L;
        }

        public static float GetPickaxeSpeedMultiplier(int level)
        {
            int safeLevel = Mathf.Max(1, level);
            return 1.0f + (safeLevel - 1) * 0.15f;
        }
    }
}
