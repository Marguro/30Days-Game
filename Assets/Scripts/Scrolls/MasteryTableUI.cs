using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Scrolls
{
    /// <summary>
    /// The table in the spell book: one row for each type, one column for each element.
    /// Every box shows the best accuracy. Clicking a box picks that type and element.
    /// </summary>
    public class MasteryTableUI : MonoBehaviour
    {
        [Serializable]
        private class GradeColor
        {
            [Tooltip("The highest accuracy that gets this color.")]
            [Range(0, 100)] public int upTo;
            public Color color;
        }

        private class Box
        {
            public SpellType type;
            public SpellElement element;
            public SpellButtonUI button;
        }

        [Tooltip("The Book object inside ScrollPaper.")]
        [SerializeField] private SpellBook book;
        [Tooltip("The Spell object inside ScrollPaper.")]
        [SerializeField] private SpellPicker picker;

        [Header("Colors")]
        [Tooltip("For a pair that was never sealed.")]
        [SerializeField] private Color emptyColor = new Color(0.95f, 0.9f, 0.8f);
        [Tooltip("From low to high. An accuracy above the last one gets the last color.")]
        [SerializeField] private List<GradeColor> gradeColors = new List<GradeColor>();
        [SerializeField] private Color textColor = new Color(0.27f, 0.13f, 0.12f);

        [Header("Parts of the prefab")]
        [Tooltip("Needs a Grid Layout Group. The boxes and the names are made in it.")]
        [SerializeField] private Transform grid;
        [SerializeField] private SpellButtonUI boxPrefab;
        [SerializeField] private TMP_Text namePrefab;

        private readonly List<Box> boxes = new List<Box>();

        /// <summary>A box was clicked, so the book can close.</summary>
        public event Action BoxClicked;

        private void Awake()
        {
            MakeTable();
        }

        private void OnEnable()
        {
            book.Changed += ShowAccuracy;
            ShowAccuracy();
        }

        private void OnDisable()
        {
            book.Changed -= ShowAccuracy;
        }

        // The first row has the element names. Every other row starts with a type name.
        private void MakeTable()
        {
            MakeName("");
            foreach (SpellElement element in book.Elements)
                MakeName(element.displayName);

            foreach (SpellType type in book.Types)
            {
                MakeName(type.displayName);
                foreach (SpellElement element in book.Elements)
                    MakeBox(type, element);
            }
        }

        private void MakeName(string text)
        {
            TMP_Text nameText = Instantiate(namePrefab, grid);
            nameText.text = text;
        }

        private void MakeBox(SpellType type, SpellElement element)
        {
            Box box = new Box();
            box.type = type;
            box.element = element;
            box.button = Instantiate(boxPrefab, grid);
            box.button.Clicked += () => Pick(box);
            boxes.Add(box);
        }

        private void Pick(Box box)
        {
            picker.PickType(box.type);
            picker.PickElement(box.element);
            BoxClicked?.Invoke();
        }

        private void ShowAccuracy()
        {
            foreach (Box box in boxes)
            {
                int best = book.GetBest(box.type, box.element);
                if (best < 0)
                {
                    box.button.SetName("-");
                    box.button.SetColors(emptyColor, textColor);
                }
                else
                {
                    box.button.SetName($"{best}%");
                    box.button.SetColors(GetColor(best), textColor);
                }
            }
        }

        private Color GetColor(int accuracy)
        {
            foreach (GradeColor grade in gradeColors)
            {
                if (accuracy <= grade.upTo)
                    return grade.color;
            }

            return gradeColors.Count > 0 ? gradeColors[gradeColors.Count - 1].color : emptyColor;
        }
    }
}
