using DG.Tweening;
using UnityEngine;

namespace ThirtyDays.Presentation
{
    /// <summary>A quick swell that says "this just changed". Only for things whose resting size is 1.</summary>
    public static class Pop
    {
        public static void On(Component target, AnimationConfig config)
        {
            if (target == null || config == null || !target.gameObject.activeInHierarchy || !AnimationSettings.AllowsUiMovement)
                return;

            Transform t = target.transform;
            // One at a time: a second press restarts it from its true size.
            t.DOKill();
            t.localScale = Vector3.one;
            t.DOPunchScale(Vector3.one * config.popScale, config.popSeconds, 1, 0.4f)
                .SetUpdate(true)
                .SetLink(target.gameObject);
        }
    }
}
