using System;
using System.Collections.Generic;
using UnityEngine;

namespace Naraya.World
{
    public interface IInteractable
    {
        string InteractionPrompt { get; }
        float InteractionRange { get; }
        Transform Transform { get; }
        bool CanInteract(GameObject actor);
        void Interact(GameObject actor);
    }

    /// <summary>
    /// Tracks nearby IInteractable objects so the mobile Interact button shows live context.
    /// </summary>
    public class InteractionSystem : MonoBehaviour
    {
        public static InteractionSystem Instance { get; private set; }

        private readonly List<IInteractable> _interactables = new List<IInteractable>();
        public IInteractable CurrentTarget { get; private set; }
        public event Action<IInteractable> OnTargetChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void Register(IInteractable item)
        {
            if (item != null && !_interactables.Contains(item))
                _interactables.Add(item);
        }

        public void Unregister(IInteractable item)
        {
            if (item != null)
                _interactables.Remove(item);
        }

        public void UpdateClosest(GameObject actor)
        {
            if (actor == null) return;

            IInteractable best = null;
            float bestDistSq = float.MaxValue;
            Vector3 actorPos = actor.transform.position;

            for (int i = _interactables.Count - 1; i >= 0; i--)
            {
                IInteractable candidate = _interactables[i];
                if (candidate == null || candidate.Transform == null)
                {
                    _interactables.RemoveAt(i);
                    continue;
                }

                if (!candidate.CanInteract(actor)) continue;

                float range = candidate.InteractionRange;
                float distSq = (candidate.Transform.position - actorPos).sqrMagnitude;
                if (distSq <= range * range && distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    best = candidate;
                }
            }

            if (best != CurrentTarget)
            {
                CurrentTarget = best;
                OnTargetChanged?.Invoke(CurrentTarget);
            }
        }

        public bool TriggerCurrent(GameObject actor)
        {
            if (CurrentTarget == null || actor == null) return false;
            if (!CurrentTarget.CanInteract(actor)) return false;
            CurrentTarget.Interact(actor);
            return true;
        }
    }
}
