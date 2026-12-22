using System;
using System.Collections.Generic;
using UnityEngine;

namespace DreamDuelArena.Gameplay.Maps
{
    /// <summary>
    /// Hashes a map's collision boxes so that two processes can tell they loaded the same geometry. Boxes are
    /// rounded to millimetres and sorted, so the order of objects and float noise do not change the result.
    /// </summary>
    public static class MapHashSystem
    {
        private const float Millimetres = 1000f;
        private const uint OffsetBasis = 2166136261;
        private const uint Prime = 16777619;

        public static uint Hash(string mapId, Bounds[] boxes, int count)
        {
            Array.Sort(boxes, 0, count, BoundsOrder.Instance);
            uint hash = OffsetBasis;

            foreach (char letter in mapId ?? string.Empty)
                hash = Mix(hash, letter);

            for (int i = 0; i < count; i++)
            {
                hash = Mix(hash, Round(boxes[i].center));
                hash = Mix(hash, Round(boxes[i].size));
            }

            return hash;
        }

        private static uint Mix(uint hash, Vector3Int value)
        {
            hash = Mix(hash, value.x);
            hash = Mix(hash, value.y);
            return Mix(hash, value.z);
        }

        // FNV-1a over the four bytes of the value.
        private static uint Mix(uint hash, int value)
        {
            for (int shift = 0; shift < 32; shift += 8)
            {
                hash ^= (uint)(value >> shift) & 0xFF;
                hash *= Prime;
            }

            return hash;
        }

        private static Vector3Int Round(Vector3 value) => new Vector3Int(
            Mathf.RoundToInt(value.x * Millimetres),
            Mathf.RoundToInt(value.y * Millimetres),
            Mathf.RoundToInt(value.z * Millimetres));

        private sealed class BoundsOrder : IComparer<Bounds>
        {
            public static readonly BoundsOrder Instance = new BoundsOrder();

            public int Compare(Bounds a, Bounds b)
            {
                int byCentre = Compare(Round(a.center), Round(b.center));

                return byCentre != 0 ? byCentre : Compare(Round(a.size), Round(b.size));
            }

            private static int Compare(Vector3Int left, Vector3Int right)
            {
                if (left.x != right.x)
                    return left.x.CompareTo(right.x);

                return left.y != right.y ? left.y.CompareTo(right.y) : left.z.CompareTo(right.z);
            }
        }
    }
}
