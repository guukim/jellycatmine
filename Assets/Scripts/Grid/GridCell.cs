using UnityEngine;

namespace JellyMine.Grid
{
    public enum GridCellState
    {
        Empty = 0,
        Ore = 1,
        Deco = 2
    }

    public class GridCell
    {
        public int X { get; }
        public int Y { get; }
        public Vector3 WorldPosition { get; }
        public JellyOre CurrentOre { get; set; }
        public DecoObject CurrentDeco { get; set; }

        public bool isReserved;
        public bool isDecoOccupied;

        public GridCellState State
        {
            get
            {
                if (CurrentDeco != null)
                {
                    return GridCellState.Deco;
                }

                if (CurrentOre != null)
                {
                    return GridCellState.Ore;
                }

                return GridCellState.Empty;
            }
        }

        public bool IsEmpty => CurrentOre == null && CurrentDeco == null;
        public bool HasAvailableOre => CurrentOre != null && !isReserved;
        public bool HasDeco => CurrentDeco != null;
        public bool CanPlaceDeco => CurrentOre == null && CurrentDeco == null && !isReserved;

        public GridCell(int x, int y, Vector3 worldPosition)
        {
            X = x;
            Y = y;
            WorldPosition = worldPosition;
            CurrentOre = null;
            CurrentDeco = null;
            isReserved = false;
            isDecoOccupied = false;
        }

        public bool TryReserve()
        {
            if (!HasAvailableOre)
            {
                return false;
            }

            isReserved = true;
            return true;
        }

        public void ReleaseReservation()
        {
            isReserved = false;
        }

        public void ClearOre()
        {
            CurrentOre = null;
            isReserved = false;
        }

        public void ClearDeco()
        {
            CurrentDeco = null;
            isDecoOccupied = false;
        }

        public void Clear()
        {
            CurrentOre = null;
            CurrentDeco = null;
            isReserved = false;
            isDecoOccupied = false;
        }
    }
}
