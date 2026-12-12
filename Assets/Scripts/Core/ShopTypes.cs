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

    [Serializable]
    public struct PlacedDecoRecord
    {
        public int x;
        public int y;
        public DecoType decoType;

        public PlacedDecoRecord(int x, int y, DecoType decoType)
        {
            this.x = x;
            this.y = y;
            this.decoType = decoType;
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
