using System.Collections.Generic;
using UnityEngine;

namespace DreamDuelArena.Presentation
{
    /// <summary>
    /// The visible shurikens of a client, named by owner and throw number. The thrower sees a preview at once; the
    /// server confirms it or never does (a rejected throw), and an unconfirmed preview vanishes after a timeout.
    /// Showing the same throw twice keeps one view, so a replayed tick cannot duplicate it.
    /// </summary>
    public sealed class ProjectileViewPool
    {
        public const float PreviewConfirmSeconds = 1f;
        private const float SpinDegreesPerSecond = 1080f;

        private readonly List<View> active = new List<View>();
        private readonly Stack<GameObject> free = new Stack<GameObject>();
        private readonly GameObject prefab;
        private readonly Transform parent;

        public ProjectileViewPool(GameObject prefab, Transform parent)
        {
            this.prefab = prefab;
            this.parent = parent;
        }

        public int ActiveCount => active.Count;

        /// <summary>The thrower's own prediction: shown now, removed unless the server confirms it in time.</summary>
        public void ShowPreview(
            int ownerId,
            ushort throwId,
            Vector3 origin,
            Vector3 direction,
            float speed,
            float maxDistance)
        {
            if (Find(ownerId, throwId) != null)
                return;

            View view = Create(ownerId, throwId, origin, direction, speed, maxDistance);
            view.IsConfirmed = false;
        }

        /// <summary>A shuriken the server spawned; age is how long it has already flown.</summary>
        public void ShowConfirmed(
            int ownerId,
            ushort throwId,
            Vector3 origin,
            Vector3 direction,
            float speed,
            float maxDistance,
            float age)
        {
            View existing = Find(ownerId, throwId);

            if (existing != null)
            {
                existing.IsConfirmed = true;
                return;
            }

            View view = Create(ownerId, throwId, origin, direction, speed, maxDistance);
            view.IsConfirmed = true;
            view.Age = age;
            Place(view);
        }

        public void Hide(int ownerId, ushort throwId)
        {
            View view = Find(ownerId, throwId);

            if (view != null)
                Release(view);
        }

        public bool TryGetPosition(int ownerId, ushort throwId, out Vector3 position)
        {
            View view = Find(ownerId, throwId);
            position = view != null ? view.Instance.transform.position : Vector3.zero;

            return view != null;
        }

        /// <summary>Moves every view along its line; ends those past their distance or never confirmed.</summary>
        public void Advance(float deltaTime)
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                View view = active[i];
                view.Age += deltaTime;

                bool isRejected = !view.IsConfirmed && view.Age > PreviewConfirmSeconds;

                if (isRejected || view.Age * view.Speed >= view.MaxDistance)
                {
                    Release(view);
                    continue;
                }

                Place(view);
            }
        }

        public void Clear()
        {
            for (int i = active.Count - 1; i >= 0; i--)
                Release(active[i]);
        }

        private View Create(
            int ownerId,
            ushort throwId,
            Vector3 origin,
            Vector3 direction,
            float speed,
            float maxDistance)
        {
            GameObject instance = free.Count > 0 ? free.Pop() : Object.Instantiate(prefab, parent);
            instance.SetActive(true);

            View view = new View
            {
                OwnerId = ownerId,
                ThrowId = throwId,
                Origin = origin,
                Direction = direction,
                Speed = speed,
                MaxDistance = maxDistance,
                Instance = instance,
            };

            active.Add(view);
            Place(view);

            return view;
        }

        private static void Place(View view)
        {
            float distance = Mathf.Min(view.Age * view.Speed, view.MaxDistance);
            Vector3 position = view.Origin + view.Direction * distance;
            Quaternion facing = Quaternion.LookRotation(view.Direction);
            Quaternion spin = Quaternion.Euler(0f, view.Age * SpinDegreesPerSecond, 0f);
            view.Instance.transform.SetPositionAndRotation(position, facing * spin);
        }

        private void Release(View view)
        {
            active.Remove(view);
            view.Instance.SetActive(false);
            free.Push(view.Instance);
        }

        private View Find(int ownerId, ushort throwId)
        {
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i].OwnerId == ownerId && active[i].ThrowId == throwId)
                    return active[i];
            }

            return null;
        }

        private sealed class View
        {
            public int OwnerId;
            public ushort ThrowId;
            public Vector3 Origin;
            public Vector3 Direction;
            public float Speed;
            public float MaxDistance;
            public float Age;
            public bool IsConfirmed;
            public GameObject Instance;
        }
    }
}
