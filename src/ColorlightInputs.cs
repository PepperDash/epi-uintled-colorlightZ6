using PepperDash.Essentials.Core.DeviceTypeInterfaces;
using System;
using System.Collections.Generic;

namespace PepperDash.Essentials.Plugins
{
    /// <summary>
    /// The selectable inputs for <see cref="IHasInputs{TKey}"/>, keyed by input key ("hdmi", "dvi", ...).
    /// The core Mobile Control messenger for ISelectableItems publishes these and calls Select().
    /// </summary>
    public class ColorlightInputs : ISelectableItems<string>
    {
        private Dictionary<string, ISelectableItem> _items = new Dictionary<string, ISelectableItem>();
        private string _currentItem;

        public Dictionary<string, ISelectableItem> Items
        {
            get { return _items; }
            set
            {
                if (_items == value)
                    return;

                _items = value;
                var handler = ItemsUpdated;
                if (handler != null)
                    handler(this, EventArgs.Empty);
            }
        }

        public string CurrentItem
        {
            get { return _currentItem; }
            set
            {
                if (_currentItem == value)
                    return;

                _currentItem = value;
                var handler = CurrentItemChanged;
                if (handler != null)
                    handler(this, EventArgs.Empty);
            }
        }

        public event EventHandler ItemsUpdated;
        public event EventHandler CurrentItemChanged;
    }

    public class ColorlightInput : ISelectableItem
    {
        private readonly ColorlightZ6Device _parent;
        private bool _isSelected;

        public ColorlightInput(string key, string name, int number, ColorlightZ6Device parent)
        {
            Key = key;
            Name = name;
            Number = number;
            _parent = parent;
        }

        public string Key { get; private set; }

        public string Name { get; private set; }

        /// <summary>1-7, the input number used on the bridge and by SelectInput.</summary>
        public int Number { get; private set; }

        public event EventHandler ItemUpdated;

        public bool IsSelected
        {
            get { return _isSelected; }
            set
            {
                if (value == _isSelected)
                    return;

                _isSelected = value;
                var handler = ItemUpdated;
                if (handler != null)
                    handler(this, EventArgs.Empty);
            }
        }

        public void Select()
        {
            _parent.SelectInput((ushort)Number);
        }
    }
}
