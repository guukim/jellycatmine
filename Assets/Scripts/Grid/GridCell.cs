using UnityEngine;

namespace JellyMine.Grid
{
    public class GridCell
    {
        public int X { get; }
        public int Y { get; }
        public Vector3 WorldPosition { get; }
        public JellyOre CurrentOre { get; set; }

        public bool isReserved;

        public bool IsEmpty => CurrentOre == null;
        public bool HasAvailableOre => CurrentOre != null && !isReserved;

        public GridCell(int x, int y, Vector3 worldPosition)
        {
            X = x;
            Y = y;
            WorldPosition = worldPosition;
            CurrentOre = null;
            isReserved = false;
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

        public void Clear()
        {
            CurrentOre = null;
            isReserved = false;
        }
    }
}
