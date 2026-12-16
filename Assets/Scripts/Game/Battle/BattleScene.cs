using ThirtyDays.Town;
using UnityEngine;

namespace ThirtyDays.Battle
{
    /// <summary>
    /// The surroundings and the fighters of a party fight, as world objects in front of the shop. It only shows what
    /// BattleView tells it to; the bars and buttons are UI and belong to BattleView.
    /// Places are given as shares of the screen, so fighters stay under their UI cards on any screen shape.
    /// </summary>
    public class BattleScene : MonoBehaviour
    {
        private const float FighterHeight = 0.5f;
        private const float BumpSeconds = 0.18f;
        private static readonly float[] AllyPlaces = { 0.4f, 0.29f, 0.18f, 0.07f };

        [SerializeField] private Camera view;
        [Tooltip("Holds every part. It is hidden while there is no fight.")]
        [SerializeField] private GameObject parts;
        [SerializeField] private StallPart background;
        [SerializeField] private StallPart ground;
        [SerializeField] private StallPart[] allies;
        [SerializeField] private StallPart[] enemies;

        [Header("Art (placeholders are used while these are empty)")]
        [SerializeField] private Sprite backgroundSprite;
        [SerializeField] private Sprite groundSprite;
        [SerializeField] private Color sky = new Color32(0x9d, 0xc4, 0xd9, 0xff);
        [SerializeField] private Color earth = new Color32(0x8a, 0xa8, 0x6a, 0xff);
        [SerializeField] private Sprite[] allySprites;
        [SerializeField] private string[] allyFaces = { "🧙", "🧝", "🧑", "👧" };
        [SerializeField] private string fallenFace = "💀";

        private readonly float[] allyBump = new float[4];
        private readonly float[] enemyBump = new float[3];
        private float shownAspect;
        private int enemyCount;

        public int AllySlots => allies.Length;
        public int EnemySlots => enemies.Length;

        /// <summary>Where a fighter stands, from the left edge (0) to the right (1) of the screen.</summary>
        public static float AllyPlace(int index) => AllyPlaces[Mathf.Clamp(index, 0, AllyPlaces.Length - 1)];

        public static float EnemyPlace(int index, int count) => count <= 1 ? 0.76f : 0.64f + index * 0.14f;

        private void Awake() => parts.SetActive(false);

        public void Show(int allyCount, int foes)
        {
            enemyCount = foes;
            parts.SetActive(true);
            Fit(allyCount);
        }

        public void Hide() => parts.SetActive(false);

        public void ShowAlly(int index, bool alive)
        {
            Sprite art = alive && allySprites != null && index < allySprites.Length ? allySprites[index] : null;
            allies[index].Show(art, Color.white, alive ? allyFaces[index % allyFaces.Length] : fallenFace);
        }

        public void ShowEnemy(int index, Sprite art, string face, bool alive, bool boss)
        {
            enemies[index].Show(alive ? art : null, Color.white, alive ? face : fallenFace);
            enemies[index].transform.localScale = Vector3.one * (boss ? 1.6f : 1f);
        }

        /// <summary>A short jump of size, to show that a fighter was hit or helped.</summary>
        public void Bump(bool enemy, int index)
        {
            float[] bumps = enemy ? enemyBump : allyBump;
            if (index >= 0 && index < bumps.Length)
                bumps[index] = BumpSeconds;
        }

        private void LateUpdate()
        {
            if (!parts.activeSelf)
                return;

            // The window can change shape during a fight.
            if (!Mathf.Approximately(view.aspect, shownAspect))
                Fit(-1);

            Animate(allies, allyBump, null);
            Animate(enemies, enemyBump, enemies);
        }

        private static void Animate(StallPart[] fighters, float[] bumps, StallPart[] sized)
        {
            for (int i = 0; i < fighters.Length && i < bumps.Length; i++)
            {
                if (bumps[i] <= 0f)
                    continue;

                bumps[i] = Mathf.Max(0f, bumps[i] - Time.unscaledDeltaTime);
                Transform part = fighters[i].transform;
                // The child moves, so a boss keeps its size.
                if (part.childCount > 0)
                {
                    float scale = 1f + 0.15f * (bumps[i] / BumpSeconds);
                    foreach (Transform child in part)
                        if (child.GetComponent<TMPro.TextMeshPro>() != null)
                            child.localScale = Vector3.one * scale;
                }
            }
        }

        // allyCount below zero keeps the fighters already shown.
        private void Fit(int allyCount)
        {
            shownAspect = view.aspect;
            float height = view.orthographicSize * 2f;
            float width = height * shownAspect;

            background.Size = new Vector2(width, height);
            background.Show(backgroundSprite, sky);
            ground.Size = new Vector2(width, height * 0.42f);
            ground.transform.localPosition = new Vector3(0f, -height * 0.29f, 0f);
            ground.Show(groundSprite, earth);

            for (int i = 0; i < allies.Length; i++)
            {
                if (allyCount >= 0)
                    allies[i].gameObject.SetActive(i < allyCount);

                Place(allies[i], AllyPlace(i), width, height);
            }

            for (int i = 0; i < enemies.Length; i++)
            {
                enemies[i].gameObject.SetActive(i < enemyCount);
                Place(enemies[i], EnemyPlace(i, enemyCount), width, height);
            }
        }

        private static void Place(StallPart part, float share, float width, float height) =>
            part.transform.localPosition = new Vector3((share - 0.5f) * width, (FighterHeight - 0.5f) * height, 0f);
    }
}
