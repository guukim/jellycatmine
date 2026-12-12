using UnityEngine;

namespace JellyMine.Core
{
    public enum JellyType
    {
        Strawberry = 0,
        Lemon = 1,
        Grape = 2,
        Golden = 3
    }

    public static class JellyMetadata
    {
        public static readonly JellyType[] MarketTypes =
        {
            JellyType.Strawberry,
            JellyType.Lemon,
            JellyType.Grape
        };

        public static string GetDisplayName(JellyType type)
        {
            switch (type)
            {
                case JellyType.Strawberry: return "딸기";
                case JellyType.Lemon: return "레몬";
                case JellyType.Grape: return "포도";
                case JellyType.Golden: return "황금";
                default: return type.ToString();
            }
        }

        public static int GetBasePrice(JellyType type)
        {
            switch (type)
            {
                case JellyType.Strawberry: return 10;
                case JellyType.Lemon: return 12;
                case JellyType.Grape: return 15;
                case JellyType.Golden: return 100;
                default: return 10;
            }
        }

        public static Color GetColor(JellyType type)
        {
            switch (type)
            {
                case JellyType.Strawberry: return new Color(0.96f, 0.34f, 0.45f, 1f);
                case JellyType.Lemon: return new Color(0.98f, 0.85f, 0.25f, 1f);
                case JellyType.Grape: return new Color(0.66f, 0.40f, 0.92f, 1f);
                case JellyType.Golden: return new Color(1.00f, 0.78f, 0.15f, 1f);
                default: return Color.white;
            }
        }
    }
}
