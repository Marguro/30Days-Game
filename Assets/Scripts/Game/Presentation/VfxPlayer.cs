using System.Collections.Generic;
using UnityEngine;

namespace ThirtyDays.Presentation
{
    /// <summary>
    /// Plays the effects of the VFX config above the whole UI. It only draws: it takes no input and no rule waits
    /// for it. It is on its own canvas, so moving particles do not rebuild the rest of the UI.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class VfxPlayer : MonoBehaviour
    {
        [SerializeField] private VfxConfig config;

        private readonly Dictionary<Texture, VfxBatch> batches = new Dictionary<Texture, VfxBatch>();

        /// <summary>Particles alive now.</summary>
        public int Count
        {
            get
            {
                int total = 0;
                foreach (VfxBatch batch in batches.Values)
                    total += batch.Count;

                return total;
            }
        }

        private void OnEnable() => AnimationSettings.Changed += DropDisallowed;

        private void OnDisable() => AnimationSettings.Changed -= DropDisallowed;

        private void Update()
        {
            // Unscaled: effects keep their speed when the fight runs at double speed.
            foreach (VfxBatch batch in batches.Values)
                batch.Step(Time.unscaledDeltaTime);
        }

        /// <summary>Plays an effect in the middle of a UI element.</summary>
        public void Play(string id, RectTransform at) =>
            Play(id, (Vector2)transform.InverseTransformPoint(at.TransformPoint(at.rect.center)));

        /// <summary>Plays an effect at a screen position, such as the pointer.</summary>
        public void PlayAtScreen(string id, Vector2 screen, Camera camera)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screen, camera, out Vector2 local))
                Play(id, local);
        }

        private void Play(string id, Vector2 at)
        {
            if (config == null || string.IsNullOrEmpty(id) || !isActiveAndEnabled)
                return;

            VfxEffect effect = config.Find(id);
            if (effect == null)
            {
                Debug.LogWarning($"No effect '{id}' in {config.name}.", config);
                return;
            }

            if (AnimationSettings.Allows(effect.kind))
                Batch(effect).Emit(effect, at);
        }

        private VfxBatch Batch(VfxEffect effect)
        {
            Texture texture = effect.sprite != null ? effect.sprite.texture : (Texture)VfxShapes.Get(effect.shape);
            if (batches.TryGetValue(texture, out VfxBatch batch))
                return batch;

            var holder = new GameObject(texture.name, typeof(RectTransform));
            holder.layer = gameObject.layer;
            var rect = (RectTransform)holder.transform;
            rect.SetParent(transform, false);
            // A point at the pivot, so particle positions are the same as positions in this object.
            rect.anchorMin = rect.anchorMax = ((RectTransform)transform).pivot;
            rect.sizeDelta = Vector2.zero;

            batch = holder.AddComponent<VfxBatch>();
            batch.Set(texture, config.maxParticles);
            batches.Add(texture, batch);
            return batch;
        }

        private void DropDisallowed()
        {
            foreach (VfxBatch batch in batches.Values)
                batch.DropDisallowed();
        }
    }
}
