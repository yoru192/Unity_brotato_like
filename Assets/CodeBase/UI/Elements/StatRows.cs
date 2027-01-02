using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CodeBase.UI.Elements
{
    /// <summary>
    /// Lines "icon, name, value" of a stat list. The prefab has one such row; every further line is a copy of it, placed
    /// by the layout of its parent.
    /// </summary>
    public class StatRows
    {
        private readonly List<Row> _rows = new List<Row>();
        private int _used;

        public StatRows(GameObject row, Image icon, TMP_Text label, TMP_Text value)
        {
            _rows.Add(new Row { Root = row, Icon = icon, Label = label, Value = value });
        }

        /// <summary>Starts the list anew; rows that are not filled again stay hidden.</summary>
        public void Clear()
        {
            _used = 0;
            foreach (Row row in _rows)
                row.Root.SetActive(false);
        }

        public void Add(Sprite icon, string label, string value)
        {
            if (_used == _rows.Count)
                _rows.Add(Copy(_rows[0], _rows[_used - 1].Root.transform.GetSiblingIndex() + 1));

            Row row = _rows[_used++];
            row.Icon.sprite = icon;
            row.Label.text = label;
            row.Value.text = value;
            row.Root.SetActive(true);
        }

        private static Row Copy(Row source, int siblingIndex)
        {
            GameObject root = Object.Instantiate(source.Root, source.Root.transform.parent);
            root.transform.SetSiblingIndex(siblingIndex);
            return new Row
            {
                Root = root,
                Icon = Same(source.Root, root, source.Icon),
                Label = Same(source.Root, root, source.Label),
                Value = Same(source.Root, root, source.Value),
            };
        }

        /// <summary>The component of the copy that stands where <paramref name="component"/> stands in the original.</summary>
        private static T Same<T>(GameObject original, GameObject copy, T component) where T : Component =>
            copy.GetComponentsInChildren<T>(true)[Array.IndexOf(original.GetComponentsInChildren<T>(true), component)];

        private class Row
        {
            public GameObject Root;
            public Image Icon;
            public TMP_Text Label;
            public TMP_Text Value;
        }
    }
}
