using UnityEngine;

namespace JellyMine.Grid
{
    public enum GridCellState
    {
        Empty = 0,
        OreVein = 1,
        DropoffCart = 2,
        Deco = 3
    }

    public class GridCell
    {
        public int X { get; }
        public int Y { get; }
        public Vector3 WorldPosition { get; }
        public JellyOre CurrentOre { get; set; }
        public DecoObject CurrentDeco { get; set; }

        public bool isReserved;
        public bool isLockedWorkZone;
        public bool isDropoffCart;
        public bool isDecoOccupied;
        public int activeMinersCount;

        public GridCellState State
        {
            get
            {
                if (isDropoffCart)
                {
                    return GridCellState.DropoffCart;
                }

                if (CurrentOre != null)
                {
                    return GridCellState.OreVein;
                }

                if (CurrentDeco != null)
                {
                    return GridCellState.Deco;
                }

                return GridCellState.Empty;
            }
        }

        public bool IsEmpty => !isLockedWorkZone && CurrentOre == null && CurrentDeco == null;
        public bool HasOreVein => CurrentOre != null;
        public bool HasDeco => CurrentDeco != null;
        public bool CanPlaceDeco => !isLockedWorkZone && CurrentOre == null && CurrentDeco == null;

        public GridCell(int x, int y, Vector3 worldPosition)
        {
            X = x;
            Y = y;
            WorldPosition = worldPosition;
            CurrentOre = null;
            CurrentDeco = null;
            isReserved = false;
            isLockedWorkZone = false;
            isDropoffCart = false;
            isDecoOccupied = false;
            activeMinersCount = 0;
        }

        public void ClearDeco()
        {
            CurrentDeco = null;
            isDecoOccupied = false;
        }
    }
}
