using System;
using System.Collections.Generic;

namespace JellyMine.Core
{
    public enum DecoFunctionType
    {
        Trampoline = 0,
        Cushion = 1,
        Bowl = 2
    }

    [Serializable]
    public struct ActiveFunctionSkinRecord
    {
        public DecoFunctionType functionType;
        public string skinId;

        public ActiveFunctionSkinRecord(DecoFunctionType functionType, string skinId)
        {
            this.functionType = functionType;
            this.skinId = skinId;
        }
    }

    public sealed class DecoSkinDefinition
    {
        public string SkinId { get; }
        public DecoFunctionType FunctionType { get; }
        public DecoType LegacyDecoType { get; }
        public string DisplayName { get; }
        public string ShortName { get; }
        public string Description { get; }
        public long Cost { get; }
        public string SpriteKey { get; }

        public DecoSkinDefinition(
            string skinId,
            DecoFunctionType functionType,
            DecoType legacyDecoType,
            string displayName,
            string shortName,
            string description,
            long cost,
            string spriteKey)
        {
            SkinId = skinId;
            FunctionType = functionType;
            LegacyDecoType = legacyDecoType;
            DisplayName = displayName;
            ShortName = shortName;
            Description = description;
            Cost = cost;
            SpriteKey = spriteKey;
        }
    }

    // 기능 타입(FunctionType)과 비주얼 스킨(SkinId / SpriteKey)을 분리 관리하는 확장형 카탈로그.
    // 추후 '딸기 케이크 트램펄린', '구름 침대' 등 신규 스킨 추가 시 Definitions에 항목과 스프라이트 키만 추가하면 됩니다.
    public static class DecoCatalog
    {
        public const string SkinIdPuddingTrampoline = "deco_trampoline_pudding";
        public const string SkinIdCatnipCushion = "deco_cushion_catnip";
        public const string SkinIdSnackBowl = "deco_bowl_snack";

        public static readonly DecoSkinDefinition[] AllSkins =
        {
            new DecoSkinDefinition(
                SkinIdPuddingTrampoline,
                DecoFunctionType.Trampoline,
                DecoType.PuddingTrampoline,
                "푸딩 트램펄린",
                "푸딩",
                "놀이(보잉~) → 랜덤 젤리 1~2개 보너스!",
                120L,
                "pudding_trampoline"),

            new DecoSkinDefinition(
                SkinIdCatnipCushion,
                DecoFunctionType.Cushion,
                DecoType.CatnipCushion,
                "캣닙 방석",
                "캣닙방석",
                "낮잠(Zzz) → 15초간 이동/채굴 속도 1.5배!",
                100L,
                "catnip_cushion"),

            new DecoSkinDefinition(
                SkinIdSnackBowl,
                DecoFunctionType.Bowl,
                DecoType.SnackBowl,
                "고양이 밥그릇",
                "밥그릇",
                "식사(냠냠) → 다음 2회 채굴 젤리 +1개!",
                110L,
                "snack_bowl")
        };

        private static Dictionary<string, DecoSkinDefinition> _byId;

        private static void EnsureLookup()
        {
            if (_byId != null)
            {
                return;
            }

            _byId = new Dictionary<string, DecoSkinDefinition>(AllSkins.Length);
            for (int i = 0; i < AllSkins.Length; i++)
            {
                _byId[AllSkins[i].SkinId] = AllSkins[i];
            }
        }

        public static DecoSkinDefinition GetBySkinId(string skinId)
        {
            EnsureLookup();
            if (!string.IsNullOrEmpty(skinId) && _byId.TryGetValue(skinId, out DecoSkinDefinition def))
            {
                return def;
            }

            return null;
        }

        public static DecoSkinDefinition GetDefaultForLegacyType(DecoType decoType)
        {
            for (int i = 0; i < AllSkins.Length; i++)
            {
                if (AllSkins[i].LegacyDecoType == decoType)
                {
                    return AllSkins[i];
                }
            }

            return AllSkins[0];
        }

        public static DecoSkinDefinition GetDefaultForFunction(DecoFunctionType functionType)
        {
            for (int i = 0; i < AllSkins.Length; i++)
            {
                if (AllSkins[i].FunctionType == functionType)
                {
                    return AllSkins[i];
                }
            }

            return AllSkins[0];
        }

        public static string GetDefaultSkinId(DecoType decoType)
        {
            return GetDefaultForLegacyType(decoType).SkinId;
        }

        public static DecoFunctionType GetFunctionType(DecoType decoType)
        {
            return GetDefaultForLegacyType(decoType).FunctionType;
        }

        public static DecoFunctionType GetFunctionType(string skinId, DecoType fallbackLegacyType)
        {
            DecoSkinDefinition def = GetBySkinId(skinId);
            return def != null ? def.FunctionType : GetFunctionType(fallbackLegacyType);
        }

        public static string ResolveSkinId(string skinId, DecoType fallbackLegacyType)
        {
            return GetBySkinId(skinId) != null ? skinId : GetDefaultSkinId(fallbackLegacyType);
        }

        public static string GetThemeCollectionId(IslandThemeType theme)
        {
            return $"theme_{theme}";
        }

        public static string GetPanelCollectionId(PanelType panel)
        {
            return $"panel_{panel}";
        }
    }
}
